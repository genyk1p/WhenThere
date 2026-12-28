using KSP.Localization;
using UnityEngine;

namespace WhenThere
{
    /// <summary>What the camera of the map stands at: an object of the map like a planet or the mark of a maneuver, without a body of its own. It is moved in LateUpdate, as the
    /// game moves its planets.</summary>
    internal sealed class FocusPoint : MapObject
    {
        Place place;

        public static FocusPoint Create(Place place)
        {
            // the game writes «Focus: name» on the screen and takes the name of the object
            var p = new GameObject(Localizer.Format("#WhenThere_Point", KSPUtil.PrintDateCompact(place.UT, true))).AddComponent<FocusPoint>();
            p.place = place;
            p.type = ObjectType.Generic;
            p.orbit = place.Orbit; // the lines of orbits ask the target of the camera for its body through it
            p.DisplayName = p.name;
            p.OnLateUpdate();
            return p;
        }

        protected override void OnLateUpdate()
        {
            if (place != null) transform.position = place.Now;
        }
    }
}
