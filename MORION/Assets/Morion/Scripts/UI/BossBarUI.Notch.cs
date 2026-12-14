using UnityEngine;
using UnityEngine.UI;
using Morion.Combat;

namespace Morion
{
    // UI_BOSSNOTCH: a small gold mark with a diamond on top stands on the boss bar at the share of HP where the
    // boss will enrage (CreatureMotionProfile.EnrageHpShare), so she can see the second wind coming. As the HP
    // nears it the mark pulses, harder the closer it gets; when the bar falls past it (or the boss enrages) it
    // bursts orange and settles into a dim mark. A boss healed back above it, and calm, gets the gold mark again.
    // Hidden when the boss cannot enrage. Presentation only. Numbers: LookProfile.BossNotch*.
    public partial class BossBarUI
    {
        RectTransform _bnLane, _bnMark;
        Image _bnLine, _bnGem;
        float _bnPopAge = 99f;
        internal float? NotchFracForTest;   // self-tests: the bar value the mark reacts to
        public bool NotchOn => _bnMark != null && _bnMark.gameObject.activeSelf;
        public float NotchShare { get; private set; }
        public bool NotchCrossed { get; private set; }
        public int NotchPops { get; private set; }
        public float NotchPulse { get; private set; }
        public float NotchScaleShown => _bnMark != null ? _bnMark.localScale.y : 1f;

        // ---- pure rules ---------------------------------------------------------------------------------------
        // How close the bar `frac` is to the mark at `share`: 0 beyond `near` above it (or once past), rising to 1 at it.
        public static float NotchNear(float frac, float share, float near)
        {
            if (frac <= share || near <= 0f) return 0f;
            float d = frac - share;
            return d >= near ? 0f : 1f - d / near;
        }

        // The burst's scale `age` seconds after crossing: from `pop` back to 1, eased; 1 once `seconds` is up.
        public static float NotchPopScaleAt(float age, float seconds, float pop)
        {
            float s = Mathf.Max(0.05f, seconds);
            if (age < 0f || age >= s) return 1f;
            float k = age / s;
            float e = 1f - (1f - k) * (1f - k) * (1f - k);
            return Mathf.Lerp(Mathf.Max(1f, pop), 1f, e);
        }

        // ---- running ------------------------------------------------------------------------------------------
        void BuildNotch()
        {
            if (_bnLane != null || _fill == null) return;
            var L = UiSkin.Look;
            var lane = new GameObject("NotchLane", typeof(RectTransform));
            lane.transform.SetParent(_fill.transform.parent, false);
            _bnLane = (RectTransform)lane.transform;
            var frt = _fill.rectTransform;
            _bnLane.anchorMin = Vector2.zero; _bnLane.anchorMax = Vector2.one; _bnLane.pivot = new Vector2(0.5f, 0.5f);
            _bnLane.offsetMin = frt.offsetMin; _bnLane.offsetMax = frt.offsetMax;   // the same span the fill runs over

            var mark = new GameObject("EnrageNotch", typeof(RectTransform));
            mark.transform.SetParent(_bnLane, false);
            _bnMark = (RectTransform)mark.transform;
            _bnMark.anchorMin = new Vector2(0.5f, 0f); _bnMark.anchorMax = new Vector2(0.5f, 1f); _bnMark.pivot = new Vector2(0.5f, 0.5f);
            _bnMark.sizeDelta = new Vector2(0f, 0f); _bnMark.anchoredPosition = Vector2.zero;

            var line = new GameObject("Line", typeof(RectTransform), typeof(Image));
            line.transform.SetParent(_bnMark, false);
            _bnLine = line.GetComponent<Image>(); _bnLine.raycastTarget = false;
            var lrt = (RectTransform)line.transform;
            float over = Mathf.Max(0f, L.BossNotchOver);
            lrt.anchorMin = new Vector2(0.5f, 0f); lrt.anchorMax = new Vector2(0.5f, 1f); lrt.pivot = new Vector2(0.5f, 0.5f);
            lrt.offsetMin = new Vector2(-Mathf.Max(1f, L.BossNotchWidth) * 0.5f, -over); lrt.offsetMax = new Vector2(Mathf.Max(1f, L.BossNotchWidth) * 0.5f, over);

            var gem = new GameObject("Gem", typeof(RectTransform), typeof(Image));
            gem.transform.SetParent(_bnMark, false);
            _bnGem = gem.GetComponent<Image>(); _bnGem.raycastTarget = false;
            if (UiSkin.On) { _bnGem.sprite = UiSkin.Rounded(2f, 0f, true, 0.3f); _bnGem.type = Image.Type.Sliced; }
            var grt = (RectTransform)gem.transform;
            float g = Mathf.Max(3f, L.BossNotchGem);
            grt.anchorMin = grt.anchorMax = new Vector2(0.5f, 1f); grt.pivot = new Vector2(0.5f, 0.5f);
            grt.sizeDelta = new Vector2(g, g); grt.anchoredPosition = new Vector2(0f, over + g * 0.35f);
            grt.localRotation = Quaternion.Euler(0f, 0f, 45f);
        }

        partial void StepNotch(float frac)
        {
            if (_boss == null || _fill == null) return;
            var L = UiSkin.Look;
            var M = _boss.Motion;
            bool on = L.BossNotchEnabled && M != null && M.EnrageEnabled && M.EnrageHpShare > 0f && M.EnrageHpShare < 1f;
            if (!on) { if (_bnMark != null && _bnMark.gameObject.activeSelf) _bnMark.gameObject.SetActive(false); return; }
            BuildNotch();
            if (_bnMark == null) return;
            if (!_bnMark.gameObject.activeSelf) _bnMark.gameObject.SetActive(true);
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            float share = Mathf.Clamp01(M.EnrageHpShare);
            NotchShare = share;
            _bnMark.anchorMin = new Vector2(share, 0f); _bnMark.anchorMax = new Vector2(share, 1f);

            float f = NotchFracForTest ?? frac;
            bool crossed = f <= share || _boss.Enraged;
            if (crossed && !NotchCrossed) { _bnPopAge = 0f; NotchPops++; }
            NotchCrossed = crossed;
            _bnPopAge += dt;

            float near = crossed ? 0f : NotchNear(f, share, L.BossNotchNear);
            float wave = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * Mathf.Max(0.1f, L.BossNotchPulseHz) * Mathf.PI * 2f);
            NotchPulse = near * wave;
            float scale = crossed ? NotchPopScaleAt(_bnPopAge, L.BossNotchPopSeconds, L.BossNotchPopScale)
                                  : 1f + (Mathf.Max(1f, L.BossNotchPulseScale) - 1f) * NotchPulse;
            _bnMark.localScale = new Vector3(scale, scale, 1f);

            Color c;
            if (!crossed) c = Color.Lerp(L.BossNotchColor, Color.white, 0.45f * NotchPulse);
            else
            {
                float k = Mathf.Clamp01(_bnPopAge / Mathf.Max(0.05f, L.BossNotchPopSeconds));
                c = Color.Lerp(L.BossNotchCrossColor, L.BossNotchCrossedColor, k * k);
            }
            _bnLine.color = c; _bnGem.color = c;
        }
    }
}
