using System;

namespace WhenThere.Core
{
    /// <summary>The time between two places of an orbit, by their eccentric (hyperbolic) anomalies.</summary>
    public static class Flight
    {
        /// <summary>Seconds from one anomaly to the other. A full turn of the anomaly is a full period, so the sign and the number of turns are kept.</summary>
        /// <param name="meanMotion">Radians a second.</param>
        public static double Seconds(double from, double to, double eccentricity, double meanMotion) =>
            (Mean(to, eccentricity) - Mean(from, eccentricity)) / meanMotion;

        /// <summary>The same for a closed orbit: the next pass, from 0 to a period.</summary>
        public static double NextPass(double from, double to, double eccentricity, double meanMotion)
        {
            double turn = 2 * Math.PI / meanMotion, t = Seconds(from, to, eccentricity, meanMotion) % turn;
            return t < 0 ? t + turn : t;
        }

        static double Mean(double e, double eccentricity) => eccentricity < 1 ? e - eccentricity * Math.Sin(e) : eccentricity * Math.Sinh(e) - e;
    }
}
