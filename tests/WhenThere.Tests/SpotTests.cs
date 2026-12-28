using System.Collections.Generic;
using NUnit.Framework;
using WhenThere.Core;

namespace WhenThere.Tests
{
    public class SpotTests
    {
        static readonly Box Screen = new Box(-1000, -500, 1000, 500);

        static Box Choose(double x, double y, ref int kept, params Box[] busy) => Spot.Choose(x, y, 200, 60, Screen, new List<Box>(busy), ref kept);

        static double Covered(Box b, params Box[] busy)
        {
            double all = 0;
            foreach (Box o in busy) all += b.Common(o, 0);
            return all;
        }

        [Test]
        public void RightBelowThePointerWhenNothingIsInTheWay()
        {
            int kept = Spot.None;
            Box b = Choose(0, 0, ref kept);
            Assert.That((b.Left, b.Top), Is.EqualTo((18.0, -16.0)));
        }

        [Test]
        public void PastTheWordsOfAnIcon()
        {
            // the caption of an icon hangs right below it
            var caption = new Box(-60, -70, 90, -14);
            int kept = Spot.None;
            Box b = Choose(0, 0, ref kept, caption);
            Assert.That(b.Bottom, Is.GreaterThan(0), "above the pointer");
            Assert.That(b.Common(caption, 6), Is.Zero);
        }

        [Test]
        public void KeepsItsPlaceWhileItIsFree()
        {
            int kept = Spot.None;
            Choose(0, 0, ref kept, new Box(20, -70, 90, -14));
            int was = kept;
            Assert.That(was, Is.Not.Zero);
            Choose(5, 0, ref kept);
            Assert.That(kept, Is.EqualTo(was), "the first corner is free again, the label does not jump back");
        }

        [Test]
        public void OnTheScreenAtEveryEdge([Values(-1000, 0, 1000)] int x, [Values(-500, 0, 500)] int y)
        {
            int kept = Spot.None;
            Box b = Choose(x, y, ref kept);
            Assert.That(Screen.Holds(b));
            var caption = new Box(x - 60, y - 70, x + 90, y - 14);
            kept = Spot.None;
            b = Choose(x, y, ref kept, caption);
            Assert.That(Screen.Holds(b));
            Assert.That(Covered(b, caption), Is.Zero);
        }

        [Test]
        public void AllFourCornersAreTaken()
        {
            Box[] busy = { new Box(-150, -80, -5, 80), new Box(5, -80, 150, 80) };
            int kept = Spot.None;
            Box b = Choose(0, 0, ref kept, busy);
            Assert.That(kept, Is.GreaterThanOrEqualTo(4));
            Assert.That(Covered(b, busy), Is.Zero);
            Assert.That(Screen.Holds(b));
            int was = kept;
            Choose(1, 1, ref kept, busy);
            Assert.That(kept, Is.EqualTo(was));
        }
    }
}
