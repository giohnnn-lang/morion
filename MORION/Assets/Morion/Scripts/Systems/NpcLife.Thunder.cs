using UnityEngine;
using Morion.Data;

namespace Morion.Systems
{
    // NPC_THUNDERDUCK: when thunder rolls in near enough, villagers duck: they bend forward and squash down, trembling,
    // then straighten and tip back to peek up at the sky before settling. The nearer the rumble, the deeper the duck;
    // each villager starts a moment apart so they don't move as one. Numbers: LookProfile.NpcThunder*.
    public partial class NpcLife
    {
        public partial class Npc
        {
            public float ThunderT = -1f, ThunderWait = -1f, ThunderAmp, ThunderPitch, ThunderSag, ThunderRoll;
        }

        public int ThunderDucks { get; private set; }

        // ---- pure rules ----
        // How deep a duck a rumble this near brings (0 below the threshold).
        public static float ThunderAmpFor(bool enabled, float near, float from)
            => enabled && near >= Mathf.Clamp01(from) && near > 0f ? Mathf.Clamp01(near) : 0f;
        // The duck at share u of the reaction: down fast, held, eased back up by the end; 0 at both ends.
        public static float DuckCurve(float u)
        {
            if (u <= 0f || u >= 1f) return 0f;
            if (u < 0.12f) return Mathf.SmoothStep(0f, 1f, u / 0.12f);
            return 1f - Mathf.SmoothStep(0f, 1f, (u - 0.4f) / 0.35f);
        }
        // The peek up at the sky at share u: only in the last part, 0 at both ends.
        public static float PeekCurve(float u)
        {
            float k = (u - 0.55f) / 0.45f;
            return k <= 0f || k >= 1f ? 0f : Mathf.Sin(k * Mathf.PI);
        }

        partial void EnableThunder() { LookDirector.Rumbled -= OnThunderRumble; LookDirector.Rumbled += OnThunderRumble; }
        partial void DisableThunder() { LookDirector.Rumbled -= OnThunderRumble; }

        void OnThunderRumble(float near)
        {
            var L = Look;
            if (L == null || !L.NpcLifeEnabled) return;
            foreach (var n in _npcs) ThunderHit(n, L, near);
        }

        void ThunderHit(Npc n, LookProfile L, float near)
        {
            float amp = ThunderAmpFor(L.NpcThunderEnabled, near, L.NpcThunderFrom);
            if (amp <= 0f) return;
            n.ThunderAmp = Mathf.Max(amp, n.ThunderT >= 0f ? n.ThunderAmp : 0f);
            n.ThunderWait = Mathf.Repeat(n.Phase * 0.754877f, 1f) * Mathf.Max(0f, L.NpcThunderSpread);
            n.ThunderT = -1f;
        }

        partial void StepThunder(Npc n, LookProfile L, float dt)
        {
            n.ThunderPitch = 0f; n.ThunderSag = 0f; n.ThunderRoll = 0f;
            if (!L.NpcThunderEnabled) { n.ThunderT = n.ThunderWait = -1f; return; }
            if (n.ThunderWait >= 0f)
            {
                n.ThunderWait -= dt;
                if (n.ThunderWait < 0f) { n.ThunderT = 0f; ThunderDucks++; }
            }
            if (n.ThunderT < 0f) return;
            n.ThunderT += dt;
            float dur = Mathf.Max(0.2f, L.NpcThunderSeconds);
            if (n.ThunderT >= dur) { n.ThunderT = -1f; return; }
            float u = n.ThunderT / dur, duck = DuckCurve(u) * n.ThunderAmp, peek = PeekCurve(u) * n.ThunderAmp;
            n.ThunderPitch = L.NpcThunderDuckDeg * duck - L.NpcThunderPeekDeg * peek;
            n.ThunderSag = Mathf.Max(0f, L.NpcThunderSquash) * duck;
            n.ThunderRoll = L.NpcThunderTrembleDeg * duck * Mathf.Sin(n.ThunderT * Mathf.Max(0.1f, L.NpcThunderTrembleHz) * Mathf.PI * 2f);
        }

        internal void ThunderHitForTest(Npc n, float near) => ThunderHit(n, Look, near);
    }
}
