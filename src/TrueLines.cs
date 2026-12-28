using System;
using System.Collections.Generic;
using UnityEngine;
using WhenThere.Core;

namespace WhenThere
{
    /// <summary>
    /// The game draws the orbit of a planet or of another ship as 180 straight lines of two degrees each (OrbitRendererBase.UpdateSpline). Near by they pass aside from the orbit itself, at
    /// Edna by 14,000 km: the line misses the planet, the mark of the focus and the place where the game answers a click. So such a line is drawn a second time in the same frame, with
    /// the same points put where the camera needs them (<see cref="Steps"/>). Nothing is to be put back: the game lays its points anew each frame.
    /// </summary>
    internal static class TrueLines
    {
        /// <summary>A line that strays by less than this is left as it is, pixels.</summary>
        const double Aside = 2;
        /// <summary>Fainter than this, the line is not seen (OrbitRendererBase.OrbitCast has the same border).</summary>
        const byte Faint = 26;
        /// <summary>The step of the game, and how it is spread over a hyperbola: 180 points, both ends included.</summary>
        const double EllipseStep = Math.PI / 90, HyperbolaPieces = 179;

        static readonly Steps Steps = new Steps();
        static double[] at = new double[0];

#if SELFCHECK
        public static bool Off;
        public static int Drawn;
#endif

        /// <summary>Each frame of the map, after the game has drawn its lines.</summary>
        public static void Draw()
        {
#if SELFCHECK
            Drawn = 0;
            if (Off) return;
#endif
            Camera c = PlanetariumCamera.Camera;
            Vector3d eye = c.transform.position;
            double focus = c.pixelRect.height / 2 / Math.Tan(c.fieldOfView * Math.PI / 360), scale = ScaledSpace.InverseScaleFactor;
            List<OrbitDriver> all = Planetarium.Orbits;
            for (int i = 0; i < all.Count; i++)
            {
                OrbitDriver d = all[i];
                if (d == null || d.orbit == null || d.orbit.referenceBody == null || d.Renderer == null || d.updateMode == OrbitDriver.UpdateMode.IDLE) continue;
                OrbitRendererBase line = d.Renderer;
                if (!line.isActive || line.drawMode != OrbitRendererBase.DrawMode.REDRAW_AND_RECALCULATE || line.OrbitLine.GetColor(0).a < Faint) continue;
                Orbit o = d.orbit;
                Vector3d body = ScaledSpace.LocalToScaledSpace(o.referenceBody.position) - eye;
                if (!MayStray(o, body.magnitude, focus, scale)) continue;
                if (!Look(o, body, scale, out double step) || !(Steps.Stray(step) * focus > Aside)) continue;
                Redraw(line, o.eccentricity < 1);
#if SELFCHECK
                Drawn++;
#endif
            }
        }

        /// <summary>By the distances from the body alone: most orbits are too far from the camera for their lines to stray.</summary>
        static bool MayStray(Orbit o, double toBody, double focus, double scale)
        {
            if (!(o.eccentricity < 1)) return true;
            double a = o.semiMajorAxis * scale, near = a * EllipseStep * EllipseStep / 8 * focus / Aside;
            return toBody > a * (1 - o.eccentricity) - near && toBody < a * (1 + o.eccentricity) + near;
        }

        static bool Look(Orbit o, Vector3d body, double scale, out double step)
        {
            step = EllipseStep;
            double e = o.eccentricity;
            if (e < 1)
            {
                Steps.Ellipse(Place(o, 0, body, scale), Place(o, Math.PI, body, scale), Place(o, Math.PI / 2, body, scale));
                return true;
            }
            if (!(e > 1)) return false;
            double end = Math.Acos(-1 / e);
            step = 2 * end / HyperbolaPieces;
            Steps.Hyperbola(Place(o, 0, body, scale), Place(o, 1, body, scale), Place(o, -1, body, scale), -end, end);
            return true;
        }

        static Vec Place(Orbit o, double anomaly, Vector3d body, double scale)
        {
            Vector3d p = body + o.getRelativePositionFromEccAnomaly(anomaly).xzy * scale;
            return new Vec(p.x, p.y, p.z);
        }

        static void Redraw(OrbitRendererBase line, bool closed)
        {
            List<Vector3> points = line.OrbitLine.points3;
            // the last point of an ellipse is the first one again; of a hyperbola it is not drawn
            int count = closed ? points.Count : points.Count - 1;
            if (count < 8) return;
            if (at.Length < count) at = new double[count];
            Steps.Fill(at, count);
            Vector3d eye = PlanetariumCamera.Camera.transform.position;
            for (int i = 0; i < count; i++)
            {
                Vec p = Steps.Place(at[i]);
                points[i] = new Vector3((float)(p.X + eye.x), (float)(p.Y + eye.y), (float)(p.Z + eye.z));
            }
            if (MapView.Draw3DLines) line.OrbitLine.Draw3D();
            else line.OrbitLine.Draw();
        }
    }
}
