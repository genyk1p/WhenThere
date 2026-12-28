using System;
using WhenThere.Core;
using NUnit.Framework;

namespace WhenThere.Tests
{
    public class FinderTests
    {
        const double Reach = 10;

        /// <summary>An orbit in the scaled space, its focus at the origin, and the camera of the map: 60 degrees high, 1440 pixels.</summary>
        sealed class Scene
        {
            public double A = 1000, E = 0.3;
            public double[] P = { 1, 0, 0 }, Q = { 0, 0, 1 };
            public readonly Eye Eye = new Eye { Focus = 720 / Math.Tan(Math.PI / 6) };

            public double[] At(double e)
            {
                double b = A * Math.Sqrt(Math.Abs(1 - E * E));
                double x = E < 1 ? A * (Math.Cos(e) - E) : A * (E - Math.Cosh(e)), y = E < 1 ? b * Math.Sin(e) : b * Math.Sinh(e);
                return new[] { P[0] * x + Q[0] * y, P[1] * x + Q[1] * y, P[2] * x + Q[2] * y };
            }

            public Seen See(double e)
            {
                double[] p = At(e);
                return Eye.Point(p[0], p[1], p[2]);
            }

            public Scene Look(double[] from, double[] at)
            {
                Eye.X = from[0];
                Eye.Y = from[1];
                Eye.Z = from[2];
                double[] f = Unit(new[] { at[0] - from[0], at[1] - from[1], at[2] - from[2] });
                double[] r = Unit(Cross(new[] { 0.01, 1, 0.02 }, f)), u = Cross(f, r);
                Eye.AheadX = f[0];
                Eye.AheadY = f[1];
                Eye.AheadZ = f[2];
                Eye.RightX = r[0];
                Eye.RightY = r[1];
                Eye.RightZ = r[2];
                Eye.UpX = u[0];
                Eye.UpY = u[1];
                Eye.UpZ = u[2];
                return this;
            }

            /// <summary>Puts the mouse on the place of the orbit, moved aside; false — the place is behind the camera or off the picture.</summary>
            public bool Point(double e, double right = 0, double up = 0)
            {
                Eye.MouseX = Eye.MouseY = 0;
                Seen s = See(e);
                if (s.Z <= 0) return false;
                Eye.MouseX = s.U / s.Z + right;
                Eye.MouseY = s.W / s.Z + up;
                return Math.Abs(Eye.MouseX) < 1720 && Math.Abs(Eye.MouseY) < 720;
            }

            public bool Find(out Found f)
            {
                var c = new Conic();
                f = default;
                return c.Ellipse(See(0), See(Math.PI), See(Math.PI / 2), Reach) && Finder.Nearest(c, Reach, out f);
            }

            public bool FindOpen(double from, double to, out Found f)
            {
                var c = new Conic();
                f = default;
                return c.Hyperbola(See(0), See(1), See(-1), from, to) && Finder.Nearest(c, Reach, out f);
            }

            /// <summary>As the game hands over a piece of the ship's own path: 48 points.</summary>
            public Drawn Draw(double from, double to, bool closed)
            {
                var d = new Drawn();
                double step = closed ? 2 * Math.PI / 48 : (to - from) / 47;
                d.Begin(48, closed, from, step);
                for (int i = 0; i < 48; i++) d.Points[i] = See(from + i * step);
                return d;
            }
        }

        static double[] Cross(double[] a, double[] b) => new[] { a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0] };

        static double[] Unit(double[] v)
        {
            double n = Math.Sqrt(v[0] * v[0] + v[1] * v[1] + v[2] * v[2]);
            return new[] { v[0] / n, v[1] / n, v[2] / n };
        }

        static double Apart(double a, double b) => Math.Abs(Math.IEEERemainder(a - b, 2 * Math.PI));

        [TestCase(0.0)]
        [TestCase(0.3)]
        [TestCase(0.9)]
        public void On_an_ellipse_the_place_under_the_mouse_is_found(double ecc)
        {
            var s = new Scene { E = ecc }.Look(new double[] { 300, 1900, -900 }, new double[] { 0, 0, 0 });
            for (double e = 0; e < 6.28; e += 0.1)
            {
                Assert.That(s.Point(e), Is.True);
                Assert.That(s.Find(out Found f), Is.True, "at " + e);
                Assert.That(Apart(f.Anomaly, e), Is.LessThan(1e-6), "at " + e);
                Assert.That(f.Pixels, Is.LessThan(1e-3));
            }
        }

        [Test]
        public void Beside_the_line_the_nearest_place_counts_and_far_from_it_nothing()
        {
            var s = new Scene().Look(new double[] { 0, 2000, 0 }, new double[] { 0, 0, 0 });
            s.Point(0);
            Seen p = s.See(-0.001), q = s.See(0.001);
            double du = q.U / q.Z - p.U / p.Z, dw = q.W / q.Z - p.W / p.Z, n = Math.Sqrt(du * du + dw * dw);
            double u = -dw / n, w = du / n; // across the line
            foreach (double aside in new[] { 6.0, -6.0 })
            {
                s.Point(0, u * aside, w * aside);
                Assert.That(s.Find(out Found f), Is.True);
                Assert.That(f.Pixels, Is.EqualTo(6).Within(0.05));
            }
            foreach (double aside in new[] { 12.0, -12, 300, -300 })
            {
                s.Point(0, u * aside, w * aside);
                Assert.That(s.Find(out _), Is.False, "" + aside);
            }
        }

        [Test]
        public void With_the_camera_close_to_the_line_it_is_found_all_along_the_picture()
        {
            int seen = 0;
            for (double at = 0; at < 6.28; at += 0.37)
            {
                var s = new Scene { E = 0.6 };
                double[] p = s.At(at);
                // the game draws the line while the camera is farther than 0.03 of the half-axis
                s.Look(new[] { p[0] + 12, p[1] + 26, p[2] - 10 }, p);
                for (double e = at - 0.3; e < at + 0.3; e += 0.0021)
                {
                    if (!s.Point(e, 2, -2)) continue;
                    seen++;
                    Assert.That(s.Find(out Found f), Is.True, at + " " + e);
                    // the nearest place may be another part of the line only when that is nearer still
                    Assert.That(f.Pixels, Is.LessThan(2.83 + 1.01));
                }
            }
            Assert.That(seen, Is.GreaterThan(500));
        }

        [Test]
        public void From_the_edge_the_half_nearer_to_the_camera_is_meant()
        {
            var s = new Scene { E = 0 }.Look(new double[] { 0, 0.001, -3000 }, new double[] { 0, 0, 0 });
            for (double e = 0.2; e < 2.9; e += 0.1)
            {
                Assert.That(s.Point(e, 0, 1), Is.True);
                Assert.That(s.Find(out Found f), Is.True);
                Assert.That(f.Place.Z, Is.LessThan(3000), "at " + e);
            }
        }

        /// <summary>At the far end of a long orbit a ship is slow: a pixel there is hours.</summary>
        [Test]
        public void On_a_long_arc_the_neighbouring_pieces_do_not_draw_the_place_aside()
        {
            var s = new Scene { E = 0.965 }.Look(new double[] { -900, 700, -2500 }, new double[] { -900, 0, 0 });
            for (double e = 0.3; e < 3.1; e += 0.013)
            {
                Assert.That(s.Point(e), Is.True);
                Assert.That(Finder.Nearest(s.Draw(0.2, 3.12, false), Reach, out Found f), Is.True);
                Assert.That(f.Anomaly, Is.EqualTo(e).Within(2e-3), "arc");
                Assert.That(s.Find(out f), Is.True);
                Assert.That(Apart(f.Anomaly, e), Is.LessThan(1e-6), "whole orbit at " + e);
            }
        }

        [Test]
        public void What_is_behind_the_camera_is_not_under_the_mouse()
        {
            var s = new Scene { E = 0 }.Look(new double[] { 0, 0, 1200 }, new double[] { 0, 0, 5000 });
            for (int x = -1700; x < 1700; x += 40)
                for (int y = -700; y < 700; y += 40)
                {
                    s.Eye.MouseX = x;
                    s.Eye.MouseY = y;
                    Assert.That(s.Find(out _), Is.False);
                }
        }

        [Test]
        public void On_a_hyperbola_only_the_drawn_part_answers()
        {
            var s = new Scene { A = 200, E = 1.4 }.Look(new double[] { 100, 4000, -500 }, new double[] { 0, 0, 0 });
            for (double e = 0.5; e < 2.3; e += 0.05)
            {
                Assert.That(s.Point(e), Is.True);
                Assert.That(s.FindOpen(0.4, 2.35, out Found f), Is.True, "at " + e);
                Assert.That(f.Anomaly, Is.EqualTo(e).Within(1e-6));
            }
            // behind the ship and past the end of the line
            Assert.That(s.Point(0), Is.True);
            Assert.That(s.FindOpen(0.4, 2.35, out _), Is.False);
            Assert.That(s.Point(2.6), Is.True);
            Assert.That(s.FindOpen(0.4, 2.35, out _), Is.False);
            Assert.That(s.FindOpen(2.4, 2.35, out _), Is.False, "already flown past the end of the line");
        }

        [Test]
        public void A_path_drawn_by_the_game_gives_the_same_place()
        {
            var s = new Scene { E = 0.6 }.Look(new double[] { 300, 1900, -900 }, new double[] { 0, 0, 0 });
            for (double e = -1; e < 2; e += 0.0303)
            {
                s.Point(e);
                Assert.That(Finder.Nearest(s.Draw(-1, 2, false), Reach, out Found f), Is.True);
                Assert.That(f.Anomaly, Is.EqualTo(e).Within(1e-3), "arc");
                Assert.That(Finder.Nearest(s.Draw(0, 0, true), Reach, out f), Is.True);
                Assert.That(Apart(f.Anomaly, e), Is.LessThan(2e-3), "whole orbit");
            }
        }

        [Test]
        public void The_ends_a_path_does_not_show_do_not_answer()
        {
            var s = new Scene { E = 0.6 }.Look(new double[] { 300, 1900, -900 }, new double[] { 0, 0, 0 });
            Drawn d = null;
            void Draw()
            {
                d = s.Draw(-1, 2, false);
                d.First = 2;
                d.Last = 44;
            }

            s.Point(-0.95);
            Draw();
            Assert.That(Finder.Nearest(d, Reach, out _), Is.False);
            s.Point(0.5);
            Draw();
            Assert.That(Finder.Nearest(d, Reach, out _), Is.True);
        }

        [Test]
        public void What_a_planet_hides_is_not_found_and_the_near_half_is()
        {
            var s = new Scene { E = 0 }.Look(new double[] { 0, 300, -3000 }, new double[] { 0, 0, 0 });
            s.Eye.Ball(0, 0, 0, 900);
            var c = new Conic();
            bool Find(out Found f)
            {
                f = default;
                return c.Ellipse(s.See(0), s.See(Math.PI), s.See(Math.PI / 2), Reach) && Finder.Nearest(c, Reach, out f, s.Eye);
            }

            s.Point(Math.PI / 2); // the far side: the camera is on the other one
            Assert.That(Find(out _), Is.False);
            s.Point(-Math.PI / 2);
            Assert.That(Find(out Found near), Is.True);
            Assert.That(Apart(near.Anomaly, -Math.PI / 2), Is.LessThan(1e-6));
            s.Point(0); // aside of the planet
            Assert.That(Find(out _), Is.True);

            s.A = 800; // under the surface
            s.Point(-Math.PI / 2);
            Assert.That(Find(out _), Is.False);

            s.Eye.NoBalls();
            Assert.That(Find(out _), Is.True);
            s.Eye.Ball(0, 0, -6000, 900); // behind the camera
            Assert.That(Find(out _), Is.True);
        }

        /// <summary>Nothing is missed and nothing nearer is passed by: against a plain search over 20 000 points, any camera, any orbit.</summary>
        [Test]
        public void Any_camera_and_any_orbit_agree_with_a_plain_search()
        {
            var r = new Random(7);
            int hits = 0;
            for (int n = 0; n < 1500; n++)
            {
                var s = new Scene { E = r.NextDouble() * 0.97 };
                s.P = Unit(new[] { r.NextDouble() - 0.5, r.NextDouble() - 0.5, r.NextDouble() - 0.5 });
                s.Q = Unit(Cross(s.P, new[] { r.NextDouble() - 0.5, r.NextDouble() - 0.5, r.NextDouble() - 0.5 }));
                double far = 1000 * Math.Pow(10, r.NextDouble() * 2.2 - 1.2);
                double[] at = r.Next(2) == 0 ? new double[] { 0, 0, 0 } : s.At(r.NextDouble() * 6.28), way = Unit(new[] { r.NextDouble() - 0.5, r.NextDouble() - 0.5, r.NextDouble() - 0.5 });
                s.Look(new[] { at[0] + way[0] * far, at[1] + way[1] * far, at[2] + way[2] * far }, at);
                if (!s.Point(r.NextDouble() * 6.28, r.NextDouble() * 24 - 12, r.NextDouble() * 24 - 12)) continue;

                double plain = double.PositiveInfinity;
                for (int i = 0; i < 20000; i++) plain = Math.Min(plain, s.See(i * Math.PI / 10000).Pixels);
                bool found = s.Find(out Found f);
                if (plain < Reach)
                {
                    Assert.That(found, Is.True, $"case {n}: missed a line {plain} pixels away");
                    Assert.That(f.Pixels, Is.LessThan(plain + 1.01), "case " + n);
                    hits++;
                }
                if (found) Assert.That(s.See(f.Anomaly).Pixels, Is.EqualTo(f.Pixels).Within(1e-6), "case " + n);
            }
            Assert.That(hits, Is.GreaterThan(500));
        }
    }
}
