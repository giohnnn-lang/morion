using UnityEngine;
using Morion.Combat;
using Morion.Data;

namespace Morion.Player
{
    // WEAPON_EMBEREDGE: after the fireball her blade keeps the fire for EmberEdgeSeconds (EquipLook.EmberEdge sheds
    // embers along it); while it lasts, each blade hit sets the creature alight (Combat.Burning, from a share of the
    // blow) with a puff of embers. Fire and frost do not share the blade: the ice nova puts the embers out and the
    // fireball thaws the frost. Setting alight is gameplay, so it is off in automated runs unless a test turns it on.
    // Numbers: HitFeelData.EmberEdge.
    public partial class PlayerController
    {
        float _emberEdgeUntil = -1f, _emberEdgeLength = 1f;
        internal static bool EmberEdgeLiveForTest;
        internal static bool EmberEdgeLive => MonsterAI.AutoRuns || EmberEdgeLiveForTest;

        public float EmberEdgeLeft => Mathf.Max(0f, _emberEdgeUntil - Time.time);
        public float EmberEdgeLength => _emberEdgeLength;
        public int EmberEdgeIgnites { get; private set; }

        // Rule: the heat a hit lights it with: a share of the blow, never below nothing.
        public static float EmberIgniteHeat(float dealt, float share) => Mathf.Max(0f, dealt) * Mathf.Max(0f, share);

        public void BeginEmberEdge()
        {
            var D = MonsterAI.Feel;
            if (!D.EmberEdgeEnabled || D.EmberEdgeSeconds <= 0f) return;
            _emberEdgeLength = D.EmberEdgeSeconds;
            _emberEdgeUntil = Time.time + D.EmberEdgeSeconds;
            _frostEdgeUntil = -1f;   // the fire thaws a frosted blade (PlayerController.FrostEdge)
        }

        void EndEmberEdge() { _emberEdgeUntil = -1f; }

        partial void EmberHit(Combatant c, float dealt)
        {
            if (c == null || c.IsDead || c.IsPlayer || EmberEdgeLeft <= 0f) return;
            var D = MonsterAI.Feel;
            var hf = HitFeedback.Instance;
            if (hf != null && D.EmberEdgeHitSparks > 0) hf.Burst(c.transform.position + Vector3.up * 0.7f, D.EmberEdgeHitSparks, D.EmberEdgeColor);
            if (!EmberEdgeLive) return;
            float heat = EmberIgniteHeat(dealt, D.EmberEdgeIgniteShare);
            if (heat <= 0f) return;
            if (Burning.Ignite(c, heat) != null) EmberEdgeIgnites++;
        }

        internal void EmberHitForTest(Combatant c, float dealt) => EmberHit(c, dealt);
        internal void EmberEdgeClearForTest() { _emberEdgeUntil = -1f; }
    }
}
