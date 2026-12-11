using UnityEngine;
using UnityEngine.UI;
using Morion.Data;
using Morion.Player;

namespace Morion
{
    // Covers hard cuts with a soft fade. When the heroine falls, the screen dims to a warm dark over the last
    // FadeOutSeconds before the respawn warp (PlayerController.RespawnIn), stays dark a moment with a short
    // line, then opens again after the warp (PlayerController.Respawned), so the camera snap is never seen.
    // Cover(...) is there for any other warp. Unscaled time. Tunables: LookProfile.Fade*.
    public class ScreenFade : MonoBehaviour
    {
        public static ScreenFade Instance { get; private set; }

        Image _veil;
        Text _line;
        CanvasGroup _lineGroup;
        PlayerController _pc;
        float _alpha, _hold, _lineA;
        bool _opening;
        float _coverOut = -1f, _coverHold;

        // read-outs for the self-test
        public float Alpha => _alpha;
        public float LineAlpha => _lineA;
        public bool Opening => _opening;
        public int Covers { get; private set; }

        static LookProfile Look => UiSkin.Look;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance == null) new GameObject("ScreenFade").AddComponent<ScreenFade>();
            else Instance._pc = null;
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;   // over the HUD and menus
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 1f;

            var v = new GameObject("Veil", typeof(RectTransform), typeof(Image));
            v.transform.SetParent(transform, false);
            var rt = (RectTransform)v.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            _veil = v.GetComponent<Image>(); _veil.raycastTarget = false;

            var l = new GameObject("Line", typeof(RectTransform), typeof(CanvasGroup), typeof(Text));
            l.transform.SetParent(transform, false);
            var lr = (RectTransform)l.transform;
            lr.anchorMin = lr.anchorMax = lr.pivot = new Vector2(0.5f, 0.5f); lr.sizeDelta = new Vector2(900f, 60f);
            _line = l.GetComponent<Text>(); _lineGroup = l.GetComponent<CanvasGroup>();
            _lineGroup.blocksRaycasts = false; _lineGroup.interactable = false;
            var hud = FindAnyObjectByType<HudController>();
            _line.font = hud != null && hud.LogText != null && hud.LogText.font != null ? hud.LogText.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _line.alignment = TextAnchor.MiddleCenter; _line.raycastTarget = false;
            _line.horizontalOverflow = HorizontalWrapMode.Overflow;
            Apply();
        }

        void OnEnable() { PlayerController.Respawned += OnRespawned; }
        void OnDisable() { PlayerController.Respawned -= OnRespawned; }
        void OnDestroy() { if (Instance == this) Instance = null; }

        void OnRespawned(PlayerController pc)
        {
            if (!Look.FadeEnabled) return;
            // the warp just happened: be fully dark now, hold, then open
            _alpha = 1f; _hold = Mathf.Max(0f, Look.FadeHoldSeconds); _opening = true;
        }

        // Dim over `outSeconds`, hold dark for `hold`, then open; for warps other than the respawn.
        public void Cover(float outSeconds, float hold)
        {
            Covers++;
            _coverOut = Mathf.Max(0.01f, outSeconds); _coverHold = Mathf.Max(0f, hold); _opening = false;
        }

        void Update()
        {
            var L = Look;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            if (_pc == null) _pc = FindAnyObjectByType<PlayerController>();

            float want = -1f;   // -1: no closing in progress
            if (L.FadeEnabled && _pc != null)
            {
                float left = _pc.RespawnIn;
                if (left > 0f && left <= L.FadeOutSeconds)
                    want = 1f - left / Mathf.Max(0.01f, L.FadeOutSeconds);
            }
            if (_coverOut > 0f)
            {
                _alpha = Mathf.MoveTowards(_alpha, 1f, dt / _coverOut);
                if (_alpha >= 1f) { _coverOut = -1f; _hold = _coverHold; _opening = true; }
            }
            else if (want >= 0f) { _alpha = Mathf.Max(_alpha, want); _opening = false; }
            else if (_opening)
            {
                if (_hold > 0f) _hold -= dt;
                else
                {
                    _alpha = Mathf.MoveTowards(_alpha, 0f, dt / Mathf.Max(0.01f, L.FadeInSeconds));
                    if (_alpha <= 0f) _opening = false;
                }
            }
            else if (_alpha > 0f && (_pc == null || _pc.RespawnIn <= 0f))
                _alpha = Mathf.MoveTowards(_alpha, 0f, dt / Mathf.Max(0.01f, L.FadeInSeconds));   // never left dark

            // the line shows only while it is (nearly) dark
            float lineWant = _alpha > 0.9f && !string.IsNullOrEmpty(L.FadeRespawnLine) && (_hold > 0f || want > 0.9f) ? 1f : 0f;
            _lineA = Mathf.MoveTowards(_lineA, lineWant, dt / 0.25f);
            Apply();
        }

        void Apply()
        {
            var L = Look;
            var c = L.FadeColor;
            // eased so the dimming starts gently and the opening ends gently
            float e = _alpha * _alpha * (3f - 2f * _alpha);
            _veil.color = new Color(c.r, c.g, c.b, e);
            _veil.enabled = e > 0.001f;
            _line.text = L.FadeRespawnLine ?? "";
            _line.fontSize = L.FadeLineSize;
            _line.color = L.FadeLineColor;
            _lineGroup.alpha = _lineA;
        }

        internal void ResetForTest() { _alpha = 0f; _hold = 0f; _opening = false; _coverOut = -1f; _lineA = 0f; Apply(); }
        internal void RespawnedForTest() => OnRespawned(null);
    }
}
