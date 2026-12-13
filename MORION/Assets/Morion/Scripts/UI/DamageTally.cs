using UnityEngine;
using UnityEngine.UI;
using Morion.Combat;
using Morion.Data;

namespace Morion
{
    // UI_DMGTALLY: while she keeps hitting one creature (each hit within DmgTallyWindow of the last), a running
    // total of the damage counts up beside it: the number rolls up to the sum, pops on each hit and warms from
    // cream to orange as it grows; when the creature falls it flashes gold and holds, then fades. A hit on another
    // creature, or a pause, starts a new total. One overlay text, unscaled time. Tunables: LookProfile.DmgTally*.
    public class DamageTally : MonoBehaviour
    {
        public static DamageTally Instance { get; private set; }

        RectTransform _root;
        Text _text;
        CanvasGroup _group;
        Canvas _canvas;
        Combatant _target;
        float _top;          // the target's height above its pivot (m)
        float _lastHit = -99f, _popAt = -99f, _sum, _shown;
        int _hits;
        bool _killed;

        // read-outs for the self-test
        public float Sum => _sum;
        public float Shown => _shown;
        public int Hits => _hits;
        public bool Killed => _killed;
        public Combatant Target => _target;
        public string LastText => _text != null ? _text.text : "";
        public float Alpha => _group != null ? _group.alpha : 0f;
        public int Totals { get; private set; }

        static LookProfile Look => UiSkin.Look;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance == null) new GameObject("DamageTally").AddComponent<DamageTally>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            _canvas = gameObject.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 2;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 1f;
        }

        void OnEnable() { Combatant.AnyDamaged += OnAnyDamaged; }
        void OnDisable() { Combatant.AnyDamaged -= OnAnyDamaged; }
        void OnDestroy() { if (Instance == this) Instance = null; }

        // ---- pure rules ----
        // Whether a hit at `now` continues the running total (same creature, soon enough, not already fallen).
        public static bool Continues(bool sameTarget, bool wasKilled, float last, float now, float window)
            => sameTarget && !wasKilled && now - last <= Mathf.Max(0.05f, window);

        // The shown number one step toward the total.
        public static float RollTo(float shown, float total, float dt, float rate, float min)
        {
            if (shown >= total) return total;
            float speed = Mathf.Max(Mathf.Max(0f, min), (total - shown) * Mathf.Max(0f, rate));
            return Mathf.Min(total, shown + speed * Mathf.Max(0f, dt));
        }

        public static Color ColorFor(LookProfile L, float total, bool killed)
        {
            if (L == null) return Color.white;
            if (killed) return L.DmgTallyKillColor;
            return Color.Lerp(L.DmgTallyColorLow, L.DmgTallyColorHigh, L.DmgTallyHotAt > 1e-3f ? Mathf.Clamp01(total / L.DmgTallyHotAt) : 1f);
        }

        public static float AlphaAt(float sinceLast, float hold, float fade)
        {
            if (sinceLast < 0f) return 0f;
            if (sinceLast <= hold) return 1f;
            return fade > 1e-4f ? Mathf.Clamp01(1f - (sinceLast - hold) / fade) : 0f;
        }

        public static float ScaleAt(float sincePop, float pop)
        {
            float k = Mathf.Clamp01(sincePop / 0.16f);
            return Mathf.Lerp(Mathf.Max(1f, pop), 1f, 1f - (1f - k) * (1f - k));
        }

        void OnAnyDamaged(Combatant c, float dmg, bool crit, bool killed)
        {
            if (c == null || c.IsPlayer || dmg <= 0f) return;
            Hit(c, dmg, killed, Time.unscaledTime);
        }

        void Hit(Combatant c, float dmg, bool killed, float now)
        {
            var L = Look;
            if (!L.DmgTallyEnabled) return;
            if (!Continues(c == _target, _killed, _lastHit, now, L.DmgTallyWindow))
            {
                _target = c; _sum = 0f; _shown = 0f; _hits = 0; _killed = false;
                _top = TopOf(c);
            }
            _sum += dmg;
            _hits++;
            _lastHit = now;
            if (killed) _killed = true;
            if (_hits == Mathf.Max(1, L.DmgTallyMinHits)) Totals++;
            if (_hits >= Mathf.Max(1, L.DmgTallyMinHits)) _popAt = now;
        }

        static float TopOf(Combatant c)
        {
            float top = 1.2f;
            var rends = c.GetComponentsInChildren<Renderer>();
            bool any = false; float maxY = 0f;
            foreach (var r in rends)
            {
                if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
                maxY = any ? Mathf.Max(maxY, r.bounds.max.y) : r.bounds.max.y; any = true;
            }
            if (any) top = Mathf.Max(0.3f, maxY - c.transform.position.y);
            return top;
        }

        void Ensure()
        {
            if (_root != null) return;
            var L = Look;
            var go = new GameObject("Tally", typeof(RectTransform), typeof(CanvasGroup));
            go.transform.SetParent(transform, false);
            _root = (RectTransform)go.transform;
            _root.pivot = new Vector2(0f, 0.5f);
            _group = go.GetComponent<CanvasGroup>(); _group.alpha = 0f; _group.blocksRaycasts = false; _group.interactable = false;
            var t = new GameObject("Text", typeof(RectTransform), typeof(Text));
            t.transform.SetParent(_root, false);
            var rt = (RectTransform)t.transform;
            rt.pivot = new Vector2(0f, 0.5f);
            rt.sizeDelta = new Vector2(420f, L.DmgTallyFontSize + 20f);
            _text = t.GetComponent<Text>();
            var hud = FindAnyObjectByType<HudController>();
            _text.font = hud != null && hud.LogText != null && hud.LogText.font != null ? hud.LogText.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _text.fontSize = L.DmgTallyFontSize; _text.fontStyle = FontStyle.Bold; _text.alignment = TextAnchor.MiddleLeft;
            _text.raycastTarget = false; _text.horizontalOverflow = HorizontalWrapMode.Overflow; _text.verticalOverflow = VerticalWrapMode.Overflow;
            UiSkin.Text(_text);
            var o = t.AddComponent<Outline>(); o.effectColor = new Color(0.25f, 0.1f, 0.05f, 0.9f); o.effectDistance = new Vector2(2f, -2f);
        }

        void LateUpdate()
        {
            var L = Look;
            float now = Time.unscaledTime;
            _shown = RollTo(_shown, _sum, Time.unscaledDeltaTime, L.DmgTallyRollRate, L.DmgTallyRollMin);
            bool showing = _target != null && _hits >= Mathf.Max(1, L.DmgTallyMinHits) && L.DmgTallyEnabled;
            if (!showing) { if (_group != null) _group.alpha = 0f; return; }
            Ensure();
            float a = MenuState.AnyOpen ? 0f : AlphaAt(now - _lastHit, L.DmgTallyHold * (_killed ? 1.4f : 1f), L.DmgTallyFade);
            var cam = UnityEngine.Camera.main;
            if (cam == null) a = 0f;
            else
            {
                Vector3 sp = cam.WorldToScreenPoint(_target.transform.position + Vector3.up * (_top + L.DmgTallyHeight));
                if (sp.z <= 0f) a = 0f;
                else
                {
                    float sf = _canvas != null && _canvas.scaleFactor > 1e-3f ? _canvas.scaleFactor : 1f;
                    _root.position = new Vector3(sp.x + L.DmgTallyOffset.x * sf, sp.y + L.DmgTallyOffset.y * sf, 0f);
                }
            }
            _group.alpha = a;
            _root.localScale = Vector3.one * ScaleAt(now - _popAt, L.DmgTallyPop);
            _text.text = string.Format(string.IsNullOrEmpty(L.DmgTallyFormat) ? "{0}" : L.DmgTallyFormat, Mathf.RoundToInt(_shown));
            _text.color = ColorFor(L, _sum, _killed && _shown >= _sum - 0.5f);
            if (a <= 0f && now - _lastHit > L.DmgTallyHold + L.DmgTallyFade + 0.1f) { _target = null; _hits = 0; }
        }

        // ---- test hooks ----
        internal void HitForTest(Combatant c, float dmg, bool killed, float now) => Hit(c, dmg, killed, now);
        internal void ResetForTest() { _target = null; _sum = _shown = 0f; _hits = 0; _killed = false; _lastHit = -99f; if (_group != null) _group.alpha = 0f; }
        internal static DamageTally EnsureForTest()
        {
            if (Instance == null) new GameObject("DamageTally").AddComponent<DamageTally>();
            return Instance;
        }
    }
}
