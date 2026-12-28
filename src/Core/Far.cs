using System.Globalization;

namespace WhenThere.Core
{
    public enum Unit
    {
        Metres,
        Kilometres,
        MillionKilometres,
    }

    /// <summary>A distance in the fewest words: 450 m, 87.3 km, 49 012 km, 2.7 million km.</summary>
    public static class Far
    {
        static readonly NumberFormatInfo Comma = new NumberFormatInfo { NumberDecimalSeparator = ",", NumberGroupSeparator = "\u00A0" };

        /// <param name="comma">2,7 and 49 012 instead of 2.7 and 49,012.</param>
        public static string Say(double metres, bool comma, out Unit unit)
        {
            NumberFormatInfo f = comma ? Comma : NumberFormatInfo.InvariantInfo;
            double much = metres < 0 ? -metres : metres;
            // the borders are those of the rounded numbers: never «1,000.0 km»
            if (much < 999.5)
            {
                unit = Unit.Metres;
                return metres.ToString("N0", f);
            }
            unit = Unit.Kilometres;
            if (much < 999.95e3) return (metres / 1e3).ToString("N1", f);
            if (much < 999999.5e3) return (metres / 1e3).ToString("N0", f);
            unit = Unit.MillionKilometres;
            return (metres / 1e9).ToString("N1", f);
        }
    }
}
