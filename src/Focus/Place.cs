using UnityEngine;
using WhenThere.Core;

namespace WhenThere
{
    /// <summary>A place on a line of the map: a piece of path or a whole orbit, and the angle on it. The orbit is a copy: the game rewrites its own pieces at each change of a
    /// maneuver, and the place must stay where it was.</summary>
    internal sealed class Place
    {
        readonly Orbit orbit;
        readonly double angle;
        public readonly double UT;

        /// <param name="angle">The true anomaly, radians.</param>
        public Place(Orbit orbit, double angle, double ut)
        {
            this.orbit = new Orbit(orbit);
            this.angle = angle;
            UT = ut;
        }

        public Orbit Orbit => orbit;

        /// <summary>Where it is now in the scaled space: around the body as it stands at this moment, so a point of a path past the Mun goes with the Mun.</summary>
        public Vector3d Now => ScaledSpace.LocalToScaledSpace(orbit.getPositionFromTrueAnomaly(angle));

        /// <summary>To the middle of the body it goes around, metres.</summary>
        public double Radius => orbit.RadiusAtTrueAnomaly(angle);

        public bool Real
        {
            get
            {
                double all = Now.sqrMagnitude;
                return !double.IsNaN(all) && !double.IsInfinity(all);
            }
        }

        /// <summary>The place of the game's own menu; null — there is none: the menu of an icon, of a mark on the ground, of another mod.</summary>
        public static Place Of(IScreenCaster menu)
        {
            if (menu is PatchedConics.PatchCastHit own) return own.pr?.patch == null ? null : new Place(own.pr.patch, own.mouseTA, own.UTatTA);
            if (!(menu is OrbitRendererBase.OrbitCastHit other) || other.driver?.orbit?.referenceBody == null) return null;
            // a click on the icon fills in neither of these (OrbitTargeter.TargetCastNodes)
            if (other.UTatTA == 0 && other.radiusAtTA == 0) return null;
            Orbit o = other.driver.orbit;
            double now = Planetarium.GetUniversalTime(), here = o.EccentricAnomalyAtUT(now), there = o.GetEccentricAnomaly(other.mouseTA);
            double wait = o.eccentricity < 1 ? Flight.NextPass(here, there, o.eccentricity, o.meanMotion) : Flight.Seconds(here, there, o.eccentricity, o.meanMotion);
            return new Place(o, other.mouseTA, now + wait);
        }
    }
}
