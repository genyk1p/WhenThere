using System;
using System.Collections.Generic;
using System.Reflection;
using KSP.Localization;
using KSP.UI.Screens.Mapview;
using KSP.UI.Screens.Mapview.MapContextMenuOptions;
using UnityEngine;
using UnityEngine.UI;

namespace WhenThere
{
    /// <summary>The line of the menu.</summary>
    internal sealed class FocusHere : MapContextMenuOption
    {
        readonly Place place;

        public FocusHere(Place place) : base(Localizer.Format("#WhenThere_Focus")) => this.place = place;

        protected override void OnSelect()
        {
            try
            {
                PointFocus.Stand(place);
            }
            catch (Exception e)
            {
                Log.Error($"the camera is not moved to the point: {e}");
                PointFocus.Leave(FlightGlobals.ActiveVessel != null ? FlightGlobals.ActiveVessel.mapObject : null);
            }
        }
    }

    /// <summary>
    /// The line «Focus on this point» in the menu a click on an orbit opens. The game has just built that menu with its own lines (OrbitTargeter.SetMenuMode), and this one is added
    /// under them before the picture is drawn. Where the game opens no menu, although there is a line under the mouse, the mod opens the same menu with this line alone.
    /// </summary>
    internal sealed class FocusMenu
    {
        const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        static readonly FieldInfo Opened = typeof(OrbitTargeter).GetField("ContextMenu", Hidden), Window = typeof(MapContextMenu).GetField("dialog", Hidden),
            Caster = typeof(MapContextMenu).GetField("sc", Hidden);

        /// <summary>The menu of the game that has been looked at already.</summary>
        MapContextMenu seen;
        /// <summary>The menu of the mod.</summary>
        MapContextMenu mine;
        /// <summary>A click the game has not answered: the menu of the mod opens a moment later. It locks the clicks on the map, and a double click on a planet behind the line would
        /// not reach the camera.</summary>
        Hit asked;
        Place askedPlace;
        float askedAt;

        /// <summary>False — in this version of the game the menu is not reached, there will be no such line.</summary>
        public static bool Possible => Opened != null && Window != null && Caster != null;

        /// <summary>After the game has answered the click.</summary>
        /// <param name="clicked">The mouse button has just gone up over the free map.</param>
        public void Look(OrbitTargeter game, bool clicked, Vector2 mouse, List<Hit> hits)
        {
            MapContextMenu open = game != null ? (MapContextMenu)Opened.GetValue(game) : null;
            if (open != null && open != seen) Add(open);
            seen = open;
            if (open != null || mine != null || Input.GetMouseButtonDown(0)) asked = null;
            else if (clicked)
            {
                Lines.UnderMouse(mouse, hits);
                asked = hits.Count > 0 ? hits[0] : null;
                if (asked != null) askedPlace = new Place(asked.Orbit, asked.Angle, asked.UT);
                askedAt = Time.realtimeSinceStartup;
            }
            else if (asked != null && Time.realtimeSinceStartup > askedAt + GameSettings.DOUBLECLICK_MOUSESPEED)
            {
                OpenMine(asked, askedPlace);
                asked = null;
            }
        }

        public void Close()
        {
            asked = null;
            mine?.Dismiss();
        }

        static void Add(MapContextMenu menu)
        {
            var window = (PopupDialog)Window.GetValue(menu);
            Place place = Place.Of((IScreenCaster)Caster.GetValue(menu));
            if (window == null || place == null || !place.Real) return;
            MultiOptionDialog lines = window.dialogToDisplay;
            var line = new FocusHere(place);
            // as in PopupDialog.SetPopupData and SpawnPopupDialog
            var parents = new Stack<Transform>();
            parents.Push(window.popupWindow.transform);
            line.Create(ref parents, MapView.OrbitIconsTextSkinDef);
            Array.Resize(ref lines.Options, lines.Options.Length + 1);
            lines.Options[lines.Options.Length - 1] = line;
            lines.Update();
            lines.Resize();
            // the menu hangs under the place, so its height matters (MapContextMenu.SetupTransform)
            var frame = (RectTransform)window.transform;
            float before = frame.rect.height;
            LayoutRebuilder.ForceRebuildLayoutImmediate(frame);
            frame.localPosition += Vector3.down * (frame.rect.height - before);
        }

        void OpenMine(Hit h, Place place)
        {
            if (!place.Real) return;
            string title = h.Own ? "T " + KSPUtil.PrintTime(Planetarium.GetUniversalTime() - h.UT, 3, true) : Localizer.Format("#autoLOC_7001301", h.Name);
            // the usual width; the usual height is that of two lines
            mine = MapContextMenu.Create(title, new Rect(0.5f, 0.5f, 300, 50), new OnLine(h, place), () => mine = null, new FocusHere(place));
        }

        /// <summary>Keeps the menu beside its place while the camera moves.</summary>
        sealed class OnLine : IScreenCaster
        {
            readonly PatchRendering part;
            readonly double angle, ut;
            readonly Place place;

            public OnLine(Hit h, Place place)
            {
                part = h.Part;
                angle = h.Angle;
                ut = h.UT;
                this.place = place;
            }

            // a path past another planet is drawn, by a setting of the game, where the planet will be then
            public Vector3 GetScreenSpacePoint() => PlanetariumCamera.Camera.WorldToScreenPoint(part != null ? part.GetScaledSpacePointFromTA(angle, ut) : (Vector3)place.Now);
        }
    }
}
