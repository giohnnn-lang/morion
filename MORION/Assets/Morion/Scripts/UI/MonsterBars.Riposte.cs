using UnityEngine;
using UnityEngine.UI;
using Morion.Combat;
using Morion.Data;

namespace Morion
{
    // UI_RIPOSTEBAR: when her parry leaves a creature open to a counter (MonsterAI.Riposte), its HP bar comes up (even
    // if it had not been hit yet) with a thin gold strip under it that runs down with the window and pulses faster as
    // it closes; the strip goes the moment the counter lands or the window shuts. Under an elite it sits below the
    // break gauge. Numbers and colours: LookProfile.RiposteBar*.
    public partial class MonsterBars
    {
        partial class Bar
        {
            public RectTransform RpRt;
            public Image RpBack, RpFill;
            public Combatant RpOf; public MonsterAI RpAi;
            public bool RpOn;
        }

        // Rules.
        // Where the strip's top sits under the HP bar (negative px at 1080p): below the break gauge when that shows.
        public static float RiposteStripY(bool breakOn, float breakHeight, float breakGap, float gap)
            => -(Mathf.Max(0f, gap) + (breakOn ? Mathf.Max(2f, breakHeight) + Mathf.Max(0f, breakGap) : 0f));
        // Pulse rate: from `start` with the whole window left to `end` as it shuts.
        public static float RipostePulseHz(float left01, float start, float end) => Mathf.Lerp(Mathf.Max(0f, end), Mathf.Max(0f, start), Mathf.Clamp01(left01));

        partial void HookRiposte(bool on)
        {
            if (on) MonsterAI.AnyRiposteOpened += OnRiposteOpened;
            else MonsterAI.AnyRiposteOpened -= OnRiposteOpened;
        }

        void OnRiposteOpened(MonsterAI ai)
        {
            var L = Look;
            if (ai == null || !L.MonsterBarsEnabled || !L.RiposteBarEnabled) return;
            if (ai.Data != null && ai.Data.XPReward >= 100) return;   // boss: top bar instead
            var c = ai.GetComponent<Combatant>();
            if (c == null || c.IsDead || c.IsPlayer) return;
            var b = Find(c);
            if (b == null)
            {
                if (!L.RiposteBarShowsBar) return;
                b = Take(c, 0f);
            }
            b.LastHit = Time.unscaledTime;
            b.Pop = Mathf.Max(b.Pop, Mathf.Max(1f, L.RiposteBarPop)); b.PopVel = 0f;
        }

        partial void MakeRiposteStrip(Bar b)
        {
            var go = new GameObject("RiposteStrip", typeof(RectTransform), typeof(Image));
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
            b.RpRt = rt; b.RpBack = back; b.RpFill = fill;
            go.SetActive(false);
        }

        partial void KeepForRiposte(Bar b, float now)
        {
            var c = b.Target;
            if (b.RpOf != c) { b.RpOf = c; b.RpAi = c != null ? c.GetComponent<MonsterAI>() : null; }
            b.RpOn = Look.RiposteBarEnabled && b.RpAi != null && c != null && !c.IsDead && b.RpAi.ParryExposed;
            if (b.RpOn && b.DiedAt < 0f) b.LastHit = Mathf.Max(b.LastHit, now - Mathf.Max(0f, Look.MonsterBarHold));
        }

        partial void StepRiposteStrip(Bar b, float scale, float now)
        {
            if (b.RpRt == null) return;
            var L = Look;
            bool on = b.RpOn && b.RpAi != null;
            if (b.RpRt.gameObject.activeSelf != on) b.RpRt.gameObject.SetActive(on);
            if (!on) return;
            bool breakOn = b.BreakRt != null && b.BreakRt.gameObject.activeSelf;
            b.RpRt.sizeDelta = new Vector2(0f, Mathf.Max(2f, L.RiposteBarHeight) * scale);
            b.RpRt.anchoredPosition = new Vector2(0f, RiposteStripY(breakOn, L.EliteBreakBarHeight, L.EliteBreakBarGap, L.RiposteBarGap) * scale);
            b.RpBack.color = L.RiposteBarBack;
            float left = b.RpAi.RiposteLeft01;
            b.RpFill.rectTransform.anchorMax = new Vector2(left, 1f);
            b.RpFill.enabled = left > 0.01f;
            float hz = RipostePulseHz(left, L.RiposteBarPulseHz, L.RiposteBarPulseHzEnd);
            float k = 0.5f + 0.5f * Mathf.Sin(now * hz * Mathf.PI * 2f);
            b.RpFill.color = Color.Lerp(L.RiposteBarFill, L.RiposteBarGlow, k * 0.6f);
        }

        // for tests: whether the riposte strip shows under a creature's bar, and how full it is
        public bool RiposteStrip(Combatant c, out float fill)
        {
            var b = Find(c);
            bool on = b != null && b.RpRt != null && b.RpRt.gameObject.activeInHierarchy;
            fill = on && b.RpFill != null ? b.RpFill.rectTransform.anchorMax.x : 0f;
            return on;
        }
    }
}
