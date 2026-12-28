using System;

namespace WhenThere.Core
{
    /// <summary>A place or a direction in the scaled space, in doubles.</summary>
    public readonly struct Vec
    {
        public readonly double X, Y, Z;

        public Vec(double x, double y, double z)
        {
            X = x;
            Y = y;
            Z = z;
        }

        public static Vec operator +(Vec a, Vec b) => new Vec(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
        public static Vec operator -(Vec a, Vec b) => new Vec(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
        public static Vec operator *(Vec a, double k) => new Vec(a.X * k, a.Y * k, a.Z * k);
        public double Length => Math.Sqrt(X * X + Y * Y + Z * Z);
    }

    /// <summary>
    /// A whole orbit seen from the camera, and where to put the points of its line. A straight line between two points strays from the orbit by the square of the step, and on the picture that
    /// is divided by the distance. With the step growing as the root of the distance from the place nearest to the camera, all the lines stray by the same part of a pixel, however near the
    /// camera is: 180 of them are enough for half a pixel, where 180 even ones may miss by hundreds.
    /// </summary>
    public sealed class Steps
    {
        const int Looks = 72, Turns = 40;
        static readonly double Golden = (Math.Sqrt(5) - 1) / 2;

        Vec middle, a, b;
        bool hyperbola;
        double from, to;

        /// <summary>The anomaly of the place nearest to the camera.</summary>
        public double Nearest { get; private set; }
        /// <summary>From the camera to it.</summary>
        public double Distance { get; private set; }

        /// <summary>An ellipse by its points at the anomalies 0, half a turn and a quarter, all from the camera.</summary>
        public void Ellipse(Vec at0, Vec atHalf, Vec atQuarter)
        {
            hyperbola = false;
            middle = (at0 + atHalf) * 0.5;
            a = (at0 - atHalf) * 0.5;
            b = atQuarter - middle;
            from = 0;
            to = 2 * Math.PI;
            Look();
        }

        /// <summary>A hyperbola by its points at the anomalies 0, 1 and -1, drawn between two anomalies.</summary>
        public void Hyperbola(Vec at0, Vec at1, Vec atMinus1, double from, double to)
        {
            hyperbola = true;
            b = (at1 - atMinus1) * (0.5 / Math.Sinh(1));
            a = ((at1 + atMinus1) * 0.5 - at0) * (1 / (Math.Cosh(1) - 1));
            middle = at0 - a;
            this.from = from;
            this.to = to;
            Look();
        }

        /// <summary>The place, from the camera.</summary>
        public Vec Place(double e) => middle + Bend(e);

        /// <summary>The second derivative by the anomaly (of an ellipse with the other sign, the length is what matters).</summary>
        Vec Bend(double e) => hyperbola ? a * Math.Cosh(e) + b * Math.Sinh(e) : a * Math.Cos(e) + b * Math.Sin(e);

        Vec Pace(double e) => hyperbola ? a * Math.Sinh(e) + b * Math.Cosh(e) : b * Math.Cos(e) - a * Math.Sin(e);

        /// <summary>How far a straight line of so big a step strays from the orbit at the nearest place, parts of the distance to it: times the focus of the camera, pixels.</summary>
        public double Stray(double step) => Bend(Nearest).Length * step * step / 8 / Distance;

        void Look()
        {
            double step = (to - from) / Looks, best = from, least = double.PositiveInfinity;
            for (int i = 0; i <= Looks; i++)
            {
                double d = Place(from + i * step).Length;
                if (!(d < least)) continue;
                least = d;
                best = from + i * step;
            }
            double low = best - step, high = best + step;
            if (hyperbola)
            {
                low = Math.Max(low, from);
                high = Math.Min(high, to);
            }
            double p = high - Golden * (high - low), q = low + Golden * (high - low), dp = Place(p).Length, dq = Place(q).Length;
            for (int n = 0; n < Turns; n++)
            {
                if (dp < dq)
                {
                    high = q;
                    q = p;
                    dq = dp;
                    p = high - Golden * (high - low);
                    dp = Place(p).Length;
                }
                else
                {
                    low = p;
                    p = q;
                    dp = dq;
                    q = low + Golden * (high - low);
                    dq = Place(q).Length;
                }
            }
            Nearest = (low + high) / 2;
            Distance = Place(Nearest).Length;
        }

        /// <summary>The anomalies for the first <paramref name="count"/> points, from the beginning of the line to its end; of an ellipse, from 0 to a full turn. One of the points stands at the
        /// nearest place itself.</summary>
        public void Fill(double[] at, int count)
        {
            at[0] = from;
            at[count - 1] = to;
            // the distance at which the step begins to grow, in the measure of the anomaly
            double pace = Pace(Nearest).Length;
            near = Math.Max(pace > 0 ? Distance / pace : 1, 1e-12);
            if (hyperbola)
            {
                double back = Nearest - from, ahead = to - Nearest;
                Spread(count - 1, back, ahead);
                int before = (int)Math.Round(Count(back)), after;
                before = Math.Max(back > 0 ? 1 : 0, Math.Min(count - 1 - (ahead > 0 ? 1 : 0), before));
                after = count - 1 - before;
                for (int i = 1; i < before; i++) at[i] = Nearest - Away(Count(back) * (before - i) / before);
                at[before] = Nearest;
                for (int i = 1; i < after; i++) at[before + i] = Nearest + Away(Count(ahead) * i / after);
                return;
            }
            // half a turn to both sides, and the row begins at the first anomaly past 0
            int inner = count - 2, side = inner / 2;
            Spread(inner, Math.PI, Math.PI);
            double start = Nearest - Math.Floor(Nearest / (2 * Math.PI)) * 2 * Math.PI, half = Count(Math.PI);
            int first = 0;
            for (int i = 0; i < inner; i++)
            {
                double e = Turned(i - side, half, side, start);
                if (e < 0) first = i + 1;
                else if (e >= 2 * Math.PI)
                {
                    first = i;
                    break;
                }
            }
            for (int i = 0; i < inner; i++)
            {
                double e = Turned((first + i) % inner - side, half, side, start);
                at[i + 1] = e < 0 ? e + 2 * Math.PI : e >= 2 * Math.PI ? e - 2 * Math.PI : e;
            }
        }

        double Turned(int i, double half, int side, double start)
        {
            double away = Away(half * Math.Abs(i) / (side + 0.5));
            return start + (i < 0 ? -away : away);
        }

        // The step at the distance u from the camera, both in the measure of the anomaly, is pace·√u, but no more than a share of u: the game leaves a straight line out when both its ends are off
        // the screen (VectorLine.BehindCamera), and close by, the root alone would put the points farther apart than the screen is wide.

        const double Share = 0.5;
        double near, root;

        /// <summary>Chooses the pace so that the line takes just so many steps.</summary>
        void Spread(int steps, double back, double ahead)
        {
            double low = -14, high = 3;
            for (int n = 0; n < 50; n++)
            {
                double middle = (low + high) / 2;
                root = Math.Exp(middle);
                if (Count(back) + Count(ahead) > steps) low = middle;
                else high = middle;
            }
            root = Math.Exp(high);
        }

        /// <summary>Where the step stops being a share of the distance.</summary>
        double Border => Math.Max(near, root * root / (Share * Share));

        /// <summary>How many steps it takes to go so far from the nearest place, and back: how far one gets with so many.</summary>
        double Count(double far)
        {
            double u = near + far, c = Border;
            return u <= c ? Math.Log(u / near) / Share : Math.Log(c / near) / Share + 2 * (Math.Sqrt(u) - Math.Sqrt(c)) / root;
        }

        double Away(double count)
        {
            double c = Border, close = Math.Log(c / near) / Share;
            if (count <= close) return near * Math.Exp(count * Share) - near;
            double r = Math.Sqrt(c) + (count - close) * root / 2;
            return r * r - near;
        }
    }
}
