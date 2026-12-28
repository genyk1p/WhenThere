using System;
using System.Collections.Generic;
using System.Linq;
using WhenThere.Core;
using NUnit.Framework;

namespace WhenThere.Tests
{
    public class TimeTests
    {
        const double Day = 21600, Period = 100 * Day, Motion = 2 * Math.PI / Period;

        [Test]
        public void The_next_pass_is_always_ahead()
        {
            Assert.That(Flight.NextPass(0, Math.PI, 0.5, Motion), Is.EqualTo(Period / 2).Within(1e-3), "from the periapsis to the apoapsis");
            Assert.That(Flight.NextPass(Math.PI, 0, 0.5, Motion), Is.EqualTo(Period / 2).Within(1e-3), "through the periapsis");
            double back = Flight.NextPass(6, 0.2, 0.5, Motion);
            Assert.That(back, Is.GreaterThan(0).And.LessThan(Period / 10), "a little over the periapsis");
            Assert.That(Flight.NextPass(0.2, 0.1, 0.5, Motion), Is.GreaterThan(0.95 * Period).And.LessThan(Period), "just missed: a whole period");
            Assert.That(Flight.NextPass(-1, 2 * Math.PI - 1, 0.5, Motion), Is.EqualTo(0).Within(1e-3).Or.EqualTo(Period).Within(1e-3));
        }

        [Test]
        public void An_arc_over_the_periapsis_counts_on()
        {
            double t = Flight.Seconds(-0.5, 0.5, 0.2, Motion);
            Assert.That(t, Is.EqualTo(2 * (0.5 - 0.2 * Math.Sin(0.5)) / Motion).Within(1e-3));
            Assert.That(Flight.Seconds(0.5, -0.5, 0.2, Motion), Is.EqualTo(-t).Within(1e-3), "and back it is the past");
        }

        [Test]
        public void A_hyperbola_flies_once()
        {
            double t = Flight.Seconds(-1, 2, 1.5, 1e-4);
            Assert.That(t, Is.EqualTo((1.5 * Math.Sinh(2) - 2 + 1.5 * Math.Sinh(1) - 1) / 1e-4).Within(1e-3));
        }

        static Row R(object who, double px, double days, bool own = false, Way way = Way.Both) => new Row { Who = who, Pixels = px, UT = days * Day, Own = own, Way = way };

        static string Order(params Row[] rows)
        {
            List<Row> l = rows.ToList();
            Rows.Arrange(l, 0);
            return string.Join(" ", l.Select(r => r.Who + (r.Way == Way.Both ? "" : r.Way == Way.WithManeuver ? "+" : "-")));
        }

        [Test]
        public void The_own_ship_is_first_then_the_nearer_line()
        {
            Assert.That(Order(R("Duna", 1, 5), R("Eve", 8, 1), R("ship", 9, 3, true)), Is.EqualTo("ship Duna Eve"));
        }

        [Test]
        public void At_a_crossing_the_one_who_comes_first_goes_first()
        {
            Assert.That(Order(R("Duna", 0.3, 135), R("probe", 2.6, 120)), Is.EqualTo("probe Duna"));
        }

        [Test]
        public void Both_paths_of_the_ship_are_kept()
        {
            Assert.That(Order(R("ship", 1, 5, true, Way.WithManeuver), R("ship", 7, 5, true, Way.WithoutManeuver)), Is.EqualTo("ship+ ship-"));
        }

        [Test]
        public void Two_pieces_that_meet_become_one_and_two_passes_stay_two()
        {
            Assert.That(Order(R("ship", 4, 120, true), R("ship", 1, 120.5, true)), Is.EqualTo("ship"));
            Assert.That(Order(R("ship", 4, 120, true), R("ship", 1, 160, true)), Is.EqualTo("ship ship"));
            var l = new List<Row> { R("ship", 4, 120, true), R("ship", 1, 120.5, true) };
            Rows.Arrange(l, 0);
            Assert.That(l[0].Pixels, Is.EqualTo(1), "the nearer of the two is kept");
        }
    }
}
