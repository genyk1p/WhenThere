using System;
using KSP.Localization;
using WhenThere.Core;

namespace WhenThere
{
    /// <summary>How far the target will be when the own ship comes to the place: the game tells it only of the nearest approach it has found, and that may be one of the next turns.</summary>
    internal static class Aim
    {
        public static ITargetable Now => FlightGlobals.fetch != null ? FlightGlobals.fetch.VesselTarget : null;

        /// <summary>A line for the label; null — no target, or not the path of the own ship.</summary>
        public static string Line(Hit h)
        {
            ITargetable target = Now;
            Vessel ship = FlightGlobals.ActiveVessel;
            // a tracking station of the first level draws the own path as one whole orbit
            if (target == null || ship == null || !ReferenceEquals(h.Who, ship) && !(h.Who is OrbitDriver d && d.vessel == ship)) return null;
            var body = target as CelestialBody;
            // round the target itself the player looks for the height, not for the way to the middle of the planet
            if (body != null && h.Orbit.referenceBody == body) return Localizer.Format("#WhenThere_Above", Words(h.Orbit.RadiusAtTrueAnomaly(h.Angle) - body.Radius));
            Vector3d? there = body != null ? PlaceOf(body, h.UT) : PlaceOf(target.GetVessel(), h.UT);
            if (there == null) return null;
            Vector3d here = h.Orbit.getRelativePositionAtUT(h.UT).xzy + PlaceOf(h.Orbit.referenceBody, h.UT);
            double far = (there.Value - here).magnitude;
            return double.IsNaN(far) || double.IsInfinity(far) ? null : Localizer.Format("#WhenThere_ToTarget", Words(far));
        }

        static string Words(double metres)
        {
            string number = Far.Say(metres, Localizer.CurrentLanguage == "ru", out Unit unit);
            return Localizer.Format(unit == Unit.Metres ? "#WhenThere_M" : unit == Unit.Kilometres ? "#WhenThere_Km" : "#WhenThere_MKm", number);
        }

        // From the star, and all of that one moment: Orbit.getPositionAtUT adds the way of the ship to where the planet is now.

        static Vector3d PlaceOf(CelestialBody b, double ut)
        {
            Vector3d all = Vector3d.zero;
            for (; b != null && b.orbitDriver != null && b.orbit != null && b.referenceBody != b; b = b.referenceBody) all += b.orbit.getRelativePositionAtUT(ut).xzy;
            return all;
        }

        /// <summary>A ship by its present orbit; a landed one turns with its planet. Null for a target that is neither a planet nor a ship (a place some mod has chosen).</summary>
        static Vector3d? PlaceOf(Vessel v, double ut)
        {
            if (v == null || v.orbit == null || v.orbit.referenceBody == null) return null;
            CelestialBody b = v.orbit.referenceBody;
            return PlaceOf(b, ut) + (v.LandedOrSplashed ? Turned(v, b, ut - Planetarium.GetUniversalTime()) : v.orbit.getRelativePositionAtUT(ut).xzy);
        }

        static Vector3d Turned(Vessel v, CelestialBody b, double seconds)
        {
            Vector3d r = v.GetWorldPos3D() - b.position, pace = b.getRFrmVel(v.GetWorldPos3D());
            double fast = b.angularVelocity.magnitude;
            if (!(fast > 0) || !(pace.magnitude > 0)) return r;
            Vector3d axis = b.angularVelocity / fast, along = axis * Vector3d.Dot(axis, r), arm = r - along;
            double angle = fast * seconds;
            return along + arm * Math.Cos(angle) + pace.normalized * (arm.magnitude * Math.Sin(angle));
        }
    }
}
