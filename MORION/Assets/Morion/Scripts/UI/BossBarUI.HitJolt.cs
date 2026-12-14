using UnityEngine;
using UnityEngine.UI;

namespace Morion
{
    // UI_BOSSHITJOLT: each time the boss is hurt its bar gives a short jolt, a few pixels for a light blow and a
    // hard shake for a big one, while the chunk of the bar just lost flashes white and fades into the pale trail.
    // Heals and a bar that was away for a while do not jolt. Presentation only. Numbers: LookProfile.BossHitJolt*.
    public partial class BossBarUI
    {
        Image _bhChunk;
        float _bhPrev = -1f, _bhAge = 99f, _bhStrength, _bhFrom, _bhTo;
        int _bhFrame = -10;
        public int HitJolts { get; private set; }
        public float HitJoltStrength => _bhStrength;
        public Vector2 HitJoltOffset { get; private set; }
        public float HitChunkAlpha => _bhChunk != null && _bhChunk.enabled ? _bhChunk.color.a : 0f;

        // ---- pure rules ---------------------------------------------------------------------------------------
        // Strength 0..1 of a jolt for a drop from `prev` to `now` (0 below `minShare` or when it rose).
        public static float HitJoltStrengthFor(float prev, float now, float minShare, float fullShare, float minStrength)
        {
            float drop = prev - now;
            if (drop < Mathf.Max(1e-4f, minShare)) return 0f;
            float k = Mathf.Clamp01(drop / Mathf.Max(1e-3f, fullShare));
            return Mathf.Lerp(Mathf.Clamp01(minStrength), 1f, k);
        }

        // Shake offset (px) at `age` for strength `s`: a quick wobble that dies away, nothing once `seconds` is up.
        public static Vector2 HitJoltShakeAt(float age, float seconds, float s, float px, float hz)
        {
            float sec = Mathf.Max(0.05f, seconds);
            if (age < 0f || age >= sec || s <= 0f) return Vector2.zero;
            float env = 1f - age / sec; env *= env;
            float w = Mathf.PI * 2f * Mathf.Max(1f, hz) * age;
            return new Vector2(Mathf.Sin(w + 1.2f), 0.35f * Mathf.Sin(w * 1.7f + 0.4f)) * (px * s * env);
        }

        // ---- running ------------------------------------------------------------------------------------------
        void HitJoltBegin(float from, float to, float strength)
        {
            _bhAge = 0f; _bhStrength = strength;
            _bhFrom = Mathf.Clamp01(to); _bhTo = Mathf.Clamp01(from);
            HitJolts++;
        }

        void HitJoltSense(float frac)
        {
            var L = UiSkin.Look;
            bool fresh = Time.frameCount - _bhFrame > 2;   // the bar was away: start over, no jolt for what happened meanwhile
            _bhFrame = Time.frameCount;
            if (_bhPrev >= 0f && !fresh)
            {
                float s = HitJoltStrengthFor(_bhPrev, frac, L.BossHitJoltMinShare, L.BossHitJoltFullShare, L.BossHitJoltMinStrength);
                if (s > 0f) HitJoltBegin(_bhPrev, frac, s);
            }
            _bhPrev = frac;
        }

        // Self-tests: jolt as if the boss's bar had just dropped from `from` to `to` (0..1).
        internal void HitJoltForTest(float from, float to)
        {
            var L = UiSkin.Look;
            float s = HitJoltStrengthFor(from, to, L.BossHitJoltMinShare, L.BossHitJoltFullShare, L.BossHitJoltMinStrength);
            if (s > 0f) HitJoltBegin(from, to, s);
        }
        // Self-tests: feed the sensing a bar value as the next frame would.
        internal void HitJoltSenseForTest(float frac) { _bhFrame = Time.frameCount - 1; HitJoltSense(frac); }

        void BuildHitJolt()
        {
            if (_bhChunk != null || _fill == null) return;
            var go = new GameObject("HitChunk", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(_fill.transform.parent, false);
            go.transform.SetSiblingIndex(_fill.transform.GetSiblingIndex() + 1);
            _bhChunk = go.GetComponent<Image>();
            _bhChunk.raycastTarget = false; _bhChunk.enabled = false;
            if (_fill.sprite != null) { _bhChunk.sprite = _fill.sprite; _bhChunk.type = Image.Type.Sliced; }
            var rt = (RectTransform)go.transform;
            rt.pivot = new Vector2(0f, 0.5f);
        }

        partial void StepHitJolt(float frac)
        {
            var L = UiSkin.Look;
            if (_panel == null) return;
            var prt = (RectTransform)_panel.transform;
            if (!L.BossHitJoltEnabled) { _bhPrev = frac; _bhFrame = Time.frameCount; HitJoltOffset = Vector2.zero; if (_bhChunk != null) _bhChunk.enabled = false; return; }
            BuildHitJolt();
            HitJoltSense(frac);
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            _bhAge += dt;

            HitJoltOffset = HitJoltShakeAt(_bhAge, L.BossHitJoltSeconds, _bhStrength, L.BossHitJoltShake, L.BossHitJoltHz);
            prt.anchoredPosition += HitJoltOffset;   // StepShow set the resting place this frame

            if (_bhChunk == null) return;
            float cs = Mathf.Max(0.05f, L.BossHitJoltChunkSeconds);
            float a = _bhAge < cs ? 1f - _bhAge / cs : 0f;
            _bhChunk.enabled = a > 0.001f && _bhTo - _bhFrom > 0.001f;
            if (_bhChunk.enabled)
            {
                var c = L.BossHitJoltChunkColor; c.a *= a * a; _bhChunk.color = c;
                var rt = _bhChunk.rectTransform;
                rt.anchorMin = new Vector2(_bhFrom, 0f); rt.anchorMax = new Vector2(_bhTo, 1f);
                rt.offsetMin = rt.offsetMax = Vector2.zero;
            }
        }
    }
}
