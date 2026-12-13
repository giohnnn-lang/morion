using UnityEngine;
using UnityEngine.UI;
using Morion.Combat;

namespace Morion
{
    // BOSS_BREAK on the boss bar: a thin strip under the HP bar shows the break gauge filling with her hits; when it
    // is full it turns orange, and while the boss stands groggy it pulses and runs down with the groggy time.
    // Hidden for a boss that cannot break. Tunables: LookProfile.BossBreakBar*.
    public partial class BossBarUI
    {
        GameObject _brStrip;
        Image _brFill;
        public float BreakStripShown { get; private set; }
        public bool BreakStripGroggy { get; private set; }
        public bool BreakStripOn => _brStrip != null && _brStrip.activeSelf;
        internal MonsterAI BossForTest => _boss;

        partial void BuildBreakStrip()
        {
            var L = UiSkin.Look;
            if (_panel == null) return;
            float h = Mathf.Max(2f, L.BossBreakBarHeight);
            _brStrip = new GameObject("BreakStrip", typeof(RectTransform), typeof(Image));
            _brStrip.transform.SetParent(_panel.transform, false);
            var rt = (RectTransform)_brStrip.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.sizeDelta = new Vector2(500f, h);
            rt.anchoredPosition = new Vector2(0f, -44f - 10f - Mathf.Max(0f, L.BossBreakBarGap) - h * 0.5f);
            var back = _brStrip.GetComponent<Image>();
            back.color = L.BossBreakBarBack; back.raycastTarget = false;
            var f = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            f.transform.SetParent(_brStrip.transform, false);
            var fr = (RectTransform)f.transform;
            fr.anchorMin = Vector2.zero; fr.anchorMax = new Vector2(0f, 1f); fr.pivot = new Vector2(0f, 0.5f);
            fr.offsetMin = fr.offsetMax = Vector2.zero;
            _brFill = f.GetComponent<Image>();
            _brFill.color = L.BossBreakBarFill; _brFill.raycastTarget = false;
            if (UiSkin.On)
            {
                back.sprite = UiSkin.Rounded(4f, 0f, true, 0f); back.type = Image.Type.Sliced;
                _brFill.sprite = UiSkin.Rounded(3f, 0f, true, 0.25f); _brFill.type = Image.Type.Sliced;
            }
            BreakStripShown = 0f;
        }

        partial void StepBreakStrip()
        {
            if (_brStrip == null || _boss == null) return;
            var L = UiSkin.Look;
            var M = _boss.Motion;
            bool on = L.BossBreakBarEnabled && M != null && M.BreakEnabled && _boss.Breakable;
            if (_brStrip.activeSelf != on) _brStrip.SetActive(on);
            if (!on) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            bool groggy = _boss.BreakGroggy;
            float want = groggy ? _boss.BreakGroggyShare : _boss.BreakFill;
            BreakStripShown = groggy ? want : Mathf.MoveTowards(BreakStripShown, want, Mathf.Max(0.1f, L.BossBreakBarSpeed) * dt);
            BreakStripGroggy = groggy;
            Color c = L.BossBreakBarFill;
            if (groggy)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * Mathf.Max(0.1f, L.BossBreakBarPulseHz) * Mathf.PI * 2f);
                c = Color.Lerp(L.BossBreakBarFull, Color.white, pulse * 0.45f);
            }
            else if (_boss.BreakPending || BreakStripShown >= 0.999f) c = L.BossBreakBarFull;
            _brFill.color = c;
            _brFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(BreakStripShown), 1f);
            _brFill.enabled = BreakStripShown > 0.003f;
        }
    }
}
