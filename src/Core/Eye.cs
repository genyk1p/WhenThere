using System;
using System.Collections.Generic;

namespace WhenThere.Core
{
    /// <summary>
    /// A point of the map as the mouse sees it: U / Z and W / Z are pixels from the mouse to the point, right and up; Z is its depth before the camera.
    /// All three are linear in the place of the point, so sums and multiples of points and vectors are exact, also behind the camera, where pixels mean nothing.
    /// </summary>
    public readonly struct Seen
    {
        public readonly double U, W, Z;

        public Seen(double u, double w, double z)
        {
            U = u;
            W = w;
            Z = z;
        }

        public static Seen operator +(Seen a, Seen b) => new Seen(a.U + b.U, a.W + b.W, a.Z + b.Z);
        public static Seen operator -(Seen a, Seen b) => new Seen(a.U - b.U, a.W - b.W, a.Z - b.Z);
        public static Seen operator *(Seen a, double k) => new Seen(a.U * k, a.W * k, a.Z * k);

        /// <summary>Pixels to the mouse; infinite for a point behind the camera.</summary>
        public double Pixels => Z > 0 ? Math.Sqrt(U * U + W * W) / Z : double.PositiveInfinity;
    }

    /// <summary>The camera of the map and the mouse on its picture. Places are those of the scaled space, in doubles.</summary>
    public sealed class Eye
    {
        public double X, Y, Z;
        public double RightX, RightY, RightZ, UpX, UpY, UpZ, AheadX, AheadY, AheadZ;

        /// <summary>Pixels per unit of tangent: half the height of the picture over the tangent of half the angle of view.</summary>
        public double Focus;

        /// <summary>From the middle of the picture to the mouse, pixels.</summary>
        public double MouseX, MouseY;

        /// <summary>The planets that can hide a line, as the camera sees them: right, up, ahead, radius.</summary>
        readonly List<(double X, double Y, double Z, double R)> balls = new List<(double, double, double, double)>();

        public void NoBalls() => balls.Clear();

        /// <summary>A planet; one that is behind the camera or less than a pixel wide hides nothing.</summary>
        public void Ball(double x, double y, double z, double radius)
        {
            x -= X;
            y -= Y;
            z -= Z;
            double ahead = x * AheadX + y * AheadY + z * AheadZ;
            if (ahead + radius <= 0 || radius * Focus < 0.5 * ahead) return;
            balls.Add((x * RightX + y * RightY + z * RightZ, x * UpX + y * UpY + z * UpZ, ahead, radius));
        }

        /// <summary>Whether a planet stands between the camera and the place, or the place is inside it.</summary>
        public bool Hidden(Seen p)
        {
            if (balls.Count == 0) return false;
            double x = (p.U + MouseX * p.Z) / Focus, y = (p.W + MouseY * p.Z) / Focus, z = p.Z, far = x * x + y * y + z * z;
            foreach (var b in balls)
            {
                double t = far > 0 ? (b.X * x + b.Y * y + b.Z * z) / far : 0;
                if (t <= 0) continue;
                if (t > 1) t = 1;
                double dx = b.X - x * t, dy = b.Y - y * t, dz = b.Z - z * t;
                if (dx * dx + dy * dy + dz * dz < b.R * b.R) return true;
            }
            return false;
        }

        public Seen Point(double x, double y, double z) => Vector(x - X, y - Y, z - Z);

        public Seen Vector(double x, double y, double z)
        {
            double ahead = x * AheadX + y * AheadY + z * AheadZ;
            return new Seen(
                (x * RightX + y * RightY + z * RightZ) * Focus - MouseX * ahead,
                (x * UpX + y * UpY + z * UpZ) * Focus - MouseY * ahead,
                ahead);
        }
    }
}
