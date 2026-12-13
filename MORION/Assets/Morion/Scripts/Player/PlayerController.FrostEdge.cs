using UnityEngine;
using Morion.Combat;
using Morion.Data;

namespace Morion.Player
{
    // WEAPON_FROSTEDGE: after the ice nova her blade stays frosted for FrostEdgeSeconds (EquipLook.FrostEdge sheds the
    // frost along it); while it lasts, each blade hit puts the nova's slow on the creature for a moment (so it chills)
    // with a fleck of frost. The slow is gameplay, so it is off in automated runs unless a test turns it on.
    // Numbers: HitFeelData.FrostEdge.
    public partial class PlayerController
    {
        float _frostEdgeUntil = -1f, _frostEdgeLength = 1f;
        internal static bool FrostEdgeLiveForTest;
        internal static bool FrostEdgeLive => MonsterAI.AutoRuns || FrostEdgeLiveForTest;

        public float FrostEdgeLeft => Mathf.Max(0f, _frostEdgeUntil - Time.time);
        public float FrostEdgeLength => _frostEdgeLength;
        public int FrostEdgeChills { get; private set; }

        // Pure: the slow a frosted hit leaves: the stronger of the one still running and the edge's own.
        public static float FrostEdgeFactor(float slowFactor, float slowUntil, float now, float edgeSlow)
        {
            float current = slowFactor < 1f && now < slowUntil ? slowFactor : 1f;
            return Mathf.Min(current, Mathf.Clamp(edgeSlow, 0.1f, 1f));
        }

        // Pure: how strong the frost looks with `left` of `length` seconds to go (thins out over the fade out).
        public static float FrostEdgeShare(float left, float fadeOut)
            => left <= 0f ? 0f : fadeOut <= 0f ? 1f : Mathf.Clamp01(left / fadeOut);

        public void BeginFrostEdge()
        {
            var D = MonsterAI.Feel;
            if (!D.FrostEdgeEnabled || D.FrostEdgeSeconds <= 0f) return;
            _frostEdgeLength = D.FrostEdgeSeconds;
            _frostEdgeUntil = Time.time + D.FrostEdgeSeconds;
            EndEmberEdge();   // PlayerController.EmberEdge: frost puts the embers out
        }

        partial void BladeHit(Combatant c, float dealt)
        {
            if (c == null || c.IsDead || FrostEdgeLeft <= 0f) return;
            var D = MonsterAI.Feel;
            var hf = HitFeedback.Instance;
            if (hf != null && D.FrostEdgeHitSparks > 0) hf.Burst(c.transform.position + Vector3.up * 0.7f, D.FrostEdgeHitSparks, D.FrostEdgeColor);
            if (!FrostEdgeLive) return;
            var ai = c.GetComponent<MonsterAI>();
            if (ai == null) return;
            float now = Time.time;
            ai.SlowFactor = FrostEdgeFactor(ai.SlowFactor, ai.SlowUntil, now, D.FrostEdgeSlow);
            ai.SlowUntil = Mathf.Max(ai.SlowUntil, now + Mathf.Max(0.05f, D.FrostEdgeSlowSeconds));
            FrostEdgeChills++;
        }

        internal void BladeHitForTest(Combatant c) => BladeHit(c, 1f);
        internal void FrostEdgeClearForTest() { _frostEdgeUntil = -1f; }
    }
}
