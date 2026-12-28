using System.Collections.Generic;
using KSP.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WhenThere.Core;

namespace WhenThere
{
    /// <summary>The text beside the mouse and the points on the lines. It lives on the game's canvas of tooltips: over the map and its icons, hidden with the interface by
    /// F2, of the size the player has set. It takes no clicks.</summary>
    internal sealed class Label
    {
        // the colours and the sizes of the author's other windows (Homestead)
        static readonly Color Pine = new Color32(0x22, 0x30, 0x2A, 0xE0), Birch = new Color32(0xEA, 0xE5, 0xD6, 0xFF);
        const float FontSize = 13, Widest = 320, PadX = 8, PadY = 5;
        const float PointSize = 9;

        readonly RectTransform canvas, root, box;
        readonly TextMeshProUGUI text;
        readonly List<Image> points = new List<Image>();
        readonly List<Box> busy = new List<Box>();
        readonly System.Func<Vector2, Vector2> onCanvas;
        int kept = Spot.None;
        static Sprite round;

        public static Label Create()
        {
            Canvas c = UIMasterController.Instance != null ? UIMasterController.Instance.tooltipCanvas : null;
            return c != null && UISkinManager.TMPFont != null ? new Label((RectTransform)c.transform) : null;
        }

        Label(RectTransform canvas)
        {
            this.canvas = canvas;
            onCanvas = OnCanvas;
            root = Rect("WhenThere", canvas);
            root.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
            root.SetAsFirstSibling();

            box = Rect("label", root);
            box.pivot = new Vector2(0, 1);
            var back = box.gameObject.AddComponent<Image>();
            back.color = Pine;
            back.raycastTarget = false;

            RectTransform t = Rect("text", box);
            text = t.gameObject.AddComponent<TextMeshProUGUI>();
            // after the component is added: it sets a size of its own
            t.anchorMin = Vector2.zero;
            t.anchorMax = Vector2.one;
            t.offsetMin = new Vector2(PadX, PadY);
            t.offsetMax = new Vector2(-PadX, -PadY);
            text.font = UISkinManager.TMPFont;
            text.fontSize = FontSize;
            text.color = Birch;
            text.raycastTarget = false;
            text.enableWordWrapping = true;
            text.alignment = TextAlignmentOptions.TopLeft;

            root.gameObject.SetLayerRecursive(5, 0);
            root.gameObject.SetActive(false);
        }

        static RectTransform Rect(string name, Transform parent)
        {
            var r = new GameObject(name).AddComponent<RectTransform>();
            r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
            r.sizeDelta = Vector2.zero;
            return r;
        }

        public void Destroy()
        {
            if (root != null) Object.Destroy(root.gameObject);
        }

        public void Hide()
        {
            kept = Spot.None;
            if (root != null && root.gameObject.activeSelf) root.gameObject.SetActive(false);
        }

        public void Show(Vector2 mouse, string words, List<Hit> hits, int count)
        {
            if (!root.gameObject.activeSelf) root.gameObject.SetActive(true);
            if (text.text != words)
            {
                text.text = words;
                Vector2 size = text.GetPreferredValues(words, Widest, 0);
                box.sizeDelta = new Vector2(Mathf.Ceil(Mathf.Min(size.x, Widest)) + 2 * PadX + 1, Mathf.Ceil(size.y) + 2 * PadY);
            }

            Rect screen = canvas.rect;
            Vector2 at = OnCanvas(mouse);
            Captions.Read(busy, onCanvas);
            Box place = Spot.Choose(at.x, at.y, box.sizeDelta.x, box.sizeDelta.y, new Box(screen.xMin, screen.yMin, screen.xMax, screen.yMax), busy, ref kept);
            box.localPosition = new Vector3((float)place.Left, (float)place.Top, 0);
#if SELFCHECK
            SelfCheck.Shown = place;
            SelfCheck.Busy = busy;
#endif

            int n = 0;
            for (int i = 0; i < count; i++)
            {
                if (hits[i].PointDrawn) continue;
                Image p = Point(n++);
                p.color = Bright(hits[i].Color);
                p.rectTransform.localPosition = OnCanvas(hits[i].At);
            }
            for (int i = 0; i < points.Count; i++)
                if (points[i].gameObject.activeSelf != i < n) points[i].gameObject.SetActive(i < n);
        }

        Vector2 OnCanvas(Vector2 pixels)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas, pixels, UIMasterController.Instance.uiCamera, out Vector2 at);
            return at;
        }

        Image Point(int i)
        {
            while (points.Count <= i)
            {
                RectTransform r = Rect("point", root);
                r.sizeDelta = new Vector2(PointSize, PointSize);
                r.SetAsFirstSibling();
                r.gameObject.layer = 5;
                var p = r.gameObject.AddComponent<Image>();
                p.sprite = Round();
                p.raycastTarget = false;
                points.Add(p);
            }
            return points[i];
        }

        /// <summary>A disc with a dark rim: seen on its own line and on the Sun.</summary>
        static Sprite Round()
        {
            if (round != null) return round;
            const int side = 32;
            var t = new Texture2D(side, side, TextureFormat.ARGB32, false) { name = "WhenTherePoint", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < side; y++)
                for (int x = 0; x < side; x++)
                {
                    float r = new Vector2(x - (side - 1) / 2f, y - (side - 1) / 2f).magnitude;
                    float body = Mathf.Clamp01(10.5f - r), rim = Mathf.Clamp01(15.5f - r);
                    t.SetPixel(x, y, new Color(body, body, body, rim * Mathf.Lerp(0.7f, 1, body)));
                }
            t.Apply();
            return round = Sprite.Create(t, new Rect(0, 0, side, side), new Vector2(0.5f, 0.5f));
        }

        /// <summary>The colour of a line made light enough to be read on the dark label; lines of far moons are nearly black.</summary>
        public static Color Bright(Color c)
        {
            c.a = 1;
            float light = 0.3f * c.r + 0.59f * c.g + 0.11f * c.b;
            const float least = 0.6f;
            return light >= least ? c : Color.Lerp(c, Color.white, (least - light) / (1 - light));
        }
    }
}
