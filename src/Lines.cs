using System;
using System.Collections.Generic;
using System.Reflection;
using KSP.Localization;
using KSP.UI.Screens;
using UnityEngine;
using WhenThere.Core;

namespace WhenThere
{
    /// <summary>A line under the mouse with what the label needs.</summary>
    internal sealed class Hit : Row
    {
        /// <summary>The place on the screen the time is told for, pixels.</summary>
        public Vector2 At;
        /// <summary>The game itself draws a point there.</summary>
        public bool PointDrawn;
        public Color Color;
        /// <summary>The name as the game keeps it, with its mark of gender.</summary>
        public string Name;
        /// <summary>The piece of a ship's path; null for a whole orbit.</summary>
        public PatchRendering Part;
        /// <summary>The line itself and the true anomaly of the place on it. The game's own object: it rewrites the pieces of a planned path.</summary>
        public Orbit Orbit;
        public double Angle;
        /// <summary>Behind a planet.</summary>
        public bool Hidden;
    }

    /// <summary>Reads the lines the map shows now and finds those under the mouse. Changes nothing in the game.</summary>
    internal static class Lines
    {
        /// <summary>Pixels; the same as the game takes for the path of the own ship (OrbitTargeter).</summary>
        const float Reach = 10;
        /// <summary>A line fainter than this is not there for the player; the same border as in OrbitRendererBase.OrbitCast.</summary>
        const byte Faint = 26;
        /// <summary>The path of a ship begins where it is now; a place this little behind it is still «now», seconds.</summary>
        public const double Moment = 1;

        static readonly Eye Eye = new Eye();
        static readonly Conic Whole = new Conic();
        static readonly Drawn Piece = new Drawn();
        static double now, scale;
        static Vector2 mouse;

        public static void UnderMouse(Vector2 at, List<Hit> hits)
        {
            hits.Clear();
            mouse = at;
            now = Planetarium.GetUniversalTime();
            scale = ScaledSpace.InverseScaleFactor;
            Look(PlanetariumCamera.Camera);
            // near by, the game draws the lines in space, and a planet hides what is behind it; from afar it draws them over everything
            Eye.NoBalls();
            if (MapView.Draw3DLines)
                foreach (CelestialBody b in FlightGlobals.Bodies)
                {
                    Vector3d p = ScaledSpace.LocalToScaledSpace(b.position);
                    Eye.Ball(p.x, p.y, p.z, b.Radius * scale);
                }

            List<OrbitDriver> all = Planetarium.Orbits;
            for (int i = 0; i < all.Count; i++)
            {
                OrbitDriver d = all[i];
                if (d == null || d.orbit == null) continue;
                // a ship with a path in pieces has no line of its own orbit
                if (d.vessel != null && d.vessel.patchedConicRenderer != null) Path(d.vessel, hits);
                else if (d.Renderer != null) Orbit(d, hits);
            }
            Rows.Arrange(hits, now);
        }

        static void Look(Camera c)
        {
            Transform t = c.transform;
            Vector3 p = t.position, r = t.right, u = t.up, f = t.forward;
            Rect screen = c.pixelRect;
            Eye.X = p.x;
            Eye.Y = p.y;
            Eye.Z = p.z;
            Eye.RightX = r.x;
            Eye.RightY = r.y;
            Eye.RightZ = r.z;
            Eye.UpX = u.x;
            Eye.UpY = u.y;
            Eye.UpZ = u.z;
            Eye.AheadX = f.x;
            Eye.AheadY = f.y;
            Eye.AheadZ = f.z;
            Eye.Focus = screen.height / 2 / Math.Tan(c.fieldOfView * Math.PI / 360);
            Eye.MouseX = mouse.x - screen.center.x;
            Eye.MouseY = mouse.y - screen.center.y;
        }

        static Seen See(Vector3d p) => Eye.Point(p.x, p.y, p.z);

        // ---- planets, moons and the ships whose whole orbit is drawn

        static void Orbit(OrbitDriver d, List<Hit> hits)
        {
            OrbitRendererBase line = d.Renderer;
            // hidden by the filters of the map, by the level of the tracking station, not discovered yet: the game switches the line itself off
            if (!line.isActive || d.updateMode == OrbitDriver.UpdateMode.IDLE || line.OrbitLine.GetColor(0).a < Faint) return;
            if (line.discoveryInfo == null || !line.discoveryInfo.HaveKnowledgeAbout(DiscoveryLevels.StateVectors)) return;

            Orbit o = d.orbit;
            if (o.referenceBody == null || !Find(o, out Found f)) return;
            double wait = WaitFor(o, f.Anomaly);
            if (!(wait >= 0)) return;
            hits.Add(new Hit
            {
                Who = d,
                Orbit = o,
                Angle = o.GetTrueAnomaly(f.Anomaly),
                // without the pieces of path (a tracking station of the first level) the player's ship is one of the many
                Own = d.vessel != null && (d.vessel == FlightGlobals.ActiveVessel || HighLogic.LoadedScene == GameScenes.TRACKSTATION && line.isFocused),
                UT = now + wait,
                Pixels = f.Pixels,
                At = Screen(f.Place),
                Color = line.isFocused ? XKCDColors.ElectricLime : line.nodeColor,
                Name = line.discoveryInfo.displayName.Value,
            });
        }

        static bool Find(Orbit o, out Found f)
        {
            f = default;
            double e = o.eccentricity;
            if (e < 1)
                return Whole.Ellipse(Place(o, 0), Place(o, Math.PI), Place(o, Math.PI / 2), Reach) && Finder.Nearest(Whole, Reach, out f, Eye);
            if (!(e > 1)) return false;
            // the game draws a hyperbola up to this anomaly to both sides (OrbitRendererBase.UpdateSpline); what is behind the ship will not come again
            double end = Math.Acos(-1 / e), here = o.EccentricAnomalyAtUT(now);
            return Whole.Hyperbola(Place(o, 0), Place(o, 1), Place(o, -1), Math.Max(-end, here), end) && Finder.Nearest(Whole, Reach, out f, Eye);
        }

        static Seen Place(Orbit o, double anomaly) => See(ScaledSpace.LocalToScaledSpace(o.referenceBody.position + o.getRelativePositionFromEccAnomaly(anomaly).xzy));

        static double WaitFor(Orbit o, double anomaly)
        {
            double here = o.EccentricAnomalyAtUT(now);
            return o.eccentricity < 1 ? Flight.NextPass(here, anomaly, o.eccentricity, o.meanMotion) : Flight.Seconds(here, anomaly, o.eccentricity, o.meanMotion);
        }

        // ---- the path in pieces: the own ship, the target, the ship chosen in the tracking station

        static void Path(Vessel v, List<Hit> hits)
        {
            PatchedConicRenderer r = v.patchedConicRenderer;
            if (r.solver == null || r.patchRenders == null) return;
            int first = hits.Count;
            List<ManeuverNode> nodes = r.solver.maneuverNodes;
            double maneuver = nodes.Count > 0 ? nodes[0].UT : double.PositiveInfinity;
            // the path as it is now, and the one after the maneuver: what they have in common is drawn, and told, once
            for (int i = 0; i < r.patchRenders.Count && r.patchRenders[i].patch.activePatch; i++) Part(v, r.patchRenders[i], false, maneuver, hits);
            if (nodes.Count > 0)
                for (int i = 0; i < r.flightPlanRenders.Count; i++)
                    if (r.flightPlanRenders[i].visible && r.flightPlanRenders[i].patch.activePatch) Part(v, r.flightPlanRenders[i], true, maneuver, hits);
            if (hits.Count == first || v != FlightGlobals.ActiveVessel) return;
            // the game lets the player point at the path of the own ship behind a planet as well: where it shows its point, the label is there
            GamePoint.Take(v.orbitTargeter, hits, first, now);
            for (int i = hits.Count - 1; i >= first; i--)
                if (hits[i].Hidden && !hits[i].PointDrawn) hits.RemoveAt(i);
        }

        static void Part(Vessel v, PatchRendering part, bool planned, double maneuver, List<Hit> hits)
        {
            Orbit o = part.patch;
            if (!part.enabled || part.scaledTPoints == null || o.sampleInterval == 0) return;
            double e = o.eccentricity;
            bool closed = e < 1 && o.patchEndTransition == global::Orbit.PatchTransitionType.FINAL;
            Vector3[] points = part.scaledTPoints;
            Piece.Begin(points.Length, closed, closed ? 0 : o.fromE, o.sampleInterval);
            for (int i = 0; i < points.Length; i++) Piece.Points[i] = Eye.Point(points[i].x, points[i].y, points[i].z);
            if (e < 1 && !closed)
            {
                // the game adds two unseen points at each end (Trajectory.UpdateFromOrbit, GetColors)
                Piece.First = 2;
                Piece.Last = points.Length - 4;
            }
            bool own = v == FlightGlobals.ActiveVessel;
            if (!Finder.Nearest(Piece, Reach, out Found f, own ? null : Eye)) return;

            // where the ship enters the piece; an arc over the apoapsis has its anomaly counted from a turn earlier, and its first two points are the unseen ones
            double start = e < 1 && !closed ? o.fromE + 2 * o.sampleInterval : o.EccentricAnomalyAtUT(o.StartUT);
            double ut = o.StartUT + (closed ? Flight.NextPass(start, f.Anomaly, e, o.meanMotion) : Flight.Seconds(start, f.Anomaly, e, o.meanMotion));
            if (double.IsNaN(ut) || double.IsInfinity(ut)) return;
            // a maneuver whose time has passed stays on the map, and its path begins in the past
            if (ut < now - Moment)
            {
                if (!closed) return;
                double period = 2 * Math.PI / o.meanMotion;
                ut += Math.Ceiling((now - Moment - ut) / period) * period;
            }
            hits.Add(new Hit
            {
                Who = v,
                Part = part,
                Orbit = o,
                Angle = o.GetTrueAnomaly(f.Anomaly),
                Hidden = own && Eye.Hidden(f.Place),
                Own = own || HighLogic.LoadedScene == GameScenes.TRACKSTATION,
                Way = planned ? Way.WithManeuver : ut >= maneuver ? Way.WithoutManeuver : Way.Both,
                UT = Math.Max(now, ut),
                Pixels = f.Pixels,
                At = Screen(f.Place),
                Color = part.nodeColor,
                Name = v.DiscoveryInfo.displayName.Value,
            });
        }

        static Vector2 Screen(Seen place) => mouse + new Vector2((float)(place.U / place.Z), (float)(place.W / place.Z));
    }
}
