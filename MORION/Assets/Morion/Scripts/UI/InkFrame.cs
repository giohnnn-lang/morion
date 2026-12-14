using UnityEngine;
using UnityEngine.UI;
using Morion.Combat;
using Morion.Data;
using Morion.Player;

namespace Morion
{
    // UI_INKFRAME: a storybook impact panel. At the biggest blows (her ultimate let go, the boss's fall, and if switched
    // on a critical blow that finishes a creature) the screen flashes for a blink to a paper wash with an ink burst
    // around the hit and a bright disc on it, then fades: the comic-book frame that sells a huge hit. Real time (hit stop
    // and slow motion don't stretch it), never two closer than InkMinGap so it can't strobe, hidden while a menu is open.
    // Watches UltimateStrike and Combatant.AnyDamaged; changes nothing. Tunables: LookProfile.Ink*.
    public class InkFrame : MonoBehaviour
    {
        public static InkFrame Instance { get; private set; }

        public int Frames { get; private set; }
        public float StrengthNow { get; private set; }
        public int SpikesNow => _g != null ? _g.SpikesBuilt : 0;
        public bool WashNow => _g != null && _g.WashBuilt;

        Canvas _canvas;
        InkFrameGraphic _g;
        float _at = -1f, _peak, _lastAt = -100f;
        float _lastRelease = float.NaN;
        int _seed = 1;

        static LookProfile Look => UiSkin.Look;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance == null) new GameObject("InkFrame").AddComponent<InkFrame>();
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
            _canvas.sortingOrder = -9;   // over the world, under the speed lines, bars, bubbles and HUD
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 1f;
            var go = new GameObject("Panel", typeof(RectTransform));
            go.transform.SetParent(transform, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            _g = go.AddComponent<InkFrameGraphic>();
            _g.raycastTarget = false;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        static void OnAnyDamaged(Combatant who, float dmg, bool crit, bool killed)
        {
            var self = Instance;
            if (self == null || who == null || who.IsPlayer || !killed) return;
            var L = Look;
            bool boss = who.GetComponent<BossPulse>() != null;
            Vector3 at = who.transform.position + Vector3.up * 0.6f;
            if (boss && L.InkOnBossKill) self.Fire(at, L.InkBossKillStrength);
            else if (!boss && crit && L.InkOnCritKill) self.Fire(at, L.InkCritKillStrength);
        }

        // ---- pure rules ----
        // The panel's strength (share of its peak) `t` real s in: full for `hold`, then fading out over `outS`.
        public static float InkAlpha(float t, float hold, float outS)
        {
            if (t < 0f) return 0f;
            float h = Mathf.Max(0f, hold), o = Mathf.Max(0.01f, outS);
            if (t < h) return 1f;
            float k = (t - h) / o;
            return k >= 1f ? 0f : (1f - k) * (1f - k);
        }
        // Whether a new panel may show at `now` after the last at `last`.
        public static bool InkAllowed(float now, float last, float minGap) => now - last >= Mathf.Max(0f, minGap);
        // Spike `i` of `n` in burst `seed`: its angle (rad, its even place strayed a little), where it starts and ends
        // (px; the length a 0.45..1 share of `length`) and its half width at the root (px, 0.5..1 of half `width`).
        public static void InkSpike(int i, int n, int seed, float start, float length, float width,
            out float angle, out float r0, out float r1, out float half)
        {
            n = Mathf.Max(1, n);
            float off = (SpeedLines.SpeedHash(i, seed, 11) - 0.5f) * 0.7f;
            angle = (i + 0.5f + off) / n * Mathf.PI * 2f;
            r0 = Mathf.Max(0f, start) * Mathf.Lerp(0.8f, 1.2f, SpeedLines.SpeedHash(i, seed, 12));
            r1 = r0 + Mathf.Max(0f, length) * Mathf.Lerp(0.45f, 1f, SpeedLines.SpeedHash(i, seed, 13));
            half = Mathf.Max(0.5f, width) * 0.5f * Mathf.Lerp(0.5f, 1f, SpeedLines.SpeedHash(i, seed, 14));
        }
        // Where the burst sits on a `w` x `h` screen for a hit at screen point `p` (px from the bottom left): px from the
        // middle, held inside the screen; a point behind the camera falls back to the middle.
        public static Vector2 InkCenter(Vector3 p, float w, float h)
        {
            if (p.z <= 0f || w <= 0f || h <= 0f) return Vector2.zero;
            return new Vector2(Mathf.Clamp(p.x, 0f, w) - w * 0.5f, Mathf.Clamp(p.y, 0f, h) - h * 0.5f);
        }

        // ---- firing ----
        public bool Fire(Vector3 world, float strength)
        {
            var L = Look;
            float now = Time.realtimeSinceStartup;
            if (!L.InkFrameEnabled || strength <= 0f || !InkAllowed(now, _lastAt, L.InkMinGap)) return false;
            var cam = UnityEngine.Camera.main;
            Vector2 c = Vector2.zero;
            if (cam != null && Screen.width >= 16 && Screen.height >= 16)
            {
                Vector2 px = InkCenter(cam.WorldToScreenPoint(world), Screen.width, Screen.height);
                float scale = _canvas != null && _canvas.scaleFactor > 1e-4f ? 1f / _canvas.scaleFactor : 1f;
                c = px * scale;
            }
            _g.Center = c;
            _seed++;
            _at = now; _lastAt = now; _peak = Mathf.Clamp01(strength);
            Frames++;
            return true;
        }

        void Update()
        {
            var L = Look;
            var u = UltimateStrike.Instance;
            if (u != null)
            {
                float rel = u.LastReleaseRealtime;
                if (float.IsNaN(_lastRelease)) _lastRelease = rel;
                else if (rel != _lastRelease) { _lastRelease = rel; if (L.InkOnUltRelease) Fire(u.Center + Vector3.up * 0.8f, L.InkReleaseStrength); }
            }
            float s = 0f;
            if (_at >= 0f)
            {
                float t = Time.realtimeSinceStartup - _at;
                s = _peak * InkAlpha(t, L.InkHold, L.InkOut);
                if (t > L.InkHold + L.InkOut) _at = -1f;
            }
            if (!L.InkFrameEnabled || MenuState.AnyOpen) s = 0f;
            if (s <= 0f && StrengthNow <= 0f) return;
            StrengthNow = s;
            _g.Spikes = Mathf.Clamp(L.InkSpikes, 0, 128);
            _g.Seed = _seed;
            _g.Start = L.InkSpikeStart; _g.Length = L.InkSpikeLength; _g.Width = L.InkSpikeWidth; _g.Core = L.InkCoreRadius;
            _g.Wash = L.InkWash; _g.Ink = L.InkColor; _g.CoreColor = L.InkCoreColor;
            _g.Strength = s;
            _g.SetVerticesDirty();
        }

        internal void ResetForTest()
        {
            _at = -1f; StrengthNow = 0f; _lastAt = -100f;
            if (_g != null) { _g.Strength = 0f; _g.SetVerticesDirty(); }
        }
        internal static void DamageHookForTest(Combatant who, bool crit, bool killed) => OnAnyDamaged(who, 10f, crit, killed);
    }
}
