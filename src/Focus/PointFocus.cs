using System.Collections.Generic;
using UnityEngine;

namespace WhenThere
{
    /// <summary>
    /// The camera of the map at a place of an orbit, as if a planet were there. There is one such place at a time; it is gone as soon as the camera goes to anything else.
    /// Everything it changes in the game is put back then: the list of targets, the nearest distance of the camera, the camera's jump at a change of a maneuver, the finer path.
    /// </summary>
    internal static class PointFocus
    {
        /// <summary>How near the camera may come, units of the map (6 km each). The limit of the planet it comes from is of no use: Kopernicus gives each planet one of its own. Round a
        /// planet it is that of most planets, round a small moon half the way to the moon, as the game does for a ship; far from the Sun it ends where even the finer path
        /// (see FinePath) begins to pass aside from the ring (a long hyperbola does it earlier: its lines are longer).</summary>
        static float Nearest(Place place)
        {
            float far = (float)place.Radius * ScaledSpace.InverseScaleFactor;
            return Mathf.Max(Mathf.Min(10, far / 2), far * 3e-4f);
        }

        static FocusPoint point;
        static float nearestBefore;
        static readonly List<ManeuverNode> held = new List<ManeuverNode>();

        public static bool On => point != null;
        /// <summary>In the scaled space.</summary>
        public static Vector3 Position => point.transform.position;

        public static void Stand(Place place)
        {
            PlanetariumCamera c = PlanetariumCamera.fetch;
            if (c == null || !place.Real)
            {
                Log.Warning("the camera is not moved: the place is not known");
                return;
            }
            FocusPoint old = point;
            point = FocusPoint.Create(place);
            try
            {
                if (old == null) nearestBefore = c.minDistance;
                c.minDistance = Nearest(place);
                // in the list of targets the map finds it again after it was closed, and Tab goes on from it
                c.AddTarget(point);
                c.SetTarget(point);
            }
            finally
            {
                if (old != null) Remove(c, old);
            }
        }

        /// <summary>The game has moved the camera: a double click, Tab, the key back to the ship, «Focus» of a planet, another ship.</summary>
        public static void OnTarget(MapObject target)
        {
            // while the map opens, the game takes the target by its number in the list, and the list may have changed: see OnMapOpened
            if (point != null && target != point && MapView.MapIsEnabled) Leave();
        }

        public static void OnMapOpened()
        {
            if (point != null && PlanetariumCamera.fetch.target != point) PlanetariumCamera.fetch.SetTarget(point);
        }

        /// <summary>Each frame of the map. A maneuver dragged to another piece of the path takes the camera to the body of that piece (ManeuverNode.OnGizmoUpdated): not from here.</summary>
        public static void Hold(Vessel ship)
        {
            if (point == null || ship == null) return;
            FinePath.Hold(ship.patchedConicRenderer, point.orbit.referenceBody);
            if (ship.patchedConicSolver == null) return;
            foreach (ManeuverNode n in ship.patchedConicSolver.maneuverNodes)
            {
                if (!n.refocusCamera) continue;
                n.refocusCamera = false;
                held.Add(n);
            }
        }

        /// <summary>The camera goes, or has gone, elsewhere.</summary>
        /// <param name="next">Where it goes if it still stands at the point; null at the end of a scene: the game begins the next one with a target of its own.</param>
        public static void Leave(MapObject next = null)
        {
            if (point == null) return;
            FocusPoint p = point;
            point = null;
            PlanetariumCamera c = PlanetariumCamera.fetch;
            try
            {
                foreach (ManeuverNode n in held) n.refocusCamera = true;
                held.Clear();
                if (c != null)
                {
                    c.minDistance = nearestBefore;
                    if (c.target == p) c.SetTarget(next);
                }
                FinePath.Release();
            }
            finally
            {
                if (c != null) Remove(c, p);
                else p.Terminate();
            }
        }

        static void Remove(PlanetariumCamera c, FocusPoint p)
        {
            c.targets.Remove(p);
            // the camera hangs on its target and would be destroyed with it; it is still here only at the end of a scene
            Transform pivot = c.GetPivot();
            if (pivot != null && pivot.parent == p.transform) pivot.parent = ScaledSpace.Instance.transform;
            if (c.target == p) c.target = c.initialTarget;
            p.Terminate();
        }
    }
}
