using System;

namespace WhenThere.Core
{
    /// <summary>The place of a line under the mouse.</summary>
    public struct Found
    {
        /// <summary>The eccentric (hyperbolic) anomaly there.</summary>
        public double Anomaly;
        /// <summary>Pixels to the mouse.</summary>
        public double Pixels;
        /// <summary>The place itself, seen from the mouse.</summary>
        public Seen Place;
    }

    public static class Finder
    {
        /// <summary>Two halves of an orbit seen from its edge are one line on the picture: with less than this between them, pixels, the half nearer to the camera is meant.</summary>
        const double SameLine = 1;
        const int Shares = 4, Turns = 32;
        static readonly double Golden = (Math.Sqrt(5) - 1) / 2;
        static Found[] near = new Found[64];
        static int[] pieces = new int[64];

        /// <summary>The place of the line nearest to the mouse; false — none within <paramref name="reach"/> pixels.</summary>
        /// <param name="eye">Leaves out what this camera does not see behind the planets; null — nothing is left out.</param>
        public static bool Nearest(Curve line, double reach, out Found best, Eye eye = null)
        {
            best = default;
            int count = 0, least = 0;
            for (int i = line.First; i <= line.Last; i++)
            {
                if (!MayTouch(line, i, reach)) continue;
                Found f = OnPiece(line, i);
                if (!(f.Pixels <= reach) || eye != null && eye.Hidden(f.Place)) continue;
                if (count == near.Length)
                {
                    Array.Resize(ref near, 2 * count);
                    Array.Resize(ref pieces, 2 * count);
                }
                near[count] = f;
                pieces[count] = i;
                if (f.Pixels < near[least].Pixels) least = count;
                count++;
            }
            if (count == 0) return false;

            int chosen = least;
            for (int k = 0; k < count; k++)
            {
                // the pieces beside the nearest one are the same half
                int apart = Math.Abs(pieces[k] - pieces[least]);
                if (line.Closed) apart = Math.Min(apart, line.Count - apart);
                if (apart < 2 || near[k].Pixels > near[least].Pixels + SameLine || near[k].Place.Z >= near[least].Place.Z) continue;
                if (chosen == least || near[k].Pixels < near[chosen].Pixels) chosen = k;
            }
            best = near[chosen];
            return true;
        }

        /// <summary>Whether the piece can come within the reach: the straight line between its ends, and how far a curve strays from it. Without a division,
        /// so a piece that begins behind the camera is judged as well.</summary>
        static bool MayTouch(Curve line, int i, double reach)
        {
            Seen p = line.At(i), q = line.At(i + 1);
            Seen before = line.At(i - 1) - p * 2 + q, after = p - q * 2 + line.At(i + 2);
            // a smooth curve strays by an eighth of its second difference; half as much again for a step that is not small
            double bend = Math.Max(Side(before), Side(after)) * 0.19, bendZ = Math.Max(Math.Abs(before.Z), Math.Abs(after.Z)) * 0.19;
            double depth = Math.Max(p.Z, q.Z) + bendZ;
            if (depth <= 0) return false;
            double du = q.U - p.U, dw = q.W - p.W, length = du * du + dw * dw;
            double s = length > 0 ? -(p.U * du + p.W * dw) / length : 0;
            s = s < 0 ? 0 : s > 1 ? 1 : s;
            double u = p.U + du * s, w = p.W + dw * s;
            double limit = reach * depth + bend;
            return u * u + w * w <= limit * limit;
        }

        static Found OnPiece(Curve line, int piece)
        {
            int at = 0;
            double least = double.PositiveInfinity;
            for (int k = 0; k <= Shares; k++)
            {
                double d = line.Between(piece, (double)k / Shares).Pixels;
                if (!(d < least)) continue;
                least = d;
                at = k;
            }
            double from = Math.Max(0, at - 1) / (double)Shares, to = Math.Min(Shares, at + 1) / (double)Shares;
            double a = to - Golden * (to - from), b = from + Golden * (to - from);
            double da = line.Between(piece, a).Pixels, db = line.Between(piece, b).Pixels;
            for (int n = 0; n < Turns; n++)
            {
                if (da < db)
                {
                    to = b;
                    b = a;
                    db = da;
                    a = to - Golden * (to - from);
                    da = line.Between(piece, a).Pixels;
                }
                else
                {
                    from = a;
                    a = b;
                    da = db;
                    b = from + Golden * (to - from);
                    db = line.Between(piece, b).Pixels;
                }
            }
            double share = (from + to) / 2;
            Seen place = line.Between(piece, share);
            return new Found { Anomaly = line.Anomaly(piece, share), Pixels = place.Pixels, Place = place };
        }

        static double Side(Seen v) => Math.Sqrt(v.U * v.U + v.W * v.W);
    }
}
