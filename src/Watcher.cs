using System;
using System.Collections.Generic;
using System.Text;
using KSP.Localization;
using KSP.UI;
using UnityEngine;
using WhenThere.Core;

namespace WhenThere
{
    [KSPAddon(KSPAddon.Startup.Flight, false)]
    public sealed class InFlight : Watcher { }

    [KSPAddon(KSPAddon.Startup.TrackingStation, false)]
    public sealed class InTrackingStation : Watcher { }

    /// <summary>Looks each frame of the map whether the mouse is on a line, and shows the label.</summary>
    public abstract class Watcher : MonoBehaviour
    {
        /// <summary>With the mouse and the camera still, the lines are looked over this often, seconds.</summary>
        const float Rest = 0.1f;

        readonly List<Hit> hits = new List<Hit>();
        readonly StringBuilder words = new StringBuilder();
        Label label;
        bool broken, shown, told, linesBroken;
        ITargetable aim;
        Vector3 mouse, eye;
        Quaternion turn;
        float next;

        void Start()
        {
            // after the game has moved its camera, its lines and the whole scaled space
            TimingManager.LateUpdateAdd(TimingManager.TimingStage.BetterLateThanNever, Look);
        }

        void OnDestroy()
        {
            TimingManager.LateUpdateRemove(TimingManager.TimingStage.BetterLateThanNever, Look);
            label?.Destroy();
        }

        /// <summary>Apart from the label: the lines are drawn right whether it is wanted or not.</summary>
        void DrawLines()
        {
            if (linesBroken || !MapView.MapIsEnabled || PlanetariumCamera.fetch == null) return;
            try
            {
                TrueLines.Draw();
            }
            catch (Exception e)
            {
                linesBroken = true;
                Log.Error($"the orbits are drawn as the game draws them until the next scene: {e}");
            }
        }

        void Look()
        {
            DrawLines();
            if (broken) return;
            try
            {
                if (!MayShow())
                {
                    Hide();
                    return;
                }
                Transform c = PlanetariumCamera.Camera.transform;
                bool moved = Pointer != mouse || c.position != eye || c.rotation != turn || !ReferenceEquals(aim, Aim.Now);
                if (!moved && Time.unscaledTime < next) return;
                mouse = Pointer;
                eye = c.position;
                turn = c.rotation;
                aim = Aim.Now;
                next = Time.unscaledTime + Rest;

                Lines.UnderMouse(mouse, hits);
                if (hits.Count == 0) Hide();
                else Show();
            }
            catch (Exception e)
            {
                broken = true;
                Log.Error($"no label until the next scene: {e}");
                Hide();
            }
        }

#if SELFCHECK
        static Vector3 Pointer => SelfCheck.Pretended ?? Input.mousePosition;
#else
        static Vector3 Pointer => Input.mousePosition;
#endif

        static bool MayShow()
        {
#if SELFCHECK
            if (SelfCheck.Pretended != null) return MapView.MapIsEnabled && UIMasterController.Instance.IsUIShowing && WhenThereOptions.Wanted;
#endif
            if (Input.GetMouseButton(0) || Input.GetMouseButton(1) || Input.GetMouseButton(2)) return false; // the camera is turned, a handle is pulled
            return OnMap.Free() && WhenThereOptions.Wanted;
        }

        void Hide()
        {
            if (!shown) return;
            shown = false;
            label?.Hide();
        }

        void Show()
        {
            if (label == null) label = Label.Create();
            if (label == null)
            {
                if (!told) Log.Warning("no canvas or no font of the game's interface yet: the label is not shown");
                told = true;
                return;
            }
            int count = Math.Min(hits.Count, Rows.Most);
            words.Length = 0;
            for (int i = 0; i < count; i++)
            {
                if (i > 0) words.Append("\n<size=50%> </size>\n");
                Write(hits[i]);
            }
            if (hits.Count > count) words.Append("\n<size=50%> </size>\n").Append(Localizer.Format("#WhenThere_More", hits.Count - count));
            shown = true;
            label.Show(mouse, words.ToString(), hits, count);
        }

        void Write(Hit h)
        {
            string key = h.Way == Way.WithManeuver ? "#WhenThere_WithManeuver" : h.Way == Way.WithoutManeuver ? "#WhenThere_WithoutManeuver" : "#WhenThere_Name";
            words.Append("<b><color=#").Append(ColorUtility.ToHtmlStringRGB(Label.Bright(h.Color))).Append('>').Append(Localizer.Format(key, h.Name)).Append("</color></b>\n");
            words.Append(Localizer.Format("#WhenThere_In", KSPUtil.PrintTime(Math.Max(0, h.UT - Planetarium.GetUniversalTime()), 3, false))).Append('\n');
            words.Append("<color=#9FB0A6>").Append(KSPUtil.PrintDateCompact(h.UT, true)).Append("</color>");
            string far = Aim.Line(h);
            if (far != null) words.Append('\n').Append(far);
        }
    }
}
