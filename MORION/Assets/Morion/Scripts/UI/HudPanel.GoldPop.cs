using UnityEngine;
using UnityEngine.UI;
using Morion.Data;

namespace Morion
{
    // UI_GOLDPOP: when her gold goes up, a "+N G" rises from the gold count on the status card and fades (gains close
    // together add up in one label), the coin bounces and the count brightens for a moment as it counts up. When she
    // spends, a muted "-N G" rises instead and the coin dips a little. Numbers: LookProfile.GoldPop*.
    public partial class HudPanel
    {
        Text _gpLabel;
        RectTransform _gpCoin;
        Color _gpGoldColor;
        int _gpSeen = int.MinValue, _gpSum, _gpFrame = -1;
        bool _gpGain = true;
        float _gpAge = 99f, _gpLast = -99f, _gpCoinT = 99f;
        public int GoldPops { get; private set; }
        public int GoldPopShown => _gpSum;
        public bool GoldPopGain => _gpGain;
        public float GoldPopAlpha => _gpLabel != null && _gpLabel.enabled ? _gpLabel.color.a : 0f;
        public string GoldPopText => _gpLabel != null ? _gpLabel.text : "";
        public float GoldCoinScaleNow => _gpCoin != null ? _gpCoin.localScale.x : 1f;

        // ---- pure rules ---------------------------------------------------------------------------------------
        // The coin's scale `t` seconds after a change: a gain rings down from `pop` (overshooting below 1 once on the
        // way), a spend dips to `dip` and eases back; exactly 1 from `seconds` on.
        public static float GoldCoinScale(float t, float seconds, bool gain, float pop, float dip)
        {
            float s = Mathf.Max(0.05f, seconds);
            if (t < 0f || t >= s) return 1f;
            float k = t / s, fade = (1f - k) * (1f - k);
            if (gain) return 1f + (pop - 1f) * fade * Mathf.Cos(Mathf.PI * 3f * k);
            return 1f + (dip - 1f) * fade;
        }

        // A change joins the label on show only if it goes the same way and comes soon enough.
        public static bool GoldJoins(bool sameWay, float sinceLast, float join) => sameWay && sinceLast <= Mathf.Max(0f, join);

        // ---- running ------------------------------------------------------------------------------------------
        void NoteGold(int delta)
        {
            if (delta == 0) return;
            var L = Look;
            float now = Time.unscaledTime;
            bool gain = delta > 0;
            if (GoldJoins(gain == _gpGain, now - _gpLast, L.GoldPopJoin) && _gpAge < L.GoldPopSeconds) _gpSum += Mathf.Abs(delta);
            else _gpSum = Mathf.Abs(delta);
            _gpGain = gain;
            _gpLast = now; _gpAge = 0f; _gpCoinT = 0f;
            GoldPops++;
        }

        void BuildGoldPop()
        {
            if (_gpLabel != null || _goldText == null) return;
            var L = Look;
            _gpGoldColor = _goldText.color;
            var c = Root != null ? Root.Find("Coin") : null;
            _gpCoin = c as RectTransform;
            var lgo = new GameObject("GoldPop", typeof(RectTransform), typeof(Text), typeof(Outline));
            lgo.transform.SetParent(Root, false);
            _gpLabel = lgo.GetComponent<Text>();
            _gpLabel.font = _goldText.font; _gpLabel.fontSize = Mathf.Max(8, L.GoldPopFontSize); _gpLabel.alignment = TextAnchor.LowerLeft;
            _gpLabel.raycastTarget = false; _gpLabel.horizontalOverflow = HorizontalWrapMode.Overflow; _gpLabel.enabled = false;
            var ol = lgo.GetComponent<Outline>(); ol.effectColor = new Color(0.25f, 0.13f, 0.05f, 0.85f); ol.effectDistance = new Vector2(1f, -1f);
            var rt = (RectTransform)lgo.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f); rt.pivot = new Vector2(0f, 0f); rt.sizeDelta = new Vector2(90f, 18f);
        }

        partial void StepGoldPop(Morion.Systems.GameState st, float dt, bool first)
        {
            var L = Look;
            if (_gpFrame == Time.frameCount) dt = 0f;   // shown twice in one frame (an extra refresh): age once
            _gpFrame = Time.frameCount;
            if (!L.GoldPopEnabled || st == null)
            {
                if (_gpLabel != null) _gpLabel.enabled = false;
                if (_gpCoin != null) _gpCoin.localScale = Vector3.one;
                return;
            }
            BuildGoldPop();
            if (first || _gpSeen == int.MinValue) _gpSeen = st.Gold;
            else if (st.Gold != _gpSeen) { NoteGold(st.Gold - _gpSeen); _gpSeen = st.Gold; }
            if (_gpLabel == null) return;

            _gpAge += dt;
            float a = XpLabelAlpha(_gpAge, L.GoldPopSeconds);
            _gpLabel.enabled = a > 0.001f;
            if (_gpLabel.enabled)
            {
                string fmt = _gpGain ? L.GoldPopGainFormat : L.GoldPopSpendFormat;
                if (string.IsNullOrEmpty(fmt)) fmt = _gpGain ? "+{0}" : "-{0}";
                _gpLabel.text = string.Format(fmt, _gpSum);
                var c = _gpGain ? L.GoldPopGainColor : L.GoldPopSpendColor; c.a *= a; _gpLabel.color = c;
                Vector2 at = _goldText.rectTransform.anchoredPosition;
                _gpLabel.rectTransform.anchoredPosition = new Vector2(at.x, at.y + 2f + XpLabelRise(_gpAge, L.GoldPopSeconds, L.GoldPopRise));
            }

            _gpCoinT += dt;
            float cs = GoldCoinScale(_gpCoinT, L.GoldPopCoinSeconds, _gpGain, L.GoldPopCoinScale, L.GoldPopSpendDip);
            if (_gpCoin != null) _gpCoin.localScale = new Vector3(cs, cs, 1f);
            float bright = 0f;
            if (_gpGain && _gpCoinT < Mathf.Max(0.05f, L.GoldPopCoinSeconds))
            {
                float k = 1f - _gpCoinT / Mathf.Max(0.05f, L.GoldPopCoinSeconds);
                bright = Mathf.Clamp01(L.GoldPopBrighten) * k * k;
            }
            _goldText.color = bright > 0f ? Color.Lerp(_gpGoldColor, Color.white, bright) : _gpGoldColor;
        }

        public void GoldPopForTest(int delta) => NoteGold(delta);
    }
}
