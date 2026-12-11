using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Morion.Data;

namespace Morion
{
    // Warm storybook UI skin built from code: rounded 9-sliced sprites (generated once), a cream rim on panels,
    // soft rarity frames, warm text shadows, and a small pop when a panel opens. All colours and sizes come
    // from LookProfile.Ui* so they can be tuned without code. Off (UiSkinEnabled=false) = old flat boxes.
    public static class UiSkin
    {
        static LookProfile _look;
        public static LookProfile Look
        {
            get
            {
                var d = Morion.Systems.LookDirector.Instance;
                if (d != null && d.Data != null) return d.Data;
                return _look != null ? _look : (_look = LookProfile.LoadOrDefault());
            }
        }
        public static bool On => Look.UiSkinEnabled;

        static readonly Dictionary<string, Sprite> Sprites = new();

        // Rounded rect: fill (white, shaded darker toward the bottom by `shade`) and/or a rim `rim` px wide.
        public static Sprite Rounded(float radius, float rim, bool fill, float shade)
        {
            int r = Mathf.Clamp(Mathf.RoundToInt(radius), 4, 48);
            string key = $"{r}/{rim:0.#}/{fill}/{shade:0.00}";
            if (Sprites.TryGetValue(key, out var sp) && sp != null) return sp;
            int n = r * 2 + 8;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "UiRounded" + key };
            var px = new Color[n * n];
            float half = n * 0.5f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    // signed distance to a rounded square filling the texture
                    float qx = Mathf.Abs(x + 0.5f - half) - (half - r), qy = Mathf.Abs(y + 0.5f - half) - (half - r);
                    float outside = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
                    float cover = Mathf.Clamp01(0.5f - outside);
                    float a = 0f;
                    if (fill) a = cover;
                    if (rim > 0f) a = fill ? a : cover * Mathf.Clamp01(outside + rim + 0.5f);
                    float v = y / (float)(n - 1);
                    float lum = fill ? Mathf.Lerp(1f - shade, 1f, v) : 1f;
                    px[y * n + x] = new Color(lum, lum, lum, a);
                }
            tex.SetPixels(px); tex.Apply(false, true);
            float b = r + 2;
            sp = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
            Sprites[key] = sp;
            return sp;
        }

        static void Sliced(Image img, Sprite s)
        {
            img.sprite = s; img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = 1f;
        }

        // Panel: rounded shaded fill in UiPanel plus a cream rim drawn behind the content.
        public static void Panel(Image img)
        {
            if (img == null || !On) return;
            var L = Look;
            Sliced(img, Rounded(L.UiPanelRadius, 0f, true, L.UiPanelShade));
            img.color = L.UiPanel;
            var rimT = img.transform.Find("UiRim");
            Image rim;
            if (rimT == null)
            {
                var go = new GameObject("UiRim", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(img.transform, false);
                var rt = (RectTransform)go.transform;
                rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
                rt.offsetMin = new Vector2(5, 5); rt.offsetMax = new Vector2(-5, -5);
                go.transform.SetAsFirstSibling();
                rim = go.GetComponent<Image>(); rim.raycastTarget = false;
            }
            else rim = rimT.GetComponent<Image>();
            Sliced(rim, Rounded(Mathf.Max(6f, L.UiPanelRadius - 5f), 2.5f, false, 0f));
            rim.color = L.UiPanelRim;
            Pop(img.gameObject);
        }

        public static void Button(Image img)
        {
            if (img == null || !On) return;
            var L = Look;
            Sliced(img, Rounded(L.UiSlotRadius, 0f, true, 0.12f));
            img.color = L.UiButton;
        }

        public static void Highlight(Image img, Color c)
        {
            if (img == null || !On) return;
            Sliced(img, Rounded(Look.UiSlotRadius, 0f, true, 0f));
            img.color = c;
        }

        // Slot parts: rounded ring frame, rounded fill, rounded cooldown shade.
        public static void Slot(Image frame, Image back, Image shade)
        {
            if (!On) return;
            var L = Look;
            if (frame != null) Sliced(frame, Rounded(L.UiSlotRadius, 3f, false, 0f));
            if (back != null) { Sliced(back, Rounded(Mathf.Max(4f, L.UiSlotRadius - 2f), 0f, true, 0.18f)); back.color = L.UiSlotFill; }
            if (shade != null) Sliced(shade, Rounded(Mathf.Max(4f, L.UiSlotRadius - 2f), 0f, true, 0f));
        }

        // Rarity / state colours pulled a little toward warm cream so they read soft, not neon on dark.
        public static Color SoftFrame(Color c)
        {
            if (!On) return c;
            var cream = new Color(1f, 0.93f, 0.8f, c.a);
            return Color.Lerp(c, cream, Look.UiFrameSoften);
        }

        // Hard black text outlines become a soft warm drop shadow.
        public static void Text(Text t)
        {
            if (t == null || !On) return;
            var o = t.GetComponent<Outline>();
            if (o != null) { o.effectColor = Look.UiTextShadow; o.effectDistance = new Vector2(1.2f, -1.4f); }
            else
            {
                var s = t.GetComponent<Shadow>();
                if (s == null) s = t.gameObject.AddComponent<Shadow>();
                s.effectColor = Look.UiTextShadow; s.effectDistance = new Vector2(1.2f, -1.4f);
            }
        }

        // Cool grey / lavender label colours of the old dark skin, mapped to warm equivalents.
        static readonly (string from, string to)[] Warm =
        {
            ("#BBBBBB", "#EAD7BC"), ("#9C96B4", "#DCC4A2"), ("#AFA8C8", "#EBD3AE"), ("#777777", "#BFA690"),
            ("#AAAAAA", "#D2BCA0"), ("#9A94B0", "#CDB596"), ("#8A84A0", "#BBA285")
        };
        public static string WarmText(string s)
        {
            if (string.IsNullOrEmpty(s) || !On) return s;
            foreach (var (from, to) in Warm) s = s.Replace(from, to);
            return s;
        }

        public static void Pop(GameObject go)
        {
            if (go != null && go.GetComponent<UiPop>() == null) go.AddComponent<UiPop>();
        }
    }

    // Scale-and-fade pop each time the panel is shown (unscaled time, so it also plays while paused).
    public class UiPop : MonoBehaviour
    {
        float _t = 1f;
        CanvasGroup _group;
        public float Progress => _t;

        void OnEnable()
        {
            // batch runs (self-test, playtest captures) photograph a panel the frame after opening it: no pop there
            if (!UiSkin.On || Application.isBatchMode) { _t = 1f; transform.localScale = Vector3.one; if (_group != null) _group.alpha = 1f; return; }
            _t = 0f;
            if (Time.timeSinceLevelLoad > 1f) Morion.Systems.Sfx.PlayUiOpen();   // not for panels built at load
            if (_group == null) _group = GetComponent<CanvasGroup>();
            if (_group == null) _group = gameObject.AddComponent<CanvasGroup>();
            Apply();
        }

        void Update()
        {
            if (_t >= 1f) return;
            _t = Mathf.Min(1f, _t + Time.unscaledDeltaTime / Mathf.Max(0.01f, UiSkin.Look.UiPopTime));
            Apply();
        }

        void Apply()
        {
            float k = _t, e = 1f - (1f - k) * (1f - k) * (1f - k);
            float overshoot = Mathf.Sin(k * Mathf.PI) * 0.025f;
            float s = Mathf.Lerp(UiSkin.Look.UiPopScale, 1f, e) + overshoot;
            transform.localScale = new Vector3(s, s, 1f);
            if (_group != null) _group.alpha = Mathf.Clamp01(e * 1.4f);
        }
    }
}
