using System;
using NUnit.Framework;
using WhenThere.Core;

namespace WhenThere.Tests
{
    public class StepsTests
    {
        const double Focus = 1247;
        static readonly double[] At = new double[181];

        /// <summary>The worst pixel by which the straight lines between the points stray from the orbit, as the camera sees it: the way across the look.</summary>
        static double Worst(Steps s, double[] at, int count)
        {
            double worst = 0;
            for (int i = 0; i + 1 < count; i++)
            {
                Assert.That(at[i + 1], Is.GreaterThanOrEqualTo(at[i]), $"the points go one after another ({i})");
                Vec p = s.Place(at[i]), q = s.Place(at[i + 1]), middle = s.Place((at[i] + at[i + 1]) / 2), chord = (p + q) * 0.5;
                worst = Math.Max(worst, (middle - chord).Length / Math.Min(middle.Length, chord.Length) * Focus);
            }
            return worst;
        }

        /// <summary>The game leaves out a straight line with both ends off the screen: beside the camera the points must stand closer than they are to it.</summary>
        static void NothingIsLeftOut(Steps s, double[] at, int count)
        {
            for (int i = 0; i + 1 < count; i++)
            {
                Vec p = s.Place(at[i]), q = s.Place(at[i + 1]);
                Assert.That((q - p).Length, Is.LessThan(0.8 * Math.Max(p.Length, q.Length)), $"{i}");
            }
        }

        /// <summary>An ellipse in the plane, the camera beside the place with this anomaly, above the plane.</summary>
        static Steps Seen(double a, double e, double place, double height, double outside = 0)
        {
            double b = a * Math.Sqrt(1 - e * e);
            Vec eye = new Vec(a * (Math.Cos(place) - e) * (1 + outside), b * Math.Sin(place) * (1 + outside), height);
            Vec P(double x) => new Vec(a * (Math.Cos(x) - e), b * Math.Sin(x), 0) - eye;
            var s = new Steps();
            s.Ellipse(P(0), P(Math.PI), P(Math.PI / 2));
            return s;
        }

        /// <summary>Edna: 94.08 million km, 6,000 km a unit; the camera 121.8 thousand km away. The game's line strays by hundreds of pixels.</summary>
        [Test]
        public void Edna()
        {
            const double a = 94.08e6 / 6;
            Steps s = Seen(a, 0.05, 2.9, 20300);
            Assert.That(s.Nearest, Is.EqualTo(2.9).Within(1e-6));
            Assert.That(s.Distance, Is.EqualTo(20300).Within(1));
            Assert.That(s.Stray(Math.PI / 90) * Focus, Is.GreaterThan(100), "the even points of the game");
            s.Fill(At, 181);
            Assert.That(At[0], Is.Zero);
            Assert.That(At[180], Is.EqualTo(2 * Math.PI));
            Assert.That(Worst(s, At, 181), Is.LessThan(0.6));
        }

        [Test]
        public void AnywhereOnAnyEllipse([Values(0, 0.2, 0.6, 0.9)] double e, [Values(0, 0.01, 1.7, 3.1415, 4.4, 6.28)] double place, [Values(1e-7, 1e-6, 1e-4, 0.01, 0.3)] double near)
        {
            Steps s = Seen(1e6, e, place, 1e6 * near);
            s.Fill(At, 181);
            for (int i = 0; i < 181; i++) Assert.That(At[i], Is.InRange(0, 2 * Math.PI + 1e-9));
            Assert.That(Worst(s, At, 181), Is.LessThan(e > 0.8 ? 4 : 1.6));
            NothingIsLeftOut(s, At, 181);
        }

        [Test]
        public void AHyperbola([Values(1.1, 1.5, 4)] double e, [Values(-0.9, 0, 0.4, 1)] double share, [Values(1e-5, 0.01, 1)] double near)
        {
            double end = Math.Acos(-1 / e), place = share * end, a = 1e5, b = a * Math.Sqrt(e * e - 1);
            Vec eye = new Vec(a * (e - Math.Cosh(place)), b * Math.Sinh(place), a * near);
            Vec P(double x) => new Vec(a * (e - Math.Cosh(x)), b * Math.Sinh(x), 0) - eye;
            var s = new Steps();
            s.Hyperbola(P(0), P(1), P(-1), -end, end);
            s.Fill(At, 180);
            Assert.That(At[0], Is.EqualTo(-end));
            Assert.That(At[179], Is.EqualTo(end));
            Assert.That(Worst(s, At, 180), Is.LessThan(2.5));
            NothingIsLeftOut(s, At, 180);
        }
    }
}
