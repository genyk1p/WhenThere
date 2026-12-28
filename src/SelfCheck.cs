#if SELFCHECK
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

namespace WhenThere
{
    /// <summary>Only in a build for tests (dotnet build -p:DefineConstants=SELFCHECK), called through McpBridge: puts the mouse, in thought, on places whose time the game itself tells.</summary>
    public static class SelfCheck
    {
        static readonly List<Hit> Hits = new List<Hit>();
        /// <summary>The label, and the words of the game it had to pass by, on its canvas.</summary>
        internal static Core.Box Shown;
        internal static List<Core.Box> Busy = new List<Core.Box>();

        static OrbitDriver Of(string name) => Planetarium.Orbits.First(d => d.celestialBody != null && d.celestialBody.bodyName == name || d.vessel != null && d.vessel.vesselName == name);

        /// <summary>The camera at a place of the orbit of a planet or of a ship, as the player left it.</summary>
        public static string StandAt(string name, double angle, float distance, float pitch, float heading)
        {
            Orbit o = Of(name).orbit;
            PointFocus.Stand(new Place(o, angle, o.GetUTforTrueAnomaly(angle, o.period)));
            PlanetariumCamera c = PlanetariumCamera.fetch;
            c.SetDistance(distance);
            c.camPitch = pitch;
            c.camHdg = heading;
            return Focus();
        }

        /// <summary>How far the line passes, as it is drawn, from the orbit it means, at places seen on the screen; and what the label says there.</summary>
        public static string Line(string name, bool off)
        {
            TrueLines.Off = off;
            OrbitDriver d = Of(name);
            Orbit o = d.orbit;
            double worst = 0;
            int places = 0, silent = 0, aside = 0;
            Vector3 eye = PlanetariumCamera.Camera.transform.position;
            List<Vector3> p = d.Renderer.OrbitLine.points3;
            int last = o.eccentricity < 1 ? p.Count - 1 : p.Count - 2;
            for (int i = 0; i < last; i++)
                for (int j = -30; j <= 30; j++)
                {
                    // a place of a straight line of the picture, thicker where the line passes by the camera, and the nearest place of the orbit
                    Vector3 way = p[i + 1] - p[i];
                    float near = Mathf.Clamp01(Vector3.Dot(eye - p[i], way) / way.sqrMagnitude), step = ((p[i] + way * near) - eye).magnitude * 0.05f / way.magnitude;
                    float share = near + Mathf.Sign(j) * step * j * j;
                    if (share < 0 || share > 1) continue;
                    Vector3 w = p[i] + way * share, s = OnScreen(w);
                    if (!Visible(s)) continue;
                    places++;
                    Lines.UnderMouse(s, Hits);
                    Hit h = Hits.FirstOrDefault(x => ReferenceEquals(x.Who, d));
                    if (h == null)
                    {
                        silent++;
                        continue;
                    }
                    // where the ship will really be at the told time
                    double px = ((Vector2)OnScreen(ScaledSpace.LocalToScaledSpace(o.getPositionAtUT(h.UT))) - (Vector2)s).magnitude;
                    worst = Math.Max(worst, px);
                    if (px > 1) aside++;
                }
            return $"{name}: drawn again {TrueLines.Drawn}, places on the picture {places}, no label {silent}, over a pixel from the ship at the told time {aside}, at most {worst:0.00} px; in {(o.eccentricity < 1 ? "an ellipse" : "a hyperbola")} e {o.eccentricity:0.###}";
        }

        /// <summary>What the lines cost, microseconds a frame.</summary>
        public static string LineCost()
        {
            var w = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < 50; i++) TrueLines.Draw();
            return $"{w.Elapsed.TotalMilliseconds / 50 * 1000:0} us a frame, drawn again {TrueLines.Drawn}, orbits {Planetarium.Orbits.Count}";
        }

        /// <summary>The words of an icon pinned as by the right button; the kinds are those of MapObject.ObjectType.</summary>
        public static string Pin(string kind, bool on)
        {
            var say = new StringBuilder();
            foreach (KSP.UI.Screens.Mapview.MapNode n in KSP.UI.Screens.Mapview.MapNode.AllMapNodes.Where(n => n != null && n.isActiveAndEnabled && (n.mapObject != null ? n.mapObject.type.ToString() : n.name).Contains(kind)))
            {
                var f = typeof(KSP.UI.Screens.Mapview.MapNode).GetField("pinned", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                f.SetValue(n, on);
                typeof(KSP.UI.Screens.Mapview.MapNode).GetMethod("UpdateHoverCaption", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(n, new object[] { on });
                Vector3 s = RectTransformUtility.WorldToScreenPoint(KSP.UI.UIMasterController.Instance.uiCamera, n.transform.position);
                say.Append(FormattableString.Invariant($"{n.name} at {s.x:0},{s.y:0}; "));
            }
            return say.Length == 0 ? "none" : say.ToString();
        }

        /// <summary>Does the label lie on the words of the game, now.</summary>
        public static string Spots()
        {
            Core.Box s = Shown;
            return FormattableString.Invariant($"label {s.Left:0},{s.Bottom:0}..{s.Right:0},{s.Top:0}; captions {Busy.Count}, covered {Busy.Sum(b => s.Common(b, 0)):0}") + " | " + string.Join("; ", Busy.Select(b => FormattableString.Invariant($"{b.Left:0},{b.Bottom:0}..{b.Right:0},{b.Top:0}")));
        }

        /// <summary>The third line at the moment, for every piece of the own path: by hand from the game's positions.</summary>
        public static string Aims(double ut)
        {
            PatchedConicRenderer r = FlightGlobals.ActiveVessel.patchedConicRenderer;
            var say = new StringBuilder();
            foreach (var set in new[] { r.patchRenders, r.flightPlanRenders })
                foreach (PatchRendering p in set.Where(p => p.patch.activePatch && p.patch.StartUT <= ut && (ut <= p.patch.EndUT || p.patch.patchEndTransition == Orbit.PatchTransitionType.FINAL)))
                    say.AppendLine($"{(set == r.patchRenders ? "now" : "plan")} round {p.patch.referenceBody.name}: " + Aim.Line(new Hit { Who = FlightGlobals.ActiveVessel, Part = p, Orbit = p.patch, Angle = p.patch.TrueAnomalyAtUT(ut), UT = ut }));
            return say + "game: " + string.Join("; ", set_(r).Select(o => $"{o.referenceBody.name} ClAppr {o.ClAppr:0} at {o.UTappr:0} (closest {o.closestTgtApprUT:0}, {o.ClEctr1:0})"));
        }

        static IEnumerable<Orbit> set_(PatchedConicRenderer r) => r.patchRenders.Concat(r.flightPlanRenders).Where(p => p.patch.activePatch).Select(p => p.patch);

        /// <summary>The mouse of the tests: the label is shown as if it were there, the player keeps the real one.</summary>
        public static Vector3? Pretended;

        public static void Pretend(float x, float y) => Pretended = x < 0 ? (Vector3?)null : new Vector3(x, y, 0);

        /// <summary>Where on the screen a body or a ship will be after so many days, by the game's own reckoning.</summary>
        public static string Where(string name, float days)
        {
            double ut = Planetarium.GetUniversalTime() + days * 21600.0;
            foreach (OrbitDriver d in Planetarium.Orbits)
                if (d.Renderer != null && (d.celestialBody != null && d.celestialBody.bodyName == name || d.vessel != null && d.vessel.vesselName == name))
                {
                    Vector3 s = OnScreen(ScaledSpace.LocalToScaledSpace(d.orbit.getPositionAtUT(ut)));
                    return s.z > 0 ? FormattableString.Invariant($"{s.x:0.0},{s.y:0.0}") : "behind";
                }
            return "none";
        }

        static Vector3 OnScreen(Vector3d scaled) => PlanetariumCamera.Camera.WorldToScreenPoint(scaled);
        static bool Visible(Vector3 s) => s.z > 0 && s.x > 0 && s.y > 0 && s.x < Screen.width && s.y < Screen.height;

        public static string At(float x, float y)
        {
            Lines.UnderMouse(new Vector2(x, y), Hits);
            return Tell();
        }

        /// <summary>The first place on the way where a line answers.</summary>
        public static string Along(float x, float y, float dx, float dy)
        {
            for (int i = 0; i < 2000; i++, x += dx, y += dy)
            {
                if (x < 0 || y < 0 || x > Screen.width || y > Screen.height) break;
                Lines.UnderMouse(new Vector2(x, y), Hits);
                if (Hits.Count > 0) return FormattableString.Invariant($"{x:0},{y:0}");
            }
            return "none";
        }

        /// <summary>What is not discovered must not answer anywhere on its orbit.</summary>
        public static string Secrets()
        {
            double now = Planetarium.GetUniversalTime();
            int secret = 0, places = 0, told = 0;
            foreach (OrbitDriver d in Planetarium.Orbits)
            {
                DiscoveryInfo known = d.celestialBody != null ? d.celestialBody.DiscoveryInfo : d.vessel != null ? d.vessel.DiscoveryInfo : null;
                if (known == null || known.HaveKnowledgeAbout(DiscoveryLevels.StateVectors)) continue;
                secret++;
                for (int i = 0; i < 40; i++)
                {
                    double span = d.orbit.eccentricity < 1 ? d.orbit.period : 1e7;
                    Vector3 s = OnScreen(ScaledSpace.LocalToScaledSpace(d.orbit.getPositionAtUT(now + i * span / 40)));
                    if (!Visible(s)) continue;
                    places++;
                    Lines.UnderMouse(s, Hits);
                    if (Hits.Any(h => ReferenceEquals(h.Who, d) || ReferenceEquals(h.Who, d.vessel) && d.vessel != null)) told++;
                }
            }
            return $"not discovered {secret}, places on the screen {places}, told {told}";
        }

        /// <summary>The present path while a maneuver is planned and the camera stands at a point: the time and the words of the label against the game's own reckoning.</summary>
        public static string Present()
        {
            PatchedConicRenderer r = FlightGlobals.ActiveVessel.patchedConicRenderer;
            double now = Planetarium.GetUniversalTime(), maneuver = r.solver.maneuverNodes.Count > 0 ? r.solver.maneuverNodes[0].UT : double.PositiveInfinity, worst = 0;
            int places = 0, wrongWay = 0, none = 0;
            foreach (PatchRendering p in r.patchRenders.Where(p => p.patch.activePatch))
            {
                Orbit o = p.patch;
                double end = double.IsInfinity(o.EndUT) || o.EndUT <= o.StartUT ? o.StartUT + (o.eccentricity < 1 ? o.period : 100 * 21600) : o.EndUT;
                for (double k = 0.03; k < 1; k += 0.05)
                {
                    double ut = o.StartUT + k * (end - o.StartUT);
                    Vector3 s = OnScreen(p.GetScaledSpacePointFromTA(o.TrueAnomalyAtUT(ut), ut));
                    if (!Visible(s)) continue;
                    places++;
                    Lines.UnderMouse(s, Hits);
                    Hit h = Hits.Where(x => x.Part != null && x.Orbit == o).OrderBy(x => x.Pixels).FirstOrDefault();
                    if (h == null)
                    {
                        none++;
                        continue;
                    }
                    worst = Math.Max(worst, Math.Abs(h.UT - ut) / (end - o.StartUT));
                    if (h.Way != (ut >= maneuver ? Core.Way.WithoutManeuver : Core.Way.Both)) wrongWay++;
                }
            }
            return $"places {places}, no answer {none}, wrong words {wrongWay}, the worst time {worst:0.#####} of the piece; maneuver in {(maneuver - now) / 21600:0.###}d";
        }

        static string Tell()
        {
            double now = Planetarium.GetUniversalTime();
            return string.Join("\n", Hits.Select(h => $"{h.Name} {h.Way} {(h.UT - now) / 21600:0.####}d px {h.Pixels:0.0} game {h.PointDrawn}").DefaultIfEmpty("nothing"));
        }

        /// <summary>Under the real mouse.</summary>
        public static string Mouse() => $"{Input.mousePosition}\n" + At(Input.mousePosition.x, Input.mousePosition.y);

        public static string Orbits()
        {
            double now = Planetarium.GetUniversalTime();
            int lines = 0, places = 0, missed = 0, wrong = 0;
            double worst = 0;
            var say = new StringBuilder();
            foreach (OrbitDriver d in Planetarium.Orbits)
            {
                if (d.Renderer == null || !d.Renderer.isActive || d.Renderer.OrbitLine.GetColor(0).a < 26) continue;
                lines++;
                Orbit o = d.orbit;
                double span = o.eccentricity < 1 ? o.period : 100 * 21600;
                foreach (double k in new[] { 0.01, 0.13, 0.31, 0.5, 0.67, 0.83, 0.985 })
                {
                    double ut = now + k * span;
                    Vector3 s = OnScreen(ScaledSpace.LocalToScaledSpace(o.getPositionAtUT(ut)));
                    if (!Visible(s)) continue;
                    places++;
                    Lines.UnderMouse(s, Hits);
                    Hit h = Hits.FirstOrDefault(x => ReferenceEquals(x.Who, d));
                    if (h == null)
                    {
                        missed++;
                        if (missed < 8) say.AppendLine($"missed: {d.Renderer.discoveryInfo.displayName.Value} at {k}, e {o.eccentricity:0.###}");
                        continue;
                    }
                    double off = Math.Abs(h.UT - ut) / span;
                    // the other half of an orbit seen from its edge is an answer too
                    double px = ((Vector2)OnScreen(ScaledSpace.LocalToScaledSpace(o.getPositionAtUT(h.UT))) - (Vector2)s).magnitude;
                    if (px > 2.5)
                    {
                        wrong++;
                        if (wrong < 8) say.AppendLine($"wrong: {d.Renderer.discoveryInfo.displayName.Value} at {k}: {px:0.0} px, off {off:0.#####} of the period");
                    }
                    else if (off < 0.05) worst = Math.Max(worst, off);
                }
            }
            return $"lines {lines}, places {places}, missed {missed}, wrong {wrong}, the worst time {worst:0.#######} of the period\n" + say;
        }

        public static string Paths()
        {
            Vessel v = FlightGlobals.ActiveVessel ?? KSP.UI.Screens.SpaceTracking.Instance?.SelectedVessel;
            PatchedConicRenderer r = v.patchedConicRenderer;
            var say = new StringBuilder();
            double now = Planetarium.GetUniversalTime();
            foreach (var set in new[] { r.patchRenders, r.flightPlanRenders })
                for (int i = 0; i < set.Count; i++)
                {
                    PatchRendering p = set[i];
                    if (!p.patch.activePatch) break;
                    Orbit o = p.patch;
                    int places = 0, missed = 0;
                    double worst = 0, span = double.IsInfinity(o.EndUT) || o.EndUT < o.StartUT ? 100 * 21600 : o.EndUT - o.StartUT;
                    var where = new StringBuilder();
                    string at = "";
                    for (double k = 0.02; k < 1; k += 0.04)
                    {
                        double ut = o.StartUT + k * span;
                        Vector3 s = OnScreen(p.GetScaledSpacePointFromTA(o.TrueAnomalyAtUT(ut), ut));
                        if (!Visible(s)) continue;
                        places++;
                        Lines.UnderMouse(s, Hits);
                        Hit h = Hits.Where(x => x.Part == p).OrderBy(x => x.Pixels).FirstOrDefault();
                        if (h == null)
                        {
                            missed++;
                            where.Append($" {k:0.00}");
                        }
                        else if (Math.Abs(h.UT - ut) / span is double off && off > worst)
                        {
                            worst = off;
                            at = $" at {k:0.00}, {((Vector2)OnScreen(p.GetScaledSpacePointFromTA(o.TrueAnomalyAtUT(h.UT), h.UT)) - (Vector2)s).magnitude:0.00} px aside";
                        }
                    }
                    // the points the game has drawn; in the mode DYNAMIC they are not where GetScaledSpacePointFromTA puts them
                    int points = 0, lost = 0;
                    for (int j = 2; j < p.scaledTPoints.Length - 2 && p.visible; j++)
                    {
                        Vector3 s = OnScreen(p.scaledTPoints[j]);
                        if (!Visible(s)) continue;
                        points++;
                        Lines.UnderMouse(s, Hits);
                        if (!Hits.Any(x => x.Part == p && x.Pixels < 1.1)) lost++;
                    }
                    say.AppendLine($"points {points} lost {lost}; {(set == r.patchRenders ? "now" : "plan")} {i} {o.referenceBody.name} e {o.eccentricity:0.###} {o.patchStartTransition}->{o.patchEndTransition} {p.relativityMode} seen {p.visible}/{p.enabled}"
                                   + $" {(o.StartUT - now) / 21600:0.##}d +{span / 21600:0.##}d: places {places}, missed {missed}{where}, the worst time {worst:0.######} of the piece{at}");
                }
            return say.ToString();
        }

        // ---- the focus on a point

        /// <summary>As if the player had clicked there and chosen the line of the menu.</summary>
        public static string Stand(float x, float y)
        {
            Lines.UnderMouse(new Vector2(x, y), Hits);
            if (Hits.Count == 0) return "no line";
            Hit h = Hits[0];
            PointFocus.Stand(new Place(h.Orbit, h.Angle, h.UT));
            return $"{h.Name} {h.Way} around {h.Orbit.referenceBody.name}, in {(h.UT - Planetarium.GetUniversalTime()) / 21600:0.####}d; " + Focus();
        }

        /// <summary>The focus on a piece of the own path, without the mouse: the share of its time, 0…1.</summary>
        public static string StandOn(bool planned, int piece, float share)
        {
            PatchedConicRenderer r = FlightGlobals.ActiveVessel.patchedConicRenderer;
            Orbit o = (planned ? r.flightPlanRenders : r.patchRenders)[piece].patch;
            double end = double.IsInfinity(o.EndUT) || o.EndUT <= o.StartUT ? o.StartUT + (o.eccentricity < 1 ? o.period : 100 * 21600) : o.EndUT, ut = o.StartUT + share * (end - o.StartUT);
            PointFocus.Stand(new Place(o, o.TrueAnomalyAtUT(ut), ut));
            return $"around {o.referenceBody.name}, in {(ut - Planetarium.GetUniversalTime()) / 21600:0.####}d";
        }

        /// <summary>The maneuver is pulled by its handles: later by so many seconds, faster by so many m/s.</summary>
        public static string Pull(float later, float faster)
        {
            Vessel v = FlightGlobals.ActiveVessel;
            ManeuverNode n = v.patchedConicSolver.maneuverNodes[0];
            if (n.attachedGizmo == null) n.AttachGizmo(MapView.ManeuverNodePrefab, v.patchedConicRenderer);
            string before = $"{n.patch.referenceBody.name} from {n.patch.StartUT:0}";
            n.OnGizmoUpdated(n.DeltaV + new Vector3d(0, 0, faster), n.UT + later);
            return $"was on the piece round {before}, now {n.patch.referenceBody.name} from {n.patch.StartUT:0}, dv {n.DeltaV.magnitude:0.#}, in {(n.UT - Planetarium.GetUniversalTime()) / 21600:0.###}d; camera at {PlanetariumCamera.fetch.target.name}";
        }

        /// <summary>Presses every button of the game's toolbar: do the windows of the other mods bear a target of the camera that is neither a planet nor a ship.</summary>
        public static string Windows(bool open)
        {
            KSP.UI.Screens.ApplicationLauncherButton[] all = UnityEngine.Object.FindObjectsOfType<KSP.UI.Screens.ApplicationLauncherButton>().Where(b => b.enabled && b.gameObject.activeInHierarchy).ToArray();
            int failed = 0;
            foreach (KSP.UI.Screens.ApplicationLauncherButton b in all)
                try
                {
                    if (open) b.SetTrue(true);
                    else b.SetFalse(true);
                }
                catch (Exception e)
                {
                    failed++;
                    Log.Warning("a button of the toolbar: " + e);
                }
            return $"buttons {all.Length}, failed {failed}";
        }

        /// <summary>What the finer path costs, microseconds a frame, all pieces together.</summary>
        public static string DrawCost()
        {
            PatchedConicRenderer r = FlightGlobals.ActiveVessel.patchedConicRenderer;
            var say = new StringBuilder();
            foreach (bool fine in new[] { true, false, true })
            {
                if (fine) FinePath.Hold(r, PlanetariumCamera.fetch.target.GetReferenceBody());
                else FinePath.Release();
                PatchRendering[] all = r.patchRenders.Concat(r.flightPlanRenders).Where(p => p.enabled && p.patch.activePatch).ToArray();
                foreach (PatchRendering p in all) p.UpdatePR();
                var w = System.Diagnostics.Stopwatch.StartNew();
                for (int i = 0; i < 40; i++)
                    foreach (PatchRendering p in all) p.UpdatePR();
                say.Append($"{(fine ? "finer" : "usual")} {all.Length} pieces {w.Elapsed.TotalMilliseconds / 40 * 1000:0} us; ");
            }
            return say.ToString();
        }

        /// <summary>Where the camera stands and how far the drawn lines pass from that place.</summary>
        public static string Focus()
        {
            PlanetariumCamera c = PlanetariumCamera.fetch;
            int dead = c.targets.Count(x => x == null), mine = c.targets.Count(x => x is FocusPoint), marks = Resources.FindObjectsOfTypeAll<RectTransform>().Count(x => x.name == "WhenThereFocus" && x.gameObject.activeInHierarchy);
            Vessel v = FlightGlobals.ActiveVessel;
            string held = v != null && v.patchedConicSolver != null ? string.Join(",", v.patchedConicSolver.maneuverNodes.Select(n => n.refocusCamera ? "jumps" : "held")) : "";
            string at = "";
            if (PointFocus.On)
            {
                Vector3 s = OnScreen(PointFocus.Position);
                Lines.UnderMouse(s, Hits);
                at = $"; on the screen {s.x:0.0},{s.y:0.0} of {Screen.width}x{Screen.height}, aside from the camera's axis {c.GetPivot().localPosition.magnitude:0.###}, lines there: "
                     + string.Join(", ", Hits.Select(h => $"{h.Name} {h.Way} {h.Pixels:0.0} px"));
            }
            if (PointFocus.On && v != null && v.patchedConicRenderer != null)
                foreach (PatchRendering p in v.patchedConicRenderer.patchRenders.Concat(v.patchedConicRenderer.flightPlanRenders).Where(p => p.visible && p.enabled && p.patch.activePatch))
                {
                    // the straight lines themselves, as they are drawn
                    double best = double.PositiveInfinity;
                    for (int i = 0; i + 1 < p.vectorPoints.Count; i += 2)
                    {
                        Vector3 a = p.vectorPoints[i], ab = p.vectorPoints[i + 1] - a;
                        float t = Mathf.Clamp01(Vector3.Dot(PointFocus.Position - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-12f));
                        best = Math.Min(best, (a + ab * t - PointFocus.Position).magnitude);
                    }
                    at += $"; {p.patch.referenceBody.name}: drawn {p.vectorPoints.Count / 2} lines, {best:0.##} units aside = {best / c.Distance * Screen.height / 2 / Math.Tan(PlanetariumCamera.Camera.fieldOfView * Math.PI / 360):0.0} px";
                }
            return $"target {(c.target == null ? "none" : c.target.name)} [{c.targets.IndexOf(c.target)} of {c.targets.Count}], dead {dead}, points {mine}, marks {marks}, distance {c.Distance:0.#}, nearest {c.minDistance:0.##}, nodes {held}{at}";
        }

        /// <summary>What a look costs, over a net of places of the mouse, microseconds.</summary>
        public static string Cost()
        {
            var w = new System.Diagnostics.Stopwatch();
            int n = 0, most = 0;
            double worst = 0;
            for (int x = 20; x < Screen.width; x += 60)
                for (int y = 20; y < Screen.height; y += 60, n++)
                {
                    double before = w.Elapsed.TotalMilliseconds;
                    w.Start();
                    Lines.UnderMouse(new Vector2(x, y), Hits);
                    w.Stop();
                    worst = Math.Max(worst, w.Elapsed.TotalMilliseconds - before);
                    most = Math.Max(most, Hits.Count);
                }
            int active = Planetarium.Orbits.Count(d => d.Renderer != null && d.Renderer.isActive);
            return $"{w.Elapsed.TotalMilliseconds / n * 1000:0} us a look, the worst {worst * 1000:0} us; orbits {Planetarium.Orbits.Count}, lines {active}, most under the mouse {most}";
        }
    }
}
#endif
