using System;
using System.Collections.Generic;
using KSP.UI;
using KSP.UI.Screens.Mapview;
using TMPro;
using UnityEngine;
using WhenThere.Core;

namespace WhenThere
{
    /// <summary>The words the game itself shows now at the icons of the map, of the icon under the mouse and of those the player has pinned with the right button. The icons of an approach, of the
    /// nodes and of the crossings let the mouse through, so the label of a line is there at the same time and must stand beside them.</summary>
    internal static class Captions
    {
        static readonly Vector3[] corners = new Vector3[4];

        /// <param name="onCanvas">From pixels of the screen to the canvas of the label.</param>
        public static void Read(List<Box> busy, Func<Vector2, Vector2> onCanvas)
        {
            busy.Clear();
            List<MapNode> all = MapNode.AllMapNodes;
            for (int i = 0; i < all.Count; i++)
            {
                MapNode n = all[i];
                if (n == null || !n.HoverOrPinned || !n.isActiveAndEnabled) continue;
                TextMeshProUGUI words = n.GetComponentInChildren<TextMeshProUGUI>();
                if (words != null && !string.IsNullOrEmpty(words.text))
                {
                    // written in this very frame: the text is not laid out yet
                    words.ForceMeshUpdate();
                    Bounds b = words.textBounds;
                    corners[0] = words.transform.TransformPoint(new Vector3(b.min.x, b.min.y));
                    corners[1] = words.transform.TransformPoint(new Vector3(b.min.x, b.max.y));
                    corners[2] = words.transform.TransformPoint(new Vector3(b.max.x, b.max.y));
                    corners[3] = words.transform.TransformPoint(new Vector3(b.max.x, b.min.y));
                    Add(busy, onCanvas);
                }
                AlarmMapNodeButton alarm = n.GetComponentInChildren<AlarmMapNodeButton>();
                if (alarm == null || !(alarm.transform is RectTransform r)) continue;
                r.GetWorldCorners(corners);
                Add(busy, onCanvas);
            }
        }

        static void Add(List<Box> busy, Func<Vector2, Vector2> onCanvas)
        {
            Vector2 low = new Vector2(float.PositiveInfinity, float.PositiveInfinity), high = -low;
            foreach (Vector3 c in corners)
            {
                Vector2 p = onCanvas(RectTransformUtility.WorldToScreenPoint(UIMasterController.Instance.uiCamera, c));
                low = Vector2.Min(low, p);
                high = Vector2.Max(high, p);
            }
            if (high.x > low.x && high.y > low.y) busy.Add(new Box(low.x, low.y, high.x, high.y));
        }
    }
}
