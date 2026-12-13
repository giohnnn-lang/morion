using UnityEngine;
using UnityEngine.UI;
using Morion.Combat;
using Morion.Data;

namespace Morion
{
    // UI_STATUSPIPS: small marks to the left of a monster's HP bar for what it is suffering: burning (orange,
    // flickering), chilled (pale blue) and frozen (ice white). Each pip drains as its status wears off and pops in
    // when it starts, and while any of them is on the bar stays up instead of fading after the last hit, so a burn
    // or a chill can be followed to its end. Numbers and colours: LookProfile.Status*.
    public partial class MonsterBars
    {
        public const int StatusBurn = 1, StatusChill = 2, StatusFrozen = 4, StatusPinned = 8;   // StatusPinned: MonsterBars.PinPip
        const int StatusPipCount = 4;

        partial class Bar
        {
            public RectTransform[] Pips;
            public Image[] PipFill;
            public float[] PipPop;
            public int StatusMask;
            public float BurnLeft, ChillLeft, PinLeft;
            public Combatant StOf; public MonsterAI StAi;
        }

        // Rules.
        public static int StatusMaskFor(bool burning, bool chilled, bool frozen)
            => (burning ? StatusBurn : 0) | (chilled ? StatusChill : 0) | (frozen ? StatusFrozen : 0);
        public static int StatusMaskFor(bool burning, bool chilled, bool frozen, bool pinned)
            => StatusMaskFor(burning, chilled, frozen) | (pinned ? StatusPinned : 0);
        // How full the chill pip is: time left over the "full" time.
        public static float ChillLeft01(float slowUntil, float now, float fullSeconds)
            => Mathf.Clamp01((slowUntil - now) / Mathf.Max(0.05f, fullSeconds));
        // Where pip i of n sits (left edge, px at 1080p), counted leftward from the bar's left edge.
        public static float PipX(int slot, float size, float gap) => -(gap + size) * (slot + 1);

        partial void MakeStatus(Bar b)
        {
            b.Pips = new RectTransform[StatusPipCount]; b.PipFill = new Image[StatusPipCount]; b.PipPop = new float[StatusPipCount];
            for (int i = 0; i < StatusPipCount; i++)
            {
                var go = new GameObject("StatusPip" + i, typeof(RectTransform), typeof(Image));
                go.transform.SetParent(b.Rt, false);
                var rt = (RectTransform)go.transform;
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f); rt.pivot = new Vector2(0f, 0.5f);
                var back = go.GetComponent<Image>();
                back.sprite = UiSkin.Rounded(4f, 0f, true, 0f); back.type = Image.Type.Sliced; back.raycastTarget = false;
                back.color = Look.StatusPipBack;
                var fgo = new GameObject("Fill", typeof(RectTransform), typeof(Image));
                fgo.transform.SetParent(rt, false);
                var frt = (RectTransform)fgo.transform;
                frt.anchorMin = Vector2.zero; frt.anchorMax = Vector2.one; frt.offsetMin = new Vector2(1.5f, 1.5f); frt.offsetMax = new Vector2(-1.5f, -1.5f);
                var fill = fgo.GetComponent<Image>();
                fill.sprite = UiSkin.Rounded(3f, 0f, true, 0.2f); fill.type = Image.Type.Filled;
                fill.fillMethod = Image.FillMethod.Vertical; fill.fillOrigin = (int)Image.OriginVertical.Bottom; fill.raycastTarget = false;
                b.Pips[i] = rt; b.PipFill[i] = fill;
                go.SetActive(false);
            }
        }

        partial void KeepForStatus(Bar b, Combatant c, float now)
        {
            var L = Look;
            int was = b.StatusMask;
            b.StatusMask = 0;
            if (!L.StatusPipsEnabled || c == null || c.IsDead) { if (b.Pips != null && was != 0) Pop(b, was, 0); return; }
            if (b.StOf != c) { b.StOf = c; b.StAi = c.GetComponent<MonsterAI>(); }
            var burn = c.GetComponent<Burning>();
            bool burning = burn != null && burn.Lit;
            float t = Time.time;
            bool frozen = b.StAi != null && b.StAi.FrozenNow;
            bool chilled = !frozen && b.StAi != null && b.StAi.SlowFactor < 1f && t < b.StAi.SlowUntil;
            bool pinned = b.StAi != null && b.StAi.Pinned && L.StatusPinEnabled;   // MonsterAI.VolleyPin
            b.StatusMask = StatusMaskFor(burning, chilled, frozen, pinned);
            b.PinLeft = pinned ? b.StAi.PinLeft01 : 0f;
            b.BurnLeft = burning ? burn.Left01 : 0f;
            b.ChillLeft = chilled ? ChillLeft01(b.StAi.SlowUntil, t, L.StatusChillFullSeconds) : 0f;
            if (b.Pips != null && was != b.StatusMask) Pop(b, was, b.StatusMask);
            if (b.StatusMask != 0 && L.StatusKeepsBar && b.DiedAt < 0f)
                b.LastHit = Mathf.Max(b.LastHit, now - Mathf.Max(0f, L.MonsterBarHold));
        }

        static void Pop(Bar b, int was, int now)
        {
            for (int i = 0; i < StatusPipCount; i++)
            {
                int bit = 1 << i;
                if ((now & bit) != 0 && (was & bit) == 0) b.PipPop[i] = Mathf.Max(1f, Look.StatusPipPop);
            }
        }

        partial void StepStatus(Bar b, float scale, float now)
        {
            if (b.Pips == null) return;
            var L = Look;
            float size = Mathf.Max(2f, L.StatusPipSize) * scale, gap = Mathf.Max(0f, L.StatusPipGap) * scale;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            int slot = 0;
            for (int i = 0; i < StatusPipCount; i++)
            {
                bool on = (b.StatusMask & (1 << i)) != 0;
                var rt = b.Pips[i];
                if (rt.gameObject.activeSelf != on) rt.gameObject.SetActive(on);
                if (!on) continue;
                rt.sizeDelta = new Vector2(size, size);
                rt.anchoredPosition = new Vector2(PipX(slot, size, gap), 0f);
                slot++;
                b.PipPop[i] = Mathf.MoveTowards(Mathf.Max(1f, b.PipPop[i]), 1f, dt * 4f);
                rt.localScale = new Vector3(b.PipPop[i], b.PipPop[i], 1f);
                var fill = b.PipFill[i];
                Color col; float amount;
                if (i == 0)
                {
                    float fl = 1f + Mathf.Clamp(L.StatusBurnFlicker, 0f, 0.6f) * Mathf.Sin(now * Mathf.Max(0f, L.StatusBurnFlickerHz) * Mathf.PI * 2f);
                    col = L.StatusBurnColor * fl; col.a = L.StatusBurnColor.a;
                    amount = b.BurnLeft;
                }
                else if (i == 1) { col = L.StatusChillColor; amount = b.ChillLeft; }
                else if (i == 2) { col = L.StatusFrozenColor; amount = 1f; }
                else { col = L.StatusPinColor; amount = b.PinLeft; }
                fill.color = col;
                fill.fillAmount = Mathf.Max(0.12f, amount);
            }
        }

        // for tests: which pips a monster's bar shows (StatusBurn | StatusChill | StatusFrozen | StatusPinned), and its alpha
        public int StatusOf(Combatant c, out float alpha)
        {
            var b = Find(c);
            alpha = b != null ? b.Group.alpha : 0f;
            return b != null ? b.StatusMask : 0;
        }
        internal void ShowForTest(Combatant c) => OnAnyDamaged(c, 0f, false, false);
        internal void HideForTest(Combatant c) { var b = Find(c); if (b != null) Release(b); }
    }
}
