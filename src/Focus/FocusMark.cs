using KSP.UI;
using KSP.UI.Screens.Mapview;
using UnityEngine;
using UnityEngine.UI;

namespace WhenThere
{
    /// <summary>A small ring where the camera stands: the line may go aside, the place stays seen. It lives among the icons of the map, under them.</summary>
    internal sealed class FocusMark
    {
        const float Size = 26;
        static Sprite ring;
        RectTransform mark;

        public void Show(Vector3 scaled)
        {
            Vector3 at = PlanetariumCamera.Camera.WorldToScreenPoint(scaled);
            if (at.z <= 0 || !MapViewCanvasUtil.NodeContainer)
            {
                Hide();
                return;
            }
            if (mark == null) mark = Create();
            if (!mark.gameObject.activeSelf) mark.gameObject.SetActive(true);
            RectTransformUtility.ScreenPointToWorldPointInRectangle(MapViewCanvasUtil.MapViewCanvasRect, at, UIMasterController.Instance.uiCamera, out Vector3 place);
            mark.position = place;
        }

        public void Hide()
        {
            if (mark != null && mark.gameObject.activeSelf) mark.gameObject.SetActive(false);
        }

        public void Destroy()
        {
            if (mark != null) Object.Destroy(mark.gameObject);
        }

        static RectTransform Create()
        {
            var r = new GameObject("WhenThereFocus") { layer = 5 }.AddComponent<RectTransform>();
            r.SetParent(MapViewCanvasUtil.NodeContainer, false);
            r.SetAsFirstSibling();
            r.sizeDelta = new Vector2(Size, Size);
            var i = r.gameObject.AddComponent<Image>();
            i.sprite = Ring();
            i.color = new Color32(0xEA, 0xE5, 0xD6, 0xFF);
            i.raycastTarget = false;
            return r;
        }

        /// <summary>A light ring between two dark ones: seen on the black sky, on a line of any colour and on a planet.</summary>
        static Sprite Ring()
        {
            if (ring != null) return ring;
            const int side = 64;
            var t = new Texture2D(side, side, TextureFormat.ARGB32, false) { name = "WhenThereRing", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < side; y++)
                for (int x = 0; x < side; x++)
                {
                    float off = Mathf.Abs(new Vector2(x - (side - 1) / 2f, y - (side - 1) / 2f).magnitude - 25);
                    float body = Mathf.Clamp01(2.7f - off), rim = Mathf.Clamp01(5.5f - off);
                    t.SetPixel(x, y, new Color(body, body, body, rim * Mathf.Lerp(0.6f, 1, body)));
                }
            t.Apply();
            return ring = Sprite.Create(t, new Rect(0, 0, side, side), new Vector2(0.5f, 0.5f));
        }
    }
}
