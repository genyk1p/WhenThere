using System;
using System.Collections.Generic;

namespace WhenThere.Core
{
    /// <summary>Which of the ship's two paths: with a maneuver planned they part at it.</summary>
    public enum Way
    {
        /// <summary>No maneuver, or the place comes before it.</summary>
        Both,
        WithManeuver,
        WithoutManeuver,
    }

    /// <summary>One line under the mouse.</summary>
    public class Row
    {
        /// <summary>Who flies there: one object for all lines of one ship.</summary>
        public object Who;
        public Way Way;
        /// <summary>The ship the player flies (in the tracking station, the chosen one).</summary>
        public bool Own;
        public double Pixels, UT;
    }

    public static class Rows
    {
        /// <summary>Not more in the label.</summary>
        public const int Most = 4;
        /// <summary>Lines whose distances to the mouse differ by less are equally near: the one who comes first goes first.</summary>
        const double EquallyNear = 3;

        /// <summary>Puts the lines in the order of the label: the own ship, then the nearer to the mouse. Two pieces of one path that meet under the mouse become one.</summary>
        public static void Arrange<T>(List<T> rows, double now) where T : Row
        {
            for (int i = rows.Count - 1; i > 0; i--)
                for (int j = 0; j < i; j++)
                {
                    T a = rows[j], b = rows[i];
                    if (!ReferenceEquals(a.Who, b.Who) || a.Way != b.Way || !SameTime(a.UT, b.UT, now)) continue;
                    if (b.Pixels < a.Pixels) rows[j] = b;
                    rows.RemoveAt(i);
                    break;
                }
            rows.Sort(Compare);
        }

        static bool SameTime(double a, double b, double now) => Math.Abs(a - b) <= Math.Max(60, 0.02 * (Math.Max(a, b) - now));

        static int Compare(Row a, Row b)
        {
            if (a.Own != b.Own) return a.Own ? -1 : 1;
            int near = Math.Floor(a.Pixels / EquallyNear).CompareTo(Math.Floor(b.Pixels / EquallyNear));
            return near != 0 ? near : a.UT.CompareTo(b.UT);
        }
    }
}
