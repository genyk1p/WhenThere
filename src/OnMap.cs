using System.Collections.Generic;
using KSP.UI;
using UnityEngine;
using UnityEngine.EventSystems;

namespace WhenThere
{
    internal static class OnMap
    {
        /// <summary>The map is open, and the mouse is over the map itself, not over something that lies on it.</summary>
        public static bool Free()
        {
            if (!MapView.MapIsEnabled || PlanetariumCamera.fetch == null || PlanetariumCamera.fetch.target == null) return false;
            if (UIMasterController.Instance == null || !UIMasterController.Instance.IsUIShowing) return false; // F2
            if (!Application.isFocused) return false;
            Vector3 m = Input.mousePosition;
            if (m.x < 0 || m.y < 0 || m.x > Screen.width || m.y > Screen.height) return false;
            // a window, a button, an icon of the map (it has words of its own)
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return false;
            return Answers() && !ManeuverGizmoBase.HasMouseFocus;
        }

        /// <summary>The clicks on the map are locked while its menu is open, while the game is paused and while the mouse is over a window that is not a part of the game's interface
        /// (MechJeb, Kerbalism). They are locked by a text field as well, and the maneuver editor keeps its lock after Enter until a click elsewhere: a field covers no lines, and it is
        /// just then that the player looks where the new path leads.</summary>
        static bool Answers()
        {
            if (InputLockManager.IsUnlocked(ControlTypes.MAP_UI)) return true;
            foreach (KeyValuePair<string, ulong> l in InputLockManager.lockStack)
                if ((l.Value & (ulong)ControlTypes.MAP_UI) != 0 && l.Value != (ulong)ControlTypes.KEYBOARDINPUT && l.Key != "mannodeInputEdit") return false;
            return true;
        }
    }
}
