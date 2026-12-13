using UnityEngine;
using UnityEngine.UI;
using Morion.Data;

namespace Morion
{
    // UI_XPGAIN: when she earns XP, a small "+N XP" rises from the end of the XP bar and fades; gains close
    // together add up in the same label. The bar's leading edge flashes and the bar brightens for a moment.
    // Numbers: LookProfile.XpGain*.
    public partial class HudPanel
    {
        Text _xgLabel;
        Image _xgEdge;
        int _xgLv = -1, _xgXp, _xgSum, _xgFrame = -1;
        float _xgAge = 99f, _xgLast = -99f, _xgFlash = 99f;
        public int XpGainShown => _xgSum;
        public float XpGainAlpha => _xgLabel != null && _xgLabel.enabled ? _xgLabel.color.a : 0f;
        public string XpGainText => _xgLabel != null ? _xgLabel.text : "";
        public float XpEdgeAlpha => _xgEdge != null && _xgEdge.enabled ? _xgEdge.color.a : 0f;
        public int XpGains { get; private set; }

        // ---- pure rules ---------------------------------------------------------------------------------------
        // XP earned going from (oldLv, oldXp) to (newLv, newXp), counting the levels in between; 0 if it went down.
        public static int XpGained(int oldLv, int oldXp, int newLv, int newXp)
        {
            if (newLv < oldLv || (newLv == oldLv && newXp <= oldXp)) return 0;
            if (newLv == oldLv) return newXp - oldXp;
            int sum = Mathf.Max(0, Morion.Core.LevelCurve.XPToNext(oldLv) - oldXp);
            for (int l = oldLv + 1; l < newLv && l < oldLv + 50; l++) sum += Morion.Core.LevelCurve.XPToNext(l);
            return sum + Mathf.Max(0, newXp);
        }

        public static bool XpJoins(float sinceLast, float join) => sinceLast <= Mathf.Max(0f, join);

        public static float XpLabelAlpha(float age, float seconds)
        {
            float s = Mathf.Max(0.1f, seconds);
            if (age < 0f || age >= s) return 0f;
            float fadeFrom = s * 0.6f;
            return age < 0.08f ? age / 0.08f : (age < fadeFrom ? 1f : 1f - (age - fadeFrom) / (s - fadeFrom));
        }

        public static float XpLabelRise(float age, float seconds, float px)
        {
            float k = Mathf.Clamp01(age / Mathf.Max(0.1f, seconds));
            return px * (1f - (1f - k) * (1f - k));
        }

        // ---- running ------------------------------------------------------------------------------------------
        public void XpGainForTest(int amount) { NoteXpGain(amount); }

        void NoteXpGain(int amount)
        {
            if (amount <= 0) return;
            var L = Look;
            float now = Time.unscaledTime;
            if (XpJoins(now - _xgLast, L.XpGainJoin) && _xgAge < L.XpGainSeconds) _xgSum += amount; else _xgSum = amount;
            _xgLast = now; _xgAge = 0f; _xgFlash = 0f;
            XpGains++;
        }

        void BuildXpGain()
        {
            if (_xgLabel != null || _xpArea == null) return;
            var L = Look;
            var font = _lv != null ? _lv.font : null;
            var lgo = new GameObject("XpGain", typeof(RectTransform), typeof(Text), typeof(Outline));
            lgo.transform.SetParent(Root, false);
            _xgLabel = lgo.GetComponent<Text>();
            _xgLabel.font = font; _xgLabel.fontSize = Mathf.Max(8, L.XpGainFontSize); _xgLabel.alignment = TextAnchor.LowerCenter;
            _xgLabel.raycastTarget = false; _xgLabel.horizontalOverflow = HorizontalWrapMode.Overflow; _xgLabel.enabled = false;
            var ol = lgo.GetComponent<Outline>(); ol.effectColor = new Color(0.25f, 0.13f, 0.05f, 0.85f); ol.effectDistance = new Vector2(1f, -1f);
            var rt = (RectTransform)lgo.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f); rt.pivot = new Vector2(0.5f, 0f); rt.sizeDelta = new Vector2(90f, 20f);

            var ego = new GameObject("XpEdge", typeof(RectTransform), typeof(Image));
            ego.transform.SetParent(_xpArea, false);
            _xgEdge = ego.GetComponent<Image>();
            _xgEdge.sprite = UiSkin.Rounded(4f, 0f, true, 0f); _xgEdge.type = Image.Type.Sliced; _xgEdge.raycastTarget = false; _xgEdge.enabled = false;
            var ert = (RectTransform)ego.transform;
            ert.anchorMin = new Vector2(0f, 0f); ert.anchorMax = new Vector2(0f, 1f); ert.pivot = new Vector2(0.5f, 0.5f);
        }

        partial void StepXpGain(Morion.Systems.GameState st, float dt, bool first)
        {
            var L = Look;
            if (_xgFrame == Time.frameCount) dt = 0f;   // shown twice in one frame (an extra refresh): age once
            _xgFrame = Time.frameCount;
            if (!L.XpGainEnabled || st == null) { if (_xgLabel != null) { _xgLabel.enabled = false; _xgEdge.enabled = false; } return; }
            BuildXpGain();
            if (first || _xgLv < 0) { _xgLv = st.Level; _xgXp = st.XP; }
            else if (st.Level != _xgLv || st.XP != _xgXp)
            {
                NoteXpGain(XpGained(_xgLv, _xgXp, st.Level, st.XP));
                _xgLv = st.Level; _xgXp = st.XP;
            }
            if (_xgLabel == null) return;

            // where the bar's fill ends, in the card's space
            float w = _xpArea.rect.width, frac = Mathf.Clamp01(XpShown);
            Vector2 barPos = _xpArea.anchoredPosition;
            float edgeX = barPos.x + w * frac;

            _xgAge += dt;
            float a = XpLabelAlpha(_xgAge, L.XpGainSeconds);
            _xgLabel.enabled = a > 0.001f;
            if (_xgLabel.enabled)
            {
                _xgLabel.text = string.Format(string.IsNullOrEmpty(L.XpGainFormat) ? "+{0}" : L.XpGainFormat, _xgSum);
                var c = L.XpGainColor; c.a *= a; _xgLabel.color = c;
                var rt = _xgLabel.rectTransform;
                rt.anchoredPosition = new Vector2(Mathf.Clamp(edgeX, barPos.x + 20f, barPos.x + w - 10f), barPos.y + 2f + XpLabelRise(_xgAge, L.XpGainSeconds, L.XpGainRise));
            }

            _xgFlash += dt;
            float fs = Mathf.Max(0.05f, L.XpGainFlashSeconds);
            float f = _xgFlash < fs ? 1f - _xgFlash / fs : 0f;
            f *= f;
            _xgEdge.enabled = f > 0.001f;
            if (_xgEdge.enabled)
            {
                var ec = L.XpGainFlashColor; ec.a *= f; _xgEdge.color = ec;
                var ert = _xgEdge.rectTransform;
                ert.anchorMin = new Vector2(frac, 0f); ert.anchorMax = new Vector2(frac, 1f);
                ert.sizeDelta = new Vector2(Mathf.Max(2f, L.XpGainFlashWidth), 6f);
                ert.anchoredPosition = Vector2.zero;
            }
            if (_xpFill != null && f > 0f) _xpFill.color = Color.Lerp(L.HudXp, Color.white, Mathf.Clamp01(L.XpGainBrighten) * f);
        }
    }
}
