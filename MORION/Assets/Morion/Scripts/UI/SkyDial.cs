using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Morion.Data;
using Morion.Systems;

namespace Morion
{
    // UI_SKYDIAL: a small half-round window just under the minimap where the day can be read at a glance. The sun
    // (with slowly turning rays) climbs from the left edge at sunrise, crosses the top at noon and sets on the
    // right; the moon follows on the other side of the wheel, so at night it is the moon that crosses. Both sink
    // behind the window's bottom edge, so a rising sun shows only its top half. The sky inside follows the same
    // day/dusk/night bands as the real sky, stars twinkle in it at night, and while it rains a little cloud drops
    // streaks. Under the window one word names the part of the day (새벽, 아침, 낮, 저녁, 밤) and pops when it changes,
    // which matters here because creatures doze, moon blades bite and stars come out at night. Hidden while a menu
    // is open or when there is no day cycle. Reads DayNightCycle and WeatherSystem; changes neither.
    // Tunables: LookProfile.SkyDial*.
    public class SkyDial : MonoBehaviour
    {
        public static SkyDial Instance { get; private set; }

        // read-outs for the self-test
        public string Phase { get; private set; } = "";
        public int PhaseChanges { get; private set; }
        public Vector2 SunAt { get; private set; }    // px from the window's bottom middle (+y up)
        public Vector2 MoonAt { get; private set; }
        public float StarAlpha { get; private set; }
        public float CloudAlpha { get; private set; }
        public float Alpha => _group != null ? _group.alpha : 0f;
        public Color SkyTop { get; private set; }

        // test overrides (< 0 = live)
        internal float TestTime = -1f, TestWet = -1f;

        Canvas _canvas;
        CanvasGroup _group;
        RectTransform _root, _window, _sun, _sunRays, _moon, _cloud, _label;
        Image _skyLow, _skyTop, _rim, _ground, _sunImg, _raysImg, _moonImg, _cloudImg;
        Text _text; Shadow _shadow;
        readonly List<Image> _stars = new();
        readonly List<RectTransform> _drops = new();
        readonly List<Image> _dropImgs = new();
        RectTransform _mm; float _mmLook;
        readonly Vector3[] _corners = new Vector3[4];
        int _phaseIdx = -1; float _pop = -1f;

        static LookProfile Look => UiSkin.Look;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance == null) new GameObject("SkyDial").AddComponent<SkyDial>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            _canvas = gameObject.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 3;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 1f;
            Build();
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        // ---- pure rules ----
        // Where the sun (or the moon) is on the wheel at time t01 (0 sunrise, .25 noon, .5 sunset, .75 midnight),
        // as px from the window's bottom middle for a wheel of `radius`: the sun starts at the left edge and turns
        // over the top to the right; the moon is half a turn behind.
        public static Vector2 SkyDialPos(float t01, bool moon, float radius)
        {
            float a = (180f - Mathf.Repeat(t01, 1f) * 360f + (moon ? 180f : 0f)) * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Mathf.Max(0f, radius);
        }

        // Which part of the day t01 is in: the part whose start came most recently (wrapping round midnight).
        // -1 when there are no parts.
        public static int SkyDialPhase(float t01, float[] starts)
        {
            if (starts == null || starts.Length == 0) return -1;
            int best = 0; float bestGap = float.MaxValue;
            for (int i = 0; i < starts.Length; i++)
            {
                float gap = Mathf.Repeat(t01 - starts[i], 1f);
                if (gap < bestGap) { bestGap = gap; best = i; }
            }
            return best;
        }

        // The window's sky at t01: top and low colours from the same day/dusk bands as the real sky, greyed by rain.
        public static void SkyDialSky(LookProfile L, float t01, float wet, out Color top, out Color low)
        {
            LookDirector.Bands(t01, out float day, out float dusk);
            top = Color.Lerp(L.SkyDialNightTop, L.SkyDialDayTop, day);
            low = Color.Lerp(L.SkyDialNightLow, L.SkyDialDayLow, day);
            top = Color.Lerp(top, L.SkyDialDuskTop, dusk * 0.6f);
            low = Color.Lerp(low, L.SkyDialDuskLow, dusk * 0.85f);
            float g = Mathf.Clamp01(wet) * L.SkyDialRainGrey;
            var grey = L.SkyDialRainSky; grey.a = 1f;
            top = Color.Lerp(top, grey * (0.35f + 0.65f * day), g); top.a = 1f;
            low = Color.Lerp(low, grey * (0.45f + 0.55f * day), g); low.a = 1f;
        }

        // How strongly the stars show for `day` light (0 night .. 1 full day): none above `below`, full in the dark.
        public static float SkyDialStars(float day, float below)
            => Mathf.Clamp01((Mathf.Max(0.01f, below) - day) / Mathf.Max(0.01f, below));

        // Where the window's top middle goes (px from the top-right corner of a 1920x1080-scaled canvas) so it sits
        // `gap` px under a minimap whose screen corners are bottomLeft..topRight, on a screen of `screen` px and a
        // canvas scale of `scale`.
        public static Vector2 SkyDialUnder(Vector2 bottomLeft, Vector2 topRight, Vector2 screen, float scale, float gap)
        {
            float k = Mathf.Max(0.01f, scale);
            return new Vector2(((bottomLeft.x + topRight.x) * 0.5f - screen.x) / k, (bottomLeft.y - screen.y) / k - Mathf.Max(0f, gap));
        }

        // How big the word is `t` s into its pop of `seconds` s (1 outside the pop).
        public static float SkyDialPop(float t, float seconds, float scale)
        {
            if (t < 0f || t >= Mathf.Max(0.01f, seconds)) return 1f;
            float k = t / Mathf.Max(0.01f, seconds);
            return 1f + (Mathf.Max(1f, scale) - 1f) * Mathf.Sin(k * Mathf.PI) * (1f - 0.4f * k);
        }

        // ---- build ----
        void Build()
        {
            var L = Look;
            var go = new GameObject("Dial", typeof(RectTransform), typeof(CanvasGroup));
            go.transform.SetParent(transform, false);
            _root = (RectTransform)go.transform;
            _root.anchorMin = _root.anchorMax = new Vector2(1f, 1f); _root.pivot = new Vector2(0.5f, 1f);
            _group = go.GetComponent<CanvasGroup>(); _group.alpha = 0f; _group.blocksRaycasts = false; _group.interactable = false;

            // the window: clips everything inside it at its round top and flat bottom edge
            _window = NewRect("Window", _root);
            _window.anchorMin = _window.anchorMax = new Vector2(0.5f, 1f); _window.pivot = new Vector2(0.5f, 1f);
            _window.anchoredPosition = Vector2.zero;
            _window.gameObject.AddComponent<RectMask2D>();
            _skyLow = NewImage("SkyLow", _window, Baked("halfdisc", 128, 64, HalfDisc));
            Stretch(_skyLow.rectTransform);
            _skyTop = NewImage("SkyTop", _window, Baked("halfdiscfade", 128, 64, HalfDiscFade));
            Stretch(_skyTop.rectTransform);
            var dot = Baked("dot", 16, 16, Dot);
            int n = L.SkyDialStars != null ? L.SkyDialStars.Length : 0;
            for (int i = 0; i < n; i++)
            {
                var s = NewImage("Star" + i, _window, dot);
                s.rectTransform.anchorMin = s.rectTransform.anchorMax = new Vector2(0.5f, 0f);
                _stars.Add(s);
            }
            _sunRays = NewRect("SunRays", _window);
            _raysImg = _sunRays.gameObject.AddComponent<Image>(); _raysImg.raycastTarget = false; _raysImg.sprite = Baked("rays", 64, 64, Rays);
            _sunRays.anchorMin = _sunRays.anchorMax = new Vector2(0.5f, 0f);
            _sunImg = NewImage("Sun", _window, Baked("sun", 64, 64, SunDisc)); _sun = _sunImg.rectTransform;
            _sun.anchorMin = _sun.anchorMax = new Vector2(0.5f, 0f);
            _moonImg = NewImage("Moon", _window, Baked("moon", 64, 64, Crescent)); _moon = _moonImg.rectTransform;
            _moon.anchorMin = _moon.anchorMax = new Vector2(0.5f, 0f);
            _cloudImg = NewImage("Cloud", _window, Baked("cloud", 64, 40, Cloud)); _cloud = _cloudImg.rectTransform;
            _cloud.anchorMin = _cloud.anchorMax = new Vector2(0.5f, 0f);
            for (int i = 0; i < Mathf.Clamp(L.SkyDialDrops, 0, 8); i++)
            {
                var d = NewImage("Drop" + i, _window, null);
                d.rectTransform.anchorMin = d.rectTransform.anchorMax = new Vector2(0.5f, 0f);
                _drops.Add(d.rectTransform); _dropImgs.Add(d);
            }
            // rim over the window, ground strip under it
            _rim = NewImage("Rim", _root, Baked("halfring", 128, 66, HalfRing));
            _rim.rectTransform.anchorMin = _rim.rectTransform.anchorMax = new Vector2(0.5f, 1f); _rim.rectTransform.pivot = new Vector2(0.5f, 1f);
            _ground = NewImage("Ground", _root, UiSkin.Rounded(8f, 0f, true, 0.2f)); _ground.type = Image.Type.Sliced;
            _ground.rectTransform.anchorMin = _ground.rectTransform.anchorMax = new Vector2(0.5f, 1f); _ground.rectTransform.pivot = new Vector2(0.5f, 1f);

            var hud = FindAnyObjectByType<HudController>();
            Font font = hud != null && hud.LogText != null && hud.LogText.font != null ? hud.LogText.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var tg = new GameObject("Phase", typeof(RectTransform), typeof(Text));
            tg.transform.SetParent(_ground.rectTransform, false);
            _label = (RectTransform)tg.transform;
            _label.anchorMin = _label.anchorMax = _label.pivot = new Vector2(0.5f, 0.5f);
            _label.sizeDelta = new Vector2(120f, 26f);
            _text = tg.GetComponent<Text>();
            _text.font = font; _text.fontStyle = FontStyle.Bold; _text.alignment = TextAnchor.MiddleCenter; _text.raycastTarget = false;
            _text.horizontalOverflow = HorizontalWrapMode.Overflow; _text.verticalOverflow = VerticalWrapMode.Overflow;
            _shadow = tg.AddComponent<Shadow>(); _shadow.effectDistance = new Vector2(1f, -1.5f);
        }

        static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        static Image NewImage(string name, Transform parent, Sprite sprite)
        {
            var rt = NewRect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.raycastTarget = false; img.sprite = sprite;
            return img;
        }

        static void Stretch(RectTransform rt) { rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero; }

        // ---- baked shapes (white, soft edges; tinted by the Image colour) ----
        static readonly Dictionary<string, Sprite> Shapes = new();
        delegate float Shape(float x, float y, int w, int h);

        static Sprite Baked(string key, int w, int h, Shape shape)
        {
            if (Shapes.TryGetValue(key, out var sp) && sp != null) return sp;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "SkyDial_" + key };
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    px[y * w + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(shape(x + 0.5f, y + 0.5f, w, h)));
            tex.SetPixels(px); tex.Apply(false, true);
            sp = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
            Shapes[key] = sp;
            return sp;
        }

        // half disc standing on the bottom edge
        static float HalfDisc(float x, float y, int w, int h)
        {
            float r = w * 0.5f - 1f;
            float d = new Vector2(x - w * 0.5f, y).magnitude;
            return r - d + 0.5f;
        }
        // the same, fading out toward the bottom (the top colour laid over the low one)
        static float HalfDiscFade(float x, float y, int w, int h)
            => HalfDisc(x, y, w, h) * Mathf.Pow(Mathf.Clamp01(y / h), 0.85f);
        // a rim 3 px wide around the half disc, with a fine horizon line along the bottom
        static float HalfRing(float x, float y, int w, int h)
        {
            float r = w * 0.5f - 2.5f;
            float d = new Vector2(x - w * 0.5f, y - 2f).magnitude;
            float ring = 1.9f - Mathf.Abs(d - r);
            float line = y < 3.5f && d <= r + 1.5f ? 1f : 0f;
            return Mathf.Max(ring, line);
        }
        static float Dot(float x, float y, int w, int h)
        {
            float d = new Vector2(x - w * 0.5f, y - h * 0.5f).magnitude / (w * 0.5f);
            return Mathf.Pow(Mathf.Clamp01(1f - d), 1.6f) * 1.4f;
        }
        static float SunDisc(float x, float y, int w, int h)
        {
            float d = new Vector2(x - w * 0.5f, y - h * 0.5f).magnitude;
            float core = 15.5f - d + 0.5f;
            float glow = Mathf.Clamp01(1f - (d - 15f) / 12f) * 0.35f;
            return Mathf.Max(core, glow);
        }
        static float Rays(float x, float y, int w, int h)
        {
            var v = new Vector2(x - w * 0.5f, y - h * 0.5f);
            float d = v.magnitude;
            if (d < 18f || d > 30f) return 0f;
            float ang = Mathf.Atan2(v.y, v.x) * 8f / (2f * Mathf.PI);   // 8 rays
            float across = Mathf.Abs(ang - Mathf.Round(ang)) * (2f * Mathf.PI * d / 8f);   // px from the ray's middle
            float width = Mathf.Lerp(2.6f, 0.8f, (d - 18f) / 12f);
            float along = Mathf.Clamp01((30f - d) / 3f) * Mathf.Clamp01((d - 18f) / 2f);
            return (width - across + 0.5f) * along;
        }
        static float Crescent(float x, float y, int w, int h)
        {
            float d1 = new Vector2(x - w * 0.5f, y - h * 0.5f).magnitude;
            float d2 = new Vector2(x - w * 0.5f - 9f, y - h * 0.5f - 6f).magnitude;
            float body = 22f - d1 + 0.5f;
            float bite = d2 - 19f + 0.5f;
            return Mathf.Min(body, bite);
        }
        static float Cloud(float x, float y, int w, int h)
        {
            float a = 11f - new Vector2(x - 20f, y - 14f).magnitude + 0.5f;
            float b = 14f - new Vector2(x - 34f, y - 20f).magnitude + 0.5f;
            float c = 10f - new Vector2(x - 47f, y - 14f).magnitude + 0.5f;
            float flat = y > 4f && y < 16f && x > 14f && x < 52f ? 1f : 0f;
            return Mathf.Max(Mathf.Max(a, b), Mathf.Max(c, flat));
        }

        // ---- live ----
        void Update()
        {
            var L = Look;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            var cyc = DayNightCycle.Instance;
            bool hasTime = TestTime >= 0f || cyc != null;
            bool show = L.SkyDialEnabled && hasTime && !MenuState.AnyOpen;
            _group.alpha = Mathf.MoveTowards(_group.alpha, show ? 1f : 0f, dt * 6f);
            if (!hasTime || !L.SkyDialEnabled) return;

            float t = TestTime >= 0f ? Mathf.Repeat(TestTime, 1f) : cyc.Time01;
            float wet = TestWet >= 0f ? Mathf.Clamp01(TestWet) : (WeatherSystem.Instance != null ? WeatherSystem.Instance.Wet : 0f);
            float w = Mathf.Max(40f, L.SkyDialWidth), half = w * 0.5f;

            _root.anchoredPosition = Place(L);
            _root.sizeDelta = new Vector2(w, half + 30f);
            _window.sizeDelta = new Vector2(w, half);
            _rim.rectTransform.sizeDelta = new Vector2(w + 4f, half + 3f);
            _rim.rectTransform.anchoredPosition = new Vector2(0f, 2f);
            _rim.color = L.SkyDialRim;
            _ground.rectTransform.sizeDelta = new Vector2(w * 0.72f, 26f);
            _ground.rectTransform.anchoredPosition = new Vector2(0f, -half - 3f);
            _ground.color = L.SkyDialGround;

            SkyDialSky(L, t, wet, out var top, out var low);
            SkyTop = top;
            _skyLow.color = low; _skyTop.color = top;

            LookDirector.Bands(t, out float day, out _);
            float pulse = 1f + L.SkyDialPulse * Mathf.Sin(Time.unscaledTime * L.SkyDialPulseHz * 2f * Mathf.PI);
            float orbit = half * L.SkyDialOrbit;
            SunAt = SkyDialPos(t, false, orbit);
            MoonAt = SkyDialPos(t, true, orbit);
            _sun.anchoredPosition = SunAt; _sunRays.anchoredPosition = SunAt;
            _sun.sizeDelta = Vector2.one * L.SkyDialSunSize * pulse;
            _sunRays.sizeDelta = Vector2.one * L.SkyDialSunSize * 1.9f;
            _sunRays.localRotation = Quaternion.Euler(0f, 0f, Time.unscaledTime * L.SkyDialRaySpin);
            _sunImg.color = L.SkyDialSun;
            var rc = L.SkyDialSun; rc.a *= 0.8f * (1f - 0.6f * Mathf.Clamp01(wet)); _raysImg.color = rc;
            _moon.anchoredPosition = MoonAt;
            _moon.sizeDelta = Vector2.one * L.SkyDialMoonSize * pulse;
            _moonImg.color = L.SkyDialMoon;

            StarAlpha = SkyDialStars(day, L.SkyDialStarsBelow) * (1f - 0.7f * Mathf.Clamp01(wet));
            var pts = L.SkyDialStars;
            for (int i = 0; i < _stars.Count; i++)
            {
                var p = pts != null && i < pts.Length ? pts[i] : Vector2.zero;
                var s = _stars[i];
                s.rectTransform.anchoredPosition = new Vector2(p.x * half * 0.92f, p.y * half * 0.92f);
                float tw = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * L.SkyDialTwinkleHz * 2f * Mathf.PI + i * 1.7f);
                float size = L.SkyDialStarSize * (0.8f + 0.25f * ((i * 7) % 3));
                s.rectTransform.sizeDelta = Vector2.one * size * (0.85f + 0.3f * tw);
                var c = L.SkyDialStar; c.a *= StarAlpha * tw; s.color = c;
            }

            CloudAlpha = Mathf.Clamp01((wet - L.SkyDialRainFrom) / Mathf.Max(0.01f, 1f - L.SkyDialRainFrom));
            var cloudAt = new Vector2(-half * 0.38f, half * 0.62f);
            _cloud.anchoredPosition = cloudAt + new Vector2(Mathf.Sin(Time.unscaledTime * 0.4f) * 3f, 0f);
            _cloud.sizeDelta = new Vector2(w * 0.36f, w * 0.225f);
            var cc = L.SkyDialCloud; cc.a *= CloudAlpha; _cloudImg.color = cc;
            float fall = Mathf.Max(1f, half * 0.55f);
            for (int i = 0; i < _drops.Count; i++)
            {
                var d = _drops[i];
                float u = Mathf.Repeat(Time.unscaledTime * L.SkyDialDropSpeed / fall + i * 0.37f, 1f);
                d.anchoredPosition = cloudAt + new Vector2((i - (_drops.Count - 1) * 0.5f) * w * 0.07f - u * 3f, -w * 0.06f - u * fall);
                d.sizeDelta = new Vector2(2f, L.SkyDialDropLength);
                d.localRotation = Quaternion.Euler(0f, 0f, -12f);
                var dc = L.SkyDialDrop; dc.a *= CloudAlpha * Mathf.Sin(u * Mathf.PI);
                _dropImgs[i].color = dc;
            }

            int idx = SkyDialPhase(t, L.SkyDialPhaseStarts);
            var names = L.SkyDialPhaseNames;
            if (idx != _phaseIdx)
            {
                if (_phaseIdx >= 0) { _pop = 0f; PhaseChanges++; }
                _phaseIdx = idx;
                Phase = names != null && idx >= 0 && idx < names.Length ? names[idx] : "";
                _text.text = Phase;
            }
            if (_pop >= 0f) { _pop += dt; if (_pop >= L.SkyDialPopSeconds) _pop = -1f; }
            _label.localScale = Vector3.one * SkyDialPop(_pop, L.SkyDialPopSeconds, L.SkyDialPopScale);
            _text.fontSize = L.SkyDialLabelSize;
            _text.color = L.SkyDialText;
            _shadow.effectColor = L.SkyDialShadow;
        }

        // Under the minimap when there is one on screen, else the fallback corner spot.
        Vector2 Place(LookProfile L)
        {
            if (_mm == null && Time.unscaledTime >= _mmLook)
            {
                _mmLook = Time.unscaledTime + 2f;
                var go = GameObject.Find("HUDCanvas/MinimapFrame");
                if (go != null) _mm = go.GetComponent<RectTransform>();
            }
            if (_mm == null || !_mm.gameObject.activeInHierarchy) return L.SkyDialFallback;
            var cv = _mm.GetComponentInParent<Canvas>();
            UnityEngine.Camera cam = cv != null && cv.renderMode != RenderMode.ScreenSpaceOverlay ? cv.worldCamera : null;
            _mm.GetWorldCorners(_corners);
            Vector2 bl = RectTransformUtility.WorldToScreenPoint(cam, _corners[0]);
            Vector2 tr = RectTransformUtility.WorldToScreenPoint(cam, _corners[2]);
            return SkyDialUnder(bl, tr, new Vector2(Screen.width, Screen.height), _canvas.scaleFactor, L.SkyDialGap);
        }

        internal void ResetForTest() { TestTime = -1f; TestWet = -1f; _pop = -1f; }
    }
}
