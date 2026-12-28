using System;

namespace WhenThere.Core
{
    /// <summary>A line of the map: points at even steps of its anomaly, and the line between them.</summary>
    public abstract class Curve
    {
        /// <summary>The points; only the first <see cref="Count"/> are in use, the array is kept from line to line.</summary>
        public Seen[] Points = new Seen[0];
        public int Count;

        /// <summary>The last point is joined to the first.</summary>
        public bool Closed;

        /// <summary>The anomaly of the first point and the step to the next, radians.</summary>
        public double From, Step;

        /// <summary>The first and the last piece that is drawn; piece i goes from point i to the next one.</summary>
        public int First, Last;

        public double Anomaly(int piece, double share) => From + (piece + share) * Step;

        /// <summary>The place on piece <paramref name="piece"/>, share 0…1 of the way to the next point.</summary>
        public abstract Seen Between(int piece, double share);

        /// <summary>The point; past the ends of an open line, where it would go on straight.</summary>
        protected Seen Around(int i)
        {
            if (Closed) return Points[(i % Count + Count) % Count];
            if (i < 0) return Points[0] * 2 - Points[1];
            if (i >= Count) return Points[Count - 1] * 2 - Points[Count - 2];
            return Points[i];
        }

        public Seen At(int i) => Around(i);

        protected void Room(int count)
        {
            Count = count;
            if (Points.Length < count) Points = new Seen[count];
        }
    }

    /// <summary>The whole orbit of a planet or of another ship: middle + a·cos + b·sin of the eccentric anomaly; for a hyperbola cosh and sinh.</summary>
    public sealed class Conic : Curve
    {
        /// <summary>Even; 48 points are 7.5 degrees apart.</summary>
        const int Pieces = 48;
        static readonly double[] Cos = new double[Pieces], Sin = new double[Pieces];

        Seen middle, a, b;
        bool hyperbola;

        static Conic()
        {
            for (int i = 0; i < Pieces; i++)
            {
                Cos[i] = Math.Cos(2 * Math.PI * i / Pieces);
                Sin[i] = Math.Sin(2 * Math.PI * i / Pieces);
            }
        }

        /// <summary>An ellipse by three of its points: at the anomalies 0, half a turn and a quarter. False — the mouse is too far from all of it.</summary>
        public bool Ellipse(Seen at0, Seen atHalf, Seen atQuarter, double reach)
        {
            hyperbola = false;
            middle = (at0 + atHalf) * 0.5;
            a = (at0 - atHalf) * 0.5;
            b = atQuarter - middle;
            // no point of it is nearer to the mouse than this: most of the orbits of the map end here
            double least = Side(middle) - Side(a) - Side(b);
            if (least > reach * (middle.Z + Math.Abs(a.Z) + Math.Abs(b.Z))) return false;

            Closed = true;
            From = 0;
            Step = 2 * Math.PI / Pieces;
            Room(Pieces);
            for (int i = 0; i < Pieces; i++)
            {
                double c = Cos[i], s = Sin[i];
                Points[i] = new Seen(middle.U + a.U * c + b.U * s, middle.W + a.W * c + b.W * s, middle.Z + a.Z * c + b.Z * s);
            }
            First = 0;
            Last = Pieces - 1;
            return true;
        }

        /// <summary>A hyperbola by its points at the anomalies 0, 1 and -1, drawn between two anomalies.</summary>
        public bool Hyperbola(Seen at0, Seen at1, Seen atMinus1, double from, double to)
        {
            if (!(to > from)) return false;
            hyperbola = true;
            b = (at1 - atMinus1) * (0.5 / Math.Sinh(1));
            a = ((at1 + atMinus1) * 0.5 - at0) * (1 / (Math.Cosh(1) - 1));
            middle = at0 - a;

            Closed = false;
            From = from;
            Step = (to - from) / Pieces;
            Room(Pieces + 1);
            for (int i = 0; i <= Pieces; i++) Points[i] = Place(From + i * Step);
            First = 0;
            Last = Pieces - 1;
            return true;
        }

        public override Seen Between(int piece, double share) => Place(Anomaly(piece, share));

        Seen Place(double e) => hyperbola ? middle + a * Math.Cosh(e) + b * Math.Sinh(e) : middle + a * Math.Cos(e) + b * Math.Sin(e);

        static double Side(Seen v) => Math.Sqrt(v.U * v.U + v.W * v.W);
    }

    /// <summary>
    /// A piece of a ship's own path as the game has drawn it: its points, wherever the game has put them (by a setting it draws the path past a planet where the planet
    /// is now or where it will be then), and the same smooth line through them.
    /// </summary>
    public sealed class Drawn : Curve
    {
        public void Begin(int count, bool closed, double from, double step)
        {
            Room(count);
            Closed = closed;
            From = from;
            Step = step;
            First = 0;
            Last = closed ? count - 1 : count - 2;
        }

        public override Seen Between(int piece, double share)
        {
            // Catmull-Rom; the game's own spline (VectorLine.MakeSpline) differs from it by less than a tenth of a pixel. The points stand at even steps of the anomaly, so the share is a share of the step
            Seen p0 = Around(piece - 1), p1 = Around(piece), p2 = Around(piece + 1), p3 = Around(piece + 2);
            double t = share, t2 = t * t, t3 = t2 * t;
            return p0 * (0.5 * (-t3 + 2 * t2 - t)) + p1 * (0.5 * (3 * t3 - 5 * t2 + 2)) + p2 * (0.5 * (-3 * t3 + 4 * t2 + t)) + p3 * (0.5 * (t3 - t2));
        }
    }
}
