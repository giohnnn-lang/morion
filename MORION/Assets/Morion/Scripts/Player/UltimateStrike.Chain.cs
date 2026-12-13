using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Data;

namespace Morion.Player
{
    // ULT_CHAINBLOOM: when the Dawn Bloom fells a foe, the fallen foe bursts into a small bloom of its own: a ring
    // of light and a puff of sparks where it fell, and up to UltChainMax other foes within UltChainRadius are struck
    // for a share of the ultimate's blow and pushed away from it. Each foe is struck by a small bloom at most once a
    // cast, and a foe a small bloom has struck does not burst again, so the chain never runs away. Damage is gameplay,
    // so it is off in automated runs unless a test turns it on; the look always plays. Numbers: HitFeelData.UltChain.
    public partial class UltimateStrike
    {
        internal static bool ChainLiveForTest;
        internal static bool ChainLive => MonsterAI.AutoRuns || ChainLiveForTest;
        public int ChainBlooms { get; private set; }
        public int ChainHits { get; private set; }

        readonly HashSet<Combatant> _chained = new HashSet<Combatant>();
        readonly Collider[] _chainOverlap = new Collider[32];
        int _chainCast = -1;

        // Rule: the blow each foe in a small bloom takes.
        public static float ChainBlow(float attack, float ultMul, float share) => Mathf.Max(0f, attack) * Mathf.Max(0f, ultMul) * Mathf.Max(0f, share);

        partial void ChainKill(Combatant fell, HitFeelData D)
        {
            if (fell == null || D == null || !D.UltChainEnabled) return;
            if (_chainCast != Casts) { _chainCast = Casts; _chained.Clear(); }
            if (_chained.Contains(fell)) return;   // felled by a small bloom: no second burst
            ChainFrom(fell.transform.position, ChainBlow(_attack, D.UltDamageMul, D.UltChainShare), D, fell);
        }

        // Burst a small bloom at `at` (the look always; the blows only when live). Returns the foes struck.
        internal int ChainFrom(Vector3 at, float blow, HitFeelData D, Combatant except)
        {
            ChainBlooms++;
            var hf = HitFeedback.Instance;
            try
            {
                CombatFx.Ring(at, D.UltCoreColor, Mathf.Max(0.3f, D.UltChainRadius));
                if (hf != null && D.UltChainSparks > 0) hf.Burst(at + Vector3.up * 0.8f, D.UltChainSparks, D.UltColor);
            }
            catch (System.Exception e) { Debug.LogException(e); }   // a look must never stop the ultimate
            if (!ChainLive || blow <= 0f || D.UltChainMax <= 0) return 0;
            int n = Physics.OverlapSphereNonAlloc(at + Vector3.up * 0.8f, Mathf.Max(0.1f, D.UltChainRadius) + 0.5f, _chainOverlap, ~0, QueryTriggerInteraction.Collide);
            int struck = 0;
            for (int i = 0; i < n && struck < D.UltChainMax; i++)
            {
                var c = _chainOverlap[i] != null ? _chainOverlap[i].GetComponentInParent<Combatant>() : null;
                if (c == null || c == except || c.IsPlayer || c.IsDead || _chained.Contains(c)) continue;
                Vector3 d = c.transform.position - at; d.y = 0f;
                if (d.magnitude > D.UltChainRadius) continue;
                _chained.Add(c);
                float dealt = c.TakeDamage(blow, d.sqrMagnitude > 1e-4f ? d : Vector3.forward, D.UltChainKnock, false);
                DamageNumber.Spawn(c.transform.position + Vector3.up * 1.6f, Mathf.RoundToInt(dealt).ToString());
                if (hf != null && D.UltChainSparksPerFoe > 0) hf.Burst(c.transform.position + Vector3.up * 0.9f, D.UltChainSparksPerFoe, D.UltCoreColor);
                struck++;
                ChainHits++;
            }
            return struck;
        }

        internal void ChainClearForTest() { _chained.Clear(); }
    }
}
