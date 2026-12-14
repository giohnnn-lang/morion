using UnityEngine;
using UnityEngine.UI;
using Morion.Data;

namespace Morion
{
    // UI_HEALGLOW: when she gets HP back (a potion, a healing skill, a rest), the part of the HP bar she regained
    // lights up as a soft green band over the fill, a green glow rises round the bar and the fill brightens for a
    // moment, then all of it fades. Heals close together widen the same band. Slow trickles below a small share
    // stay quiet. Presentation only. Numbers: LookProfile.HealGlow*.
    public partial class HudPanel
    {
        Image _hgBand, _hgGlow;
        float _hgPrev = -1f, _hgFrom, _hgTo, _hgAge = 99f, _hgLast = -99f;
        int _hgFrame = -1;
        public int HealGlows { get; private set; }
        public float HealBandFrom => _hgFrom;
        public float HealBandTo => _hgTo;
        public float HealBandAlpha => _hgBand != null && _hgBand.enabled ? _hgBand.color.a : 0f;
        public float HealGlowAlpha => _hgGlow != null && _hgGlow.enabled ? _hgGlow.color.a : 0f;

        // ---- pure rules ---------------------------------------------------------------------------------------
        // How much of the bar a step from `prev` to `now` healed (0 if less than `minGain`, or if it fell).
        public static float HealGain(float prev, float now, float minGain)
        {
            float g = now - prev;
            return g >= Mathf.Max(1e-4f, minGain) ? g : 0f;
        }

        public static bool HealJoins(float sinceLast, float join) => sinceLast <= Mathf.Max(0f, join);

        // Strength 0..1 at `age`: quick rise, hold for `hold` of the time, smooth fade, gone at `seconds`.
        public static float HealFade(float age, float seconds, float hold)
        {
            float s = Mathf.Max(0.1f, seconds);
            if (age < 0f || age >= s) return 0f;
            if (age < 0.06f) return age / 0.06f;
            float h = s * Mathf.Clamp(hold, 0.05f, 0.95f);
            if (age < h) return 1f;
            float k = (age - h) / (s - h);
            return 1f - k * k * (3f - 2f * k);
        }

        // ---- running ------------------------------------------------------------------------------------------
        void NoteHeal(float from, float to)
        {
            var L = Look;
            float now = Time.unscaledTime;
            if (HealJoins(now - _hgLast, L.HealGlowJoin) && _hgAge < L.HealGlowSeconds) { _hgFrom = Mathf.Min(_hgFrom, from); _hgTo = Mathf.Max(_hgTo, to); }
            else { _hgFrom = from; _hgTo = to; }
            _hgLast = now; _hgAge = 0f;
            HealGlows++;
        }

        // Self-tests: show a heal of the bar from `from` to `to` (0..1) as if HP had just risen.
        public void HealGlowForTest(float from, float to) { NoteHeal(Mathf.Clamp01(from), Mathf.Clamp01(to)); }

        void BuildHealGlow()
        {
            if (_hgBand != null || _hpArea == null || _hpFill == null) return;
            var bgo = new GameObject("HpHealBand", typeof(RectTransform), typeof(Image));
            bgo.transform.SetParent(_hpArea, false);
            bgo.transform.SetSiblingIndex(_hpFill.transform.GetSiblingIndex() + 1);   // over the fill, under the numbers
            _hgBand = bgo.GetComponent<Image>();
            float r = Mathf.Max(3f, _hpArea.rect.height * 0.5f);
            _hgBand.sprite = UiSkin.Rounded(r, 0f, true, 0.3f); _hgBand.type = Image.Type.Sliced; _hgBand.raycastTarget = false; _hgBand.enabled = false;
            var brt = (RectTransform)bgo.transform;
            brt.pivot = new Vector2(0f, 0.5f); brt.offsetMin = brt.offsetMax = Vector2.zero;

            var ggo = new GameObject("HpHealGlow", typeof(RectTransform), typeof(Image));
            ggo.transform.SetParent(_hpArea.parent, false);
            ggo.transform.SetSiblingIndex(_hpArea.GetSiblingIndex());   // behind the bar
            _hgGlow = ggo.GetComponent<Image>();
            _hgGlow.sprite = UiSkin.Rounded(r + 3f, 0f, true, 0.5f); _hgGlow.type = Image.Type.Sliced; _hgGlow.raycastTarget = false; _hgGlow.enabled = false;
        }

        partial void StepHealGlow(float hpFrac, float dt, bool first)
        {
            var L = Look;
            if (_hgFrame == Time.frameCount) dt = 0f;   // shown twice in one frame (an extra refresh): age once
            _hgFrame = Time.frameCount;
            if (!L.HealGlowEnabled) { if (_hgBand != null) { _hgBand.enabled = false; _hgGlow.enabled = false; } _hgPrev = hpFrac; return; }
            BuildHealGlow();
            if (first || _hgPrev < 0f) _hgPrev = hpFrac;
            else
            {
                float g = HealGain(_hgPrev, hpFrac, L.HealGlowMinGain);
                if (g > 0f) NoteHeal(_hgPrev, hpFrac);
                _hgPrev = hpFrac;
            }
            if (_hgBand == null) return;

            _hgAge += dt;
            float f = HealFade(_hgAge, L.HealGlowSeconds, L.HealGlowHold);
            float to = Mathf.Min(_hgTo, Mathf.Max(hpFrac, HpShown));   // a hit meanwhile cuts the band back
            float from = Mathf.Min(_hgFrom, to);
            _hgBand.enabled = f > 0.001f && to - from > 0.002f;
            if (_hgBand.enabled)
            {
                var c = L.HealBandColor; c.a *= f; _hgBand.color = c;
                var rt = _hgBand.rectTransform;
                rt.anchorMin = new Vector2(Mathf.Clamp01(from), 0f); rt.anchorMax = new Vector2(Mathf.Clamp01(to), 1f);
                rt.offsetMin = rt.offsetMax = Vector2.zero;
            }
            _hgGlow.enabled = f > 0.001f;
            if (_hgGlow.enabled)
            {
                var c = L.HealGlowColor; c.a *= f; _hgGlow.color = c;
                var grt = _hgGlow.rectTransform;
                grt.anchorMin = _hpArea.anchorMin; grt.anchorMax = _hpArea.anchorMax; grt.pivot = _hpArea.pivot;
                float pad = Mathf.Max(0f, L.HealGlowPad);
                grt.anchoredPosition = _hpArea.anchoredPosition + new Vector2(-pad, pad);
                grt.sizeDelta = _hpArea.sizeDelta + new Vector2(pad * 2f, pad * 2f);
            }
            if (_hpFill != null && f > 0f) _hpFill.color = Color.Lerp(_hpFill.color, Color.white, Mathf.Clamp01(L.HealGlowBrighten) * f);
        }
    }
}
