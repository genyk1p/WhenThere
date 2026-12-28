using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace WhenThere
{
    /// <summary>
    /// The point the game itself draws under the mouse on the path of the own ship, where a click offers a maneuver. The label tells the time of that very point, so it says
    /// the same as the game's menu. The game does not find it everywhere (long arcs seen aslant, a path past another planet, pieces of the present path that the planned one does
    /// not have): there the mod has its own.
    /// </summary>
    internal static class GamePoint
    {
        /// <summary>Another pass of the same piece, farther than this from the game's point, is not that point; pixels.</summary>
        const float Near = 20;

        const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        static readonly FieldInfo Cast = typeof(OrbitTargeter).GetField("screenCastHit", Hidden), Unlocked = typeof(OrbitTargeter).GetField("flightPlanningUnlocked", Hidden);
        static bool told;

        public static void Take(OrbitTargeter game, List<Hit> hits, int first, double now)
        {
            if (game == null || !game.OrbitHover) return;
            if (Cast == null || Unlocked == null)
            {
                if (!told) Log.Warning("the game's own point on the path is not read (another version of the game?): the label tells the time of the mod's point");
                told = true;
                return;
            }
            var cast = (PatchedConics.PatchCastHit)Cast.GetValue(game);
            for (int i = first; i < hits.Count; i++)
            {
                Hit h = hits[i];
                // by the orbit: with a maneuver planned the game looks at the planned path, and its beginning is a second drawing of the present one
                if (h.Part.patch != cast.pr.patch) continue;
                Vector2 at = PlanetariumCamera.Camera.WorldToScreenPoint(cast.orbitPoint);
                if ((at - h.At).sqrMagnitude > Near * Near) return;
                // after a maneuver that was not deleted the game tells the pass that is over
                if (cast.UTatTA >= now - Lines.Moment) h.UT = cast.UTatTA;
                h.At = at;
                h.Angle = cast.mouseTA;
                // the conditions of OrbitTargeter.CursorMarker.Update; the menu of the map is not open, or there would be no label
                h.PointDrawn = HighLogic.LoadedSceneIsFlight && !FlightDriver.Pause && (bool)Unlocked.GetValue(game);
                return;
            }
        }
    }
}
