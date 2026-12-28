using System;
using System.Collections.Generic;
using UnityEngine;

namespace WhenThere
{
    /// <summary>The focus on a point: only in flight, where the maneuvers are planned; whether the label of time is shown does not matter.</summary>
    [KSPAddon(KSPAddon.Startup.Flight, false)]
    public sealed class FocusInFlight : MonoBehaviour
    {
        /// <summary>A mouse that has moved more than this between press and release was not clicking, pixels.</summary>
        const float Still = 8;

        readonly List<Hit> hits = new List<Hit>();
        readonly FocusMenu menu = new FocusMenu();
        readonly FocusMark mark = new FocusMark();
        bool broken, pressed;
        Vector2 pressedAt;

        void Start()
        {
            if (!FocusMenu.Possible)
            {
                Log.Warning("the game's menu of the map is not read (another version of the game?): no line «Focus on this point»");
                return;
            }
            // after the game has answered the click and has moved its camera, its lines and the whole scaled space
            TimingManager.LateUpdateAdd(TimingManager.TimingStage.BetterLateThanNever, Look);
            GameEvents.onPlanetariumTargetChanged.Add(OnTarget);
            GameEvents.OnMapEntered.Add(OnMapOpened);
            GameEvents.onVesselChange.Add(OnShip);
            GameEvents.onGameSceneLoadRequested.Add(OnScene);
        }

        void OnDestroy()
        {
            TimingManager.LateUpdateRemove(TimingManager.TimingStage.BetterLateThanNever, Look);
            GameEvents.onPlanetariumTargetChanged.Remove(OnTarget);
            GameEvents.OnMapEntered.Remove(OnMapOpened);
            GameEvents.onVesselChange.Remove(OnShip);
            GameEvents.onGameSceneLoadRequested.Remove(OnScene);
            mark.Destroy();
            // the scaled space lives through the scenes, and a destroyed object in the list of targets breaks every double click on the map
            PointFocus.Leave();
        }

        void OnTarget(MapObject target) => PointFocus.OnTarget(target);
        void OnMapOpened() => PointFocus.OnMapOpened();
        void OnShip(Vessel ship) => PointFocus.Leave(ship != null ? ship.mapObject : null);
        void OnScene(GameScenes scene) => PointFocus.Leave();

        void Look()
        {
            if (broken) return;
            try
            {
                if (!MapView.MapIsEnabled || PlanetariumCamera.fetch == null || PlanetariumCamera.fetch.target == null)
                {
                    pressed = false;
                    menu.Close();
                    mark.Hide();
                    return;
                }
                Vessel ship = FlightGlobals.ActiveVessel;
                menu.Look(ship != null ? ship.orbitTargeter : null, Clicked(), Input.mousePosition, hits);
                PointFocus.Hold(ship);
                if (PointFocus.On) mark.Show(PointFocus.Position);
                else mark.Hide();
            }
            catch (Exception e)
            {
                broken = true;
                Log.Error($"no focus on a point until the next scene: {e}");
                menu.Close();
                mark.Hide();
                PointFocus.Leave(FlightGlobals.ActiveVessel != null ? FlightGlobals.ActiveVessel.mapObject : null);
            }
        }

        /// <summary>A click on the free map: pressed and released there. The game asks less before it opens its menu: not where the button was pressed, nor what is under the mouse.</summary>
        bool Clicked()
        {
            if (Input.GetMouseButtonDown(0))
            {
                // the second press of a double click is not a click: it has just taken the camera to a planet
                pressed = OnMap.Free() && !Mouse.Left.GetDoubleClick();
                pressedAt = Input.mousePosition;
            }
            if (!Mouse.Left.GetButtonUp()) return false;
            bool click = pressed && ((Vector2)Input.mousePosition - pressedAt).sqrMagnitude < Still * Still && OnMap.Free() && InputLockManager.IsUnlocked(ControlTypes.MAP_UI)
                         && !FlightDriver.Pause;
            pressed = false;
            return click;
        }
    }
}
