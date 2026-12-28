using System.Collections.Generic;
using UnityEngine;

namespace WhenThere
{
    /// <summary>
    /// The game draws each piece of the ship's path as 48 places with 4 straight lines from each to the next. From far away it is a smooth curve; near by, the straight lines pass
    /// aside from the true path: between planets by some thousands of kilometres, a good part of the screen when the camera stands at a point of the path. So while it stands there, the pieces of
    /// the own path round the same body are drawn finer. The game allows for it: it makes the arrays of a piece anew when their numbers change (PatchRendering.UpdatePR). A finer piece costs
    /// about a millisecond a frame, a usual one an eighth of that: so not all of them.
    /// </summary>
    internal static class FinePath
    {
        const int Places = 192, Lines = 8;

        static PatchedConicRenderer path;

        /// <summary>Each frame: the pieces change with the maneuver.</summary>
        public static void Hold(PatchedConicRenderer now, CelestialBody body)
        {
            if (now != path) Release();
            if (now == null || now.patchRenders == null) return;
            path = now;
            Set(now.patchRenders, body);
            Set(now.flightPlanRenders, body);
        }

        public static void Release()
        {
            if (path != null && path.patchRenders != null)
            {
                Set(path.patchRenders, null);
                Set(path.flightPlanRenders, null);
            }
            path = null;
        }

        static void Set(List<PatchRendering> pieces, CelestialBody fineRound)
        {
            foreach (PatchRendering p in pieces)
            {
                // the pieces before the maneuver are in both lists, and the one in the planned path is not seen. It still writes the step of its places into the orbit they share, last of the
                // two, and WhenThere.Lines reads it: so it must have as many places, though not as many lines
                bool fine = fineRound != null && p.patch.activePatch && p.patch.referenceBody == fineRound;
                int places = fine ? Places : path.patchSamples, lines = !fine ? path.interpolations : p.visible ? Lines : 1;
                if (p.samples == places && p.interpolations == lines) continue;
                p.samples = places;
                p.interpolations = lines;
                // the one list the game does not make anew
                List<Color32> colours = p.VectorColours;
                colours.Clear();
                for (int i = 0; i < places * lines; i++) colours.Add(p.patchColor);
            }
        }
    }
}
