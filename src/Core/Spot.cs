using System;
using System.Collections.Generic;

namespace WhenThere.Core
{
    /// <summary>A rectangle on the canvas; Y goes up.</summary>
    public readonly struct Box
    {
        public readonly double Left, Bottom, Right, Top;

        public Box(double left, double bottom, double right, double top)
        {
            Left = left;
            Bottom = bottom;
            Right = right;
            Top = top;
        }

        /// <summary>The area the two have in common, with this much of a gap wanted between them.</summary>
        public double Common(Box other, double gap)
        {
            double w = Math.Min(Right, other.Right + gap) - Math.Max(Left, other.Left - gap), h = Math.Min(Top, other.Top + gap) - Math.Max(Bottom, other.Bottom - gap);
            return w > 0 && h > 0 ? w * h : 0;
        }

        public bool Holds(Box other) => other.Left >= Left && other.Right <= Right && other.Bottom >= Bottom && other.Top <= Top;
    }

    /// <summary>
    /// Where the label stands beside the mouse: it must not lie on the words of the game's own icons. The first free corner of four: right below the pointer, right above, left above, left
    /// below; none is free — pushed away from the pointer past what is in the way. A place once taken is kept while it is free, so the label does not jump.
    /// </summary>
    public static class Spot
    {
        /// <summary>From the tip of the pointer to the corner of the label, to the right and down; to the other sides there is no pointer to pass by.</summary>
        const double Aside = 18, Below = 16, OtherSide = 8;
        const double Gap = 6;
        const int Corners = 4;
        public const int None = -1;

        /// <param name="kept">The place it stood at the last time; <see cref="None"/> for a label that has just appeared.</param>
        public static Box Choose(double x, double y, double width, double height, Box screen, List<Box> busy, ref int kept)
        {
            if (kept >= 0 && kept < Corners && Free(Corner(kept, x, y, width, height), screen, busy)) return Corner(kept, x, y, width, height);
            for (int k = 0; k < Corners; k++)
            {
                Box b = Corner(k, x, y, width, height);
                if (!Free(b, screen, busy)) continue;
                kept = k;
                return b;
            }
            if (kept >= Corners)
            {
                Box b = Pushed(kept, x, y, width, height, screen, busy);
                if (Covered(b, busy) == 0) return b;
            }
            Box best = default;
            double least = double.PositiveInfinity, nearest = double.PositiveInfinity;
            for (int k = Corners; k < 3 * Corners; k++)
            {
                Box b = Pushed(k, x, y, width, height, screen, busy), c = Corner(k % Corners, x, y, width, height);
                double covered = Covered(b, busy), far = Math.Abs(b.Left - c.Left) + Math.Abs(b.Top - c.Top);
                if (covered > least || covered == least && far >= nearest) continue;
                best = b;
                least = covered;
                nearest = far;
                kept = k;
            }
            return best;
        }

        static bool Right(int corner) => corner < 2;
        static bool Under(int corner) => corner == 0 || corner == 3;

        static Box Corner(int k, double x, double y, double width, double height)
        {
            double left = Right(k) ? x + Aside : x - OtherSide - width, top = Under(k) ? y - Below : y + OtherSide + height;
            return At(left, top, width, height);
        }

        static Box At(double left, double top, double width, double height) => new Box(left, top - height, left + width, top);

        /// <summary>From a corner, sideways (4…7) or up and down (8…11), past everything in the way, and back onto the screen.</summary>
        static Box Pushed(int place, double x, double y, double width, double height, Box screen, List<Box> busy)
        {
            int k = place % Corners;
            bool sideways = place < 2 * Corners;
            Box b = Corner(k, x, y, width, height);
            for (int turn = 0; turn <= busy.Count; turn++)
            {
                bool moved = false;
                foreach (Box o in busy)
                {
                    if (b.Common(o, Gap) == 0) continue;
                    b = sideways ? At(Right(k) ? o.Right + Gap : o.Left - Gap - width, b.Top, width, height) : At(b.Left, Under(k) ? o.Bottom - Gap : o.Top + Gap + height, width, height);
                    moved = true;
                }
                if (!moved) break;
            }
            return At(Math.Max(screen.Left, Math.Min(screen.Right - width, b.Left)), Math.Min(screen.Top, Math.Max(screen.Bottom + height, b.Top)), width, height);
        }

        static bool Free(Box b, Box screen, List<Box> busy) => screen.Holds(b) && Covered(b, busy) == 0;

        static double Covered(Box b, List<Box> busy)
        {
            double all = 0;
            foreach (Box o in busy) all += b.Common(o, Gap);
            return all;
        }
    }
}
