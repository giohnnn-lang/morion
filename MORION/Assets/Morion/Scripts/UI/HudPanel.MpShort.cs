using UnityEngine;
using UnityEngine.UI;
using Morion.Data;

namespace Morion
{
    // UI_MPSHORT: when a skill is turned down for want of mana, the MP bar on the status card tells her why at a
    // glance: the bar gives a quick sideways shake, the part of the bar she is still missing for that skill (from
    // her mana now up to its cost) blinks as a pale ghost segment, and the MP numbers flush red for a moment. Then
    // all of it settles. A second try restarts it. Presentation only, unscaled time.
    // Numbers: LookProfile.MpShort*.
    public partial class HudPanel
    {
        Image _msGhost;
        Vector2 _msRest;
        bool _msHooked, _msRestKnown;
        float _msAge = 99f, _msHave, _msNeed, _msMax = 1f;
        int _msFrame = -1;
        public int MpShorts { get; private set; }
        public float MpShortShakeNow { get; private set; }
        public float MpShortGhostFrom { get; private set; }
        public float MpShortGhostTo { get; private set; }
        public float MpShortGhostAlpha => _msGhost != null && _msGhost.enabled ? _msGhost.color.a : 0f;
        public float MpShortTextRed { get; private set; }

        // ---- pure rules ----
        // The sideways shake (px) at age t: swings both ways at `hz`, dying away to nothing by `seconds`.
        public static float MpShortShake(float t, float seconds, float px, float hz)
        {
            float s = Mathf.Max(0.05f, seconds);
            if (t <= 0f || t >= s) return 0f;
            float k = 1f - t / s;
            return Mathf.Sin(t * Mathf.Max(0.1f, hz) * Mathf.PI * 2f) * Mathf.Max(0f, px) * k * k;
        }

        // The ghost's strength at age t: `blinks` soft on-off pulses over `seconds`, 0 at both ends.
        public static float MpShortBlink(float t, float seconds, int blinks)
        {
            float s = Mathf.Max(0.05f, seconds);
            if (t <= 0f || t >= s) return 0f;
            float u = t / s * Mathf.Max(1, blinks);
            return Mathf.Sin((u - Mathf.Floor(u)) * Mathf.PI);
        }

        // The missing part of the bar for a cost: from what she has to what it needs, as shares of her max (0..1).
        public static Vector2 MpShortSpan(float have, float need, float max)
        {
            float m = Mathf.Max(1e-3f, max);
            float a = Mathf.Clamp01(have / m), b = Mathf.Clamp01(need / m);
            return b > a ? new Vector2(a, b) : new Vector2(a, a);
        }

        void OnManaShort(SkillCaster who, float have, float need)
        {
            if (this == null) { SkillCaster.ManaShort -= OnManaShort; return; }
            NoteMpShort(have, need);
        }

        void NoteMpShort(float have, float need)
        {
            if (!Look.MpShortEnabled) return;
            _msHave = Mathf.Max(0f, have); _msNeed = Mathf.Max(0f, need);
            _msAge = 0f;
            MpShorts++;
        }

        void BuildMpShort()
        {
            if (_msGhost != null || _mpArea == null || _mpFill == null) return;
            var go = new GameObject("MpShortGhost", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(_mpArea, false);
            go.transform.SetSiblingIndex(_mpFill.transform.GetSiblingIndex() + 1);   // over the fill, under the numbers
            _msGhost = go.GetComponent<Image>();
            float r = Mathf.Max(3f, _mpArea.rect.height * 0.5f);
            _msGhost.sprite = UiSkin.Rounded(r, 0f, true, 0.3f); _msGhost.type = Image.Type.Sliced; _msGhost.raycastTarget = false; _msGhost.enabled = false;
            var rt = (RectTransform)go.transform;
            rt.pivot = new Vector2(0f, 0.5f); rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        // Called from Show after the MP numbers are written: maxMp keeps the ghost in step with her max.
        partial void StepMpShort(float maxMp, float dt)
        {
            var L = Look;
            if (!_msHooked) { SkillCaster.ManaShort += OnManaShort; _msHooked = true; }
            if (_mpArea == null) return;
            if (!_msRestKnown) { _msRest = _mpArea.anchoredPosition; _msRestKnown = true; }
            if (_msFrame == Time.frameCount) dt = 0f;   // shown twice in one frame: age once
            _msFrame = Time.frameCount;
            _msMax = Mathf.Max(1e-3f, maxMp);
            float s = Mathf.Max(0.05f, L.MpShortSeconds);
            _msAge += dt;
            bool on = L.MpShortEnabled && _msAge < s;
            MpShortShakeNow = on ? MpShortShake(_msAge, s, L.MpShortShakePx, L.MpShortShakeHz) : 0f;
            _mpArea.anchoredPosition = _msRest + new Vector2(MpShortShakeNow, 0f);
            BuildMpShort();
            Vector2 span = MpShortSpan(_msHave, _msNeed, _msMax);
            MpShortGhostFrom = span.x; MpShortGhostTo = span.y;
            float b = on ? MpShortBlink(_msAge, s, L.MpShortBlinks) : 0f;
            if (_msGhost != null)
            {
                _msGhost.enabled = b > 0.001f && span.y - span.x > 0.002f;
                if (_msGhost.enabled)
                {
                    var c = L.MpShortNeedColor; c.a *= b; _msGhost.color = c;
                    var rt = _msGhost.rectTransform;
                    rt.anchorMin = new Vector2(span.x, 0f); rt.anchorMax = new Vector2(span.y, 1f);
                    rt.offsetMin = rt.offsetMax = Vector2.zero;
                }
            }
            float red = on ? Mathf.Clamp01(1f - _msAge / s) : 0f;
            MpShortTextRed = red;
            if (_mpText != null) _mpText.color = Color.Lerp(Color.white, L.MpShortTextColor, red);
        }

        // Self-tests: show a mana shortfall (have / need in MP) as if a skill had just been turned down.
        public void MpShortForTest(float have, float need) => NoteMpShort(have, need);
        public void MpShortClearForTest() { _msAge = 99f; }
        public Vector2 MpShortRestForTest => _msRest;
        public Vector2 MpShortPosForTest => _mpArea != null ? _mpArea.anchoredPosition : Vector2.zero;
    }
}
