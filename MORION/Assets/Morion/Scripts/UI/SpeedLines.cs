using UnityEngine;
using UnityEngine.UI;
using Morion.Combat;
using Morion.Data;
using Morion.Player;

namespace Morion
{
    // UI_SPEEDLINES: storybook focus lines. Thin pale wedges rush in from just past the screen's edge toward the
    // middle and flicker as they are dealt out afresh many times a second, so the eye is pulled to the heroine at the
    // big moments: while her ultimate gathers they grow and close in, warm-tinted, as the gather builds; the moment it
    // is let go they burst full and fade; a critical blow that finishes a creature gives a short lighter burst; the
    // boss's fall a long full one. Real time (slow motion and hit stop don't stretch them). Under the HUD; hidden
    // while a menu is open. Watches UltimateStrike and Combatant.AnyDamaged; changes nothing. Tunables:
    // LookProfile.Speed*.
    public class SpeedLines : MonoBehaviour
    {
        public static SpeedLines Instance { get; private set; }

        // read-outs for the self-test
        public int Bursts { get; private set; }
        public float StrengthNow { get; private set; }
        public int LinesNow => _g != null ? _g.LinesBuilt : 0;

        Canvas _canvas;
        SpeedLineGraphic _g;
        float _burstT = -1f, _burstAt, _burstPeak, _burstOut;
        float _lastRelease = float.NaN;
        float _flick;
        int _seed = 1;
        [System.NonSerialized] internal float? GatherForTest;   // self-tests: pretend the ultimate is this far through its gather

        static LookProfile Look => UiSkin.Look;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance == null) new GameObject("SpeedLines").AddComponent<SpeedLines>();
            else Instance.ResetForTest();
            Combatant.AnyDamaged -= OnAnyDamaged; Combatant.AnyDamaged += OnAnyDamaged;
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            _canvas = gameObject.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = -8;   // over the world, under the bars, bubbles and HUD
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 1f;
            var go = new GameObject("Lines", typeof(RectTransform));
            go.transform.SetParent(transform, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            _g = go.AddComponent<SpeedLineGraphic>();
            _g.raycastTarget = false;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        static void OnAnyDamaged(Combatant who, float dmg, bool crit, bool killed)
        {
            var self = Instance;
            if (self == null || who == null || who.IsPlayer || !killed) return;
            var L = Look;
            bool boss = who.GetComponent<BossPulse>() != null;
            if (boss && L.SpeedOnBossKill) self.Burst(L.SpeedBossKillStrength, L.SpeedBossBurstOut);
            else if (crit && L.SpeedOnCritKill) self.Burst(L.SpeedCritKillStrength, L.SpeedBurstOut);
        }

        // ---- pure rules ----
        // A burst's strength (0..1 of its peak) `t` real seconds in: up over `inS`, held `holdS`, eased out over `outS`.
        public static float SpeedBurst(float t, float inS, float holdS, float outS)
        {
            if (t < 0f) return 0f;
            float a = Mathf.Max(0.001f, inS), h = Mathf.Max(0f, holdS), o = Mathf.Max(0.01f, outS);
            if (t < a) return t / a;
            if (t < a + h) return 1f;
            float k = (t - a - h) / o;
            if (k >= 1f) return 0f;
            return (1f - k) * (1f - k);
        }

        // The gather's strength: eased up with the gather's share, up to `max`; none when not gathering.
        public static float SpeedGather(bool gathering, float share, float max)
            => gathering ? Mathf.Clamp01(max) * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(share)) : 0f;

        // How far in the tips reach for a strength: from `relaxed` (faint) to `tight` (full).
        public static float SpeedInner(float strength, float relaxed, float tight) => Mathf.Lerp(relaxed, tight, Mathf.Clamp01(strength));

        // A number 0..1 that is the same for the same (i, seed, salt) and scattered otherwise.
        public static float SpeedHash(int i, int seed, int salt)
        {
            unchecked
            {
                uint h = (uint)(i * 73856093) ^ (uint)(seed * 19349663) ^ (uint)(salt * 83492791);
                h ^= h >> 13; h *= 0x5bd1e995u; h ^= h >> 15; h *= 0x27d4eb2du; h ^= h >> 16;
                return (h & 0xFFFFFF) / 16777216f;
            }
        }

        // Line `i` of `n` in deal `seed`: its angle (rad; its even place round the circle, strayed by up to half of
        // `jitter` of a gap either way), how far in its tip reaches (at least `inner`, up to `spread` more), its width
        // (share, `thin`..1) and its alpha (share, 0.45..1).
        public static void SpeedLineShape(int i, int n, int seed, float inner, float spread, float jitter, float thin,
            out float angle, out float tip, out float width, out float alpha)
        {
            n = Mathf.Max(1, n);
            float off = (SpeedHash(i, seed, 1) - 0.5f) * Mathf.Clamp01(jitter);
            angle = (i + 0.5f + off) / n * Mathf.PI * 2f;
            tip = Mathf.Max(0f, inner) + Mathf.Max(0f, spread) * SpeedHash(i, seed, 2);
            width = Mathf.Lerp(Mathf.Clamp01(thin), 1f, SpeedHash(i, seed, 3));
            alpha = Mathf.Lerp(0.45f, 1f, SpeedHash(i, seed, 4));
        }

        // Where a line at `angle` sits `r` of the way out (1 = the ellipse through the screen's edge midpoints, so the
        // corners are at about 1.41), in px from the middle.
        public static Vector2 SpeedLinePoint(float angle, float r, float halfW, float halfH)
            => new Vector2(Mathf.Cos(angle) * halfW * r, Mathf.Sin(angle) * halfH * r);

        // ---- bursts ----
        public void Burst(float strength, float outSeconds)
        {
            if (!Look.SpeedLinesEnabled || strength <= 0f) return;
            // a new burst takes over unless the one running is stronger right now
            float now = _burstT >= 0f ? _burstPeak * SpeedBurst(_burstT, Look.SpeedBurstIn, Look.SpeedBurstHold, _burstOut) : 0f;
            if (now > strength) return;
            _burstT = 0f; _burstAt = Time.realtimeSinceStartup; _burstPeak = Mathf.Clamp01(strength); _burstOut = Mathf.Max(0.05f, outSeconds);
            Bursts++;
        }

        void Update()
        {
            var L = Look;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            var u = UltimateStrike.Instance;
            // the ultimate let go: a full burst
            if (u != null)
            {
                float rel = u.LastReleaseRealtime;
                if (float.IsNaN(_lastRelease)) _lastRelease = rel;
                else if (rel != _lastRelease) { _lastRelease = rel; if (L.SpeedOnUltRelease) Burst(L.SpeedReleaseStrength, L.SpeedBurstOut); }
            }
            bool gathering = GatherForTest.HasValue || (u != null && u.Now == UltimateStrike.Phase.Gather);
            float share = GatherForTest ?? (u != null ? u.GatherShare : 0f);
            float gather = L.SpeedOnUltGather ? SpeedGather(gathering, share, L.SpeedGatherMax) : 0f;
            float burst = 0f;
            if (_burstT >= 0f)
            {
                _burstT = Time.realtimeSinceStartup - _burstAt;
                burst = _burstPeak * SpeedBurst(_burstT, L.SpeedBurstIn, L.SpeedBurstHold, _burstOut);
                if (_burstT > L.SpeedBurstIn + L.SpeedBurstHold + _burstOut) _burstT = -1f;
            }
            float s = L.SpeedLinesEnabled && !MenuState.AnyOpen ? Mathf.Max(gather, burst) : 0f;
            bool ultLook = gather > 0f || (u != null && Time.realtimeSinceStartup - u.LastReleaseRealtime < 1f);
            if (s <= 0f && StrengthNow <= 0f) return;
            StrengthNow = s;
            _flick -= dt;
            if (_flick <= 0f) { _flick = 1f / Mathf.Max(1f, L.SpeedFlickerHz); _seed++; }
            _g.Count = Mathf.Clamp(L.SpeedLineCount, 0, 256);
            _g.Seed = _seed;
            _g.Inner = SpeedInner(s, L.SpeedInnerRelaxed, L.SpeedInnerTight);
            _g.Spread = L.SpeedInnerSpread; _g.Jitter = L.SpeedLineJitter;
            _g.Width = L.SpeedLineWidth; _g.ThinShare = L.SpeedLineThinShare;
            _g.Tint = ultLook ? L.SpeedUltTint : L.SpeedLineColor;
            _g.Strength = s;
            _g.SetVerticesDirty();
        }

        internal void ResetForTest()
        {
            GatherForTest = null; _burstT = -1f; StrengthNow = 0f;
            if (_g != null) { _g.Strength = 0f; _g.SetVerticesDirty(); }
        }
        internal static void DamageHookForTest(Combatant who, bool crit, bool killed) => OnAnyDamaged(who, 10f, crit, killed);
    }
}
