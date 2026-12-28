using NUnit.Framework;
using WhenThere.Core;

namespace WhenThere.Tests
{
    public class FarTests
    {
        [TestCase(12, "12", Unit.Metres)]
        [TestCase(999.4, "999", Unit.Metres)]
        [TestCase(999.6, "1,0", Unit.Kilometres)]
        [TestCase(87345, "87,3", Unit.Kilometres)]
        [TestCase(999949, "999,9", Unit.Kilometres)]
        [TestCase(999960, "1\u00A0000", Unit.Kilometres)]
        [TestCase(2557000, "2\u00A0557", Unit.Kilometres)]
        [TestCase(49012345, "49\u00A0012", Unit.Kilometres)]
        [TestCase(999999400, "999\u00A0999", Unit.Kilometres)]
        [TestCase(999999600, "1,0", Unit.MillionKilometres)]
        [TestCase(43.8e9, "43,8", Unit.MillionKilometres)]
        [TestCase(-3210, "-3,2", Unit.Kilometres)]
        public void Russian(double metres, string number, Unit unit)
        {
            Assert.That(Far.Say(metres, true, out Unit u), Is.EqualTo(number));
            Assert.That(u, Is.EqualTo(unit));
        }

        [Test]
        public void English()
        {
            Assert.That(Far.Say(2557000, false, out _), Is.EqualTo("2,557"));
            Assert.That(Far.Say(2.7e9, false, out _), Is.EqualTo("2.7"));
        }
    }
}
