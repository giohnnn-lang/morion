using UnityEngine;
using UnityEngine.UI;
using Morion.Combat;
using Morion.Data;

namespace Morion
{
    // COMBAT_ELITEBREAK (look): a thin gauge under an elite's HP bar shows how full its break gauge is
    // (MonsterAI.EliteBreak); while the elite reels groggy it flashes and runs down with the spell. Shows only for a
    // breakable elite with some fill or while groggy. Numbers: LookProfile.EliteBreakBar*.
    public partial class MonsterBars
    {
        partial class Bar
        {
            public RectTransform BreakRt;
            public Image BreakBack, BreakFill;
        }

        // Pure rule: what the gauge shows (fill share, groggy flash on) for a gauge fill and a groggy share.
        public static float BreakStripShown(bool groggy, float fill, float groggyShare) => groggy ? Mathf.Clamp01(groggyShare) : Mathf.Clamp01(fill);
        public static bool BreakFlashOn(float now, float hz) => hz <= 0f || Mathf.Repeat(now * hz, 1f) < 0.5f;

        partial void MakeBreakStrip(Bar b)
        {
            var go = new GameObject("BreakStrip", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(b.Rt, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(0f, 0f); rt.anchorMax = new Vector2(1f, 0f); rt.pivot = new Vector2(0.5f, 1f);
            var back = go.GetComponent<Image>();
            back.sprite = UiSkin.Rounded(3f, 0f, true, 0f); back.type = Image.Type.Sliced; back.raycastTarget = false;
            var f = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            f.transform.SetParent(rt, false);
            var frt = (RectTransform)f.transform;
            frt.anchorMin = Vector2.zero; frt.anchorMax = Vector2.one; frt.pivot = new Vector2(0f, 0.5f);
            frt.offsetMin = new Vector2(1f, 1f); frt.offsetMax = new Vector2(-1f, -1f);
            var fill = f.GetComponent<Image>();
            fill.sprite = UiSkin.Rounded(2f, 0f, true, 0f); fill.type = Image.Type.Sliced; fill.raycastTarget = false;
            b.BreakRt = rt; b.BreakBack = back; b.BreakFill = fill;
            go.SetActive(false);
        }

        partial void StepBreakStrip(Bar b, float scale, float now)
        {
            if (b.BreakRt == null) return;
            var L = Look;
            var ai = b.Ai;   // set by StepEliteTag
            bool on = L.EliteBreakBarEnabled && ai != null && ai.IsElite && ai.EliteBreakable && ai.Motion != null && ai.Motion.BreakEnabled
                      && (ai.BreakFill > 0.005f || ai.BreakGroggy);
            if (b.BreakRt.gameObject.activeSelf != on) b.BreakRt.gameObject.SetActive(on);
            if (!on) return;
            b.BreakRt.sizeDelta = new Vector2(0f, Mathf.Max(2f, L.EliteBreakBarHeight) * scale);
            b.BreakRt.anchoredPosition = new Vector2(0f, -Mathf.Max(0f, L.EliteBreakBarGap) * scale);
            b.BreakBack.color = L.EliteBreakBarBack;
            bool groggy = ai.BreakGroggy;
            float shown = BreakStripShown(groggy, ai.BreakFill, ai.BreakGroggyShare);
            b.BreakFill.rectTransform.anchorMax = new Vector2(shown, 1f);
            b.BreakFill.enabled = shown > 0.01f;
            b.BreakFill.color = groggy && BreakFlashOn(now, L.EliteBreakBarFlashHz) ? L.EliteBreakBarGroggy : L.EliteBreakBarFill;
        }

        // for tests: whether a creature's bar is up and on screen
        public bool BarShown(Combatant c) { var b = Find(c); return b != null && b.Visible && b.Rt != null && b.Rt.gameObject.activeInHierarchy; }

        // for tests: whether the break gauge shows under a creature's bar, and its fill
        public bool BreakStrip(Combatant c, out float fill)
        {
            var b = Find(c);
            bool on = b != null && b.BreakRt != null && b.BreakRt.gameObject.activeInHierarchy;
            fill = on && b.BreakFill != null ? b.BreakFill.rectTransform.anchorMax.x : 0f;
            return on;
        }
    }
}
