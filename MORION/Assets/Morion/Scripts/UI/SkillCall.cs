using UnityEngine;
using UnityEngine.UI;
using Morion.Data;
using Morion.Player;

namespace Morion
{
    // UI_SKILLCALL: when the heroine casts a skill, its name sweeps in beside her head on a leaning brush-stroke band
    // in the skill's own colour (darkened): the band wipes in from the left, the name slides in after it, both hold
    // a moment, then slide off to the right and fade. The ultimate calls its name too, bigger and gold, the moment
    // its gather starts. A new call takes the place of the one showing. Real time (slow motion doesn't stretch it).
    // Under the HUD; hidden while a menu is open. Listens to SkillCaster.CastBegan and watches UltimateStrike;
    // changes nothing. Tunables: LookProfile.SkillCall*.
    public class SkillCall : MonoBehaviour
    {
        public static SkillCall Instance { get; private set; }

        // read-outs for the self-test
        public int Calls { get; private set; }
        public string TextNow => _text != null ? _text.text : "";
        public float AlphaNow { get; private set; }
        public float WipeNow => _band != null ? _band.Wipe : 0f;
        public bool UltNow { get; private set; }
        public Color BandNow => _band != null ? _band.Fill : Color.clear;

        Canvas _canvas;
        RectTransform _root, _bandRt, _textRt;
        SkillCallBand _band;
        Text _text;
        Outline _edge;
        float _t = -1f, _at;
        Transform _owner;
        UltimateStrike.Phase _lastPhase = UltimateStrike.Phase.Ready;
        int _seed;

        static LookProfile Look => UiSkin.Look;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance == null) new GameObject("SkillCall").AddComponent<SkillCall>();
            else Instance.ResetForTest();
            SkillCaster.CastBegan -= OnCastBegan; SkillCaster.CastBegan += OnCastBegan;
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            _canvas = gameObject.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = -2;   // over the world's overlays, under the HUD and menus
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 1f;
            var root = new GameObject("Call", typeof(RectTransform));
            root.transform.SetParent(transform, false);
            _root = (RectTransform)root.transform;
            _root.anchorMin = _root.anchorMax = Vector2.zero; _root.pivot = new Vector2(0f, 0.5f);
            var b = new GameObject("Band", typeof(RectTransform));
            b.transform.SetParent(_root, false);
            _bandRt = (RectTransform)b.transform;
            _bandRt.anchorMin = _bandRt.anchorMax = new Vector2(0f, 0.5f); _bandRt.pivot = new Vector2(0f, 0.5f);
            _band = b.AddComponent<SkillCallBand>(); _band.raycastTarget = false;
            var tg = new GameObject("Name", typeof(RectTransform), typeof(Text));
            tg.transform.SetParent(_root, false);
            _textRt = (RectTransform)tg.transform;
            _textRt.anchorMin = _textRt.anchorMax = new Vector2(0f, 0.5f); _textRt.pivot = new Vector2(0f, 0.5f);
            _text = tg.GetComponent<Text>();
            _text.raycastTarget = false; _text.fontStyle = FontStyle.BoldAndItalic; _text.alignment = TextAnchor.MiddleLeft;
            _text.horizontalOverflow = HorizontalWrapMode.Overflow; _text.verticalOverflow = VerticalWrapMode.Overflow;
            _edge = tg.AddComponent<Outline>(); _edge.effectDistance = new Vector2(2f, -2f);
            root.SetActive(false);
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        static void OnCastBegan(SkillCaster sc, SkillData s, float delay)
        {
            var self = Instance;
            if (self == null || sc == null || s == null || !Look.SkillCallEnabled) return;
            if (sc.GetComponent<PlayerController>() == null) return;   // only hers
            self.Show(sc.transform, SkillCallName(s.DisplayName, s.Id), s.EffectColor, false);
        }

        // ---- pure rules ----
        // The name to call: its display name, else its id, else nothing.
        public static string SkillCallName(string display, string id)
            => !string.IsNullOrWhiteSpace(display) ? display.Trim() : !string.IsNullOrWhiteSpace(id) ? id.Trim() : "";

        // The band's colour: the skill's colour darkened by `darken`, at `alpha`.
        public static Color SkillCallBandColor(Color effect, float darken, float alpha)
        {
            var c = Color.Lerp(effect, Color.black, Mathf.Clamp01(darken));
            c.a = Mathf.Clamp01(alpha);
            return c;
        }

        // The call `t` real s in: how much of the band is drawn (0..1), where the text is (-1 = slid in from the left,
        // 0 = in place, +1 = slid off to the right) and how visible it is.
        public static void SkillCallPose(float t, float inS, float holdS, float outS, out float wipe, out float slide, out float alpha)
        {
            float a = Mathf.Max(0.01f, inS), h = Mathf.Max(0f, holdS), o = Mathf.Max(0.01f, outS);
            if (t < 0f || t >= a + h + o) { wipe = 0f; slide = 0f; alpha = 0f; return; }
            if (t < a)
            {
                float k = t / a;
                wipe = 1f - (1f - k) * (1f - k);
                slide = -(1f - k) * (1f - k);
                alpha = Mathf.Clamp01(k * 1.5f);
                return;
            }
            wipe = 1f;
            if (t < a + h) { slide = 0f; alpha = 1f; return; }
            float u = (t - a - h) / o;
            slide = u * u;
            alpha = 1f - u;
        }

        // The band's outline in its own rect (w x h, origin bottom-left), drawn to `wipe` of its width: a strip leaning
        // right by `slant` with ragged ends (each end's middle points pushed in or out by up to `ragged`, the same for
        // the same `seed`). Bottom edge left to right, up the right end, top edge right to left, down the left end.
        public static Vector2[] SkillCallBand(float w, float h, float slant, float ragged, float wipe, int seed)
        {
            if (w <= 0f || h <= 0f || wipe <= 0f) return null;
            slant = Mathf.Clamp(slant, 0f, w * 0.4f);
            float rg = Mathf.Max(0f, ragged);
            float right = Mathf.Max(slant * 2f, w * Mathf.Clamp01(wipe));
            const int mids = 3;
            var pts = new Vector2[4 + mids * 2];
            int n = 0;
            pts[n++] = new Vector2(0f, 0f);
            pts[n++] = new Vector2(right - slant, 0f);
            for (int i = 1; i <= mids; i++)
            {
                float k = i / (mids + 1f);
                float x = Mathf.Lerp(right - slant, right, k) + (SpeedLines.SpeedHash(i, seed, 11) - 0.5f) * 2f * rg;
                pts[n++] = new Vector2(Mathf.Min(x, w + rg), h * k);
            }
            pts[n++] = new Vector2(right, h);
            pts[n++] = new Vector2(slant, h);
            for (int i = 1; i <= mids; i++)
            {
                float k = i / (mids + 1f);
                float x = Mathf.Lerp(slant, 0f, k) + (SpeedLines.SpeedHash(i, seed, 13) - 0.5f) * 2f * rg;
                pts[n++] = new Vector2(x, h * (1f - k));
            }
            return pts;
        }

        // ---- show ----
        public void Show(Transform owner, string callName, Color effect, bool ult)
        {
            var L = Look;
            if (!L.SkillCallEnabled || string.IsNullOrEmpty(callName)) return;
            if (_text.font == null)
            {
                var hud = FindAnyObjectByType<HudController>();
                _text.font = hud != null && hud.LogText != null && hud.LogText.font != null ? hud.LogText.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
            _owner = owner;
            UltNow = ult;
            _text.text = callName;
            _text.fontSize = ult ? L.SkillCallUltFontSize : L.SkillCallFontSize;
            _text.color = ult ? L.SkillCallUltText : L.SkillCallText;
            float tw = Mathf.Max(20f, _text.preferredWidth), th = Mathf.Max(10f, _text.preferredHeight);
            float bw = tw + L.SkillCallPadX * 2f + L.SkillCallSlant, bh = th + L.SkillCallPadY * 2f;
            _bandRt.sizeDelta = new Vector2(bw, bh);
            _textRt.sizeDelta = new Vector2(tw, th);
            _band.Fill = ult ? L.SkillCallUltBand : SkillCallBandColor(effect, L.SkillCallDarken, L.SkillCallBandAlpha);
            _band.Slant = L.SkillCallSlant; _band.Ragged = L.SkillCallRagged; _band.Seed = ++_seed;
            _t = 0f; _at = Time.realtimeSinceStartup;
            _root.gameObject.SetActive(true);
            Calls++;
            Pose(L);
        }

        void Update()
        {
            var L = Look;
            var u = UltimateStrike.Instance;
            if (u != null)
            {
                var ph = u.Now;
                if (ph == UltimateStrike.Phase.Gather && _lastPhase != UltimateStrike.Phase.Gather && L.SkillCallEnabled && L.SkillCallUltimate)
                    Show(u.transform, L.SkillCallUltName, L.SkillCallUltBand, true);
                _lastPhase = ph;
            }
            if (_t < 0f) return;
            _t = Time.realtimeSinceStartup - _at;
            if (!L.SkillCallEnabled || _t >= L.SkillCallIn + L.SkillCallHold + L.SkillCallOut || _owner == null) { Hide(); return; }
            Pose(L);
        }

        void Pose(LookProfile L)
        {
            SkillCallPose(_t, L.SkillCallIn, L.SkillCallHold, L.SkillCallOut, out float wipe, out float slide, out float alpha);
            var cam = UnityEngine.Camera.main;
            float scale = _canvas != null && _canvas.transform.localScale.x > 1e-4f ? _canvas.transform.localScale.x : 1f;
            Vector3 head = _owner != null ? _owner.position + Vector3.up * SpeechBubble.HeadHeight(_owner) : Vector3.zero;
            Vector3 sp = cam != null ? cam.WorldToScreenPoint(head) : new Vector3(Screen.width * 0.5f, Screen.height * 0.6f, 1f);
            if (sp.z <= 0.1f || MenuState.AnyOpen) alpha = 0f;
            _root.anchoredPosition = new Vector2(sp.x, sp.y) / scale + L.SkillCallOffset;
            _band.Wipe = wipe;
            var f = _band.Fill; f.a = (UltNow ? L.SkillCallUltBand.a : Mathf.Clamp01(L.SkillCallBandAlpha)) * alpha; _band.Fill = f;
            _band.SetVerticesDirty();
            _textRt.anchoredPosition = new Vector2(L.SkillCallPadX + L.SkillCallSlant * 0.5f + slide * L.SkillCallSlide, 0f);
            var c = UltNow ? L.SkillCallUltText : L.SkillCallText; c.a *= alpha; _text.color = c;
            var oc = L.SkillCallOutline; oc.a *= alpha; _edge.effectColor = oc;
            AlphaNow = alpha;
        }

        void Hide()
        {
            _t = -1f; AlphaNow = 0f; _owner = null;
            if (_root != null) _root.gameObject.SetActive(false);
        }

        internal void ResetForTest() { Hide(); _lastPhase = UltimateStrike.Instance != null ? UltimateStrike.Instance.Now : UltimateStrike.Phase.Ready; }
        internal static void CastHookForTest(SkillCaster sc, SkillData s) => OnCastBegan(sc, s, 0.2f);
    }
}
