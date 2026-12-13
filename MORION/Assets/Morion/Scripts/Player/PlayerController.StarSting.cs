using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Data;

namespace Morion.Player
{
    // COMBAT_STARSTING: when the star staff's dust falls back round her (PlayerController.StarStaff), it lands hard
    // enough to sting: every creature within StarStingRadius takes StarStingPerMana x the skill's mana cost, is pushed
    // back a little and throws gold sparks, and a wide gold ring shows the reach. The damage is gameplay, so it is off
    // in automated runs unless a test turns it on (its own switch, so the mana tests touch no creature); the ring always shows.
    // Numbers: HeroineMotionProfile.StarSting*.
    public partial class PlayerController
    {
        static readonly List<Combatant> _stingList = new();
        internal static bool StarStingLiveForTest;
        internal static bool StarStingLive => MonsterAI.AutoRuns || StarStingLiveForTest;
        internal static List<Combatant> StingOnlyForTest;   // self-tests: sting only these (still by distance)
        public int StarStings { get; private set; }
        public int StarStingHits { get; private set; }

        // Rule: the sting's damage for a cast costing `cost`.
        public static float StarStingDamage(float cost, float perMana) => Mathf.Max(0f, cost) * Mathf.Max(0f, perMana);

        partial void StarSting(float cost)
        {
            var P = MP;
            if (!P.StarStingEnabled || P.StarStingRadius <= 0f) return;
            StarStings++;
            try { CombatFx.Ring(transform.position + Vector3.up * 0.06f, P.StarStaffColor, P.StarStingRadius); }
            catch (System.Exception e) { Debug.LogException(e); }   // a look must never stop the landing
            if (!StarStingLive) return;
            float dmg = StarStingDamage(cost, P.StarStingPerMana);
            if (dmg <= 0f) return;
            if (StingOnlyForTest == null) MonsterAI.CollectLiveNear(transform.position, P.StarStingRadius, _stingList);
            else
            {
                _stingList.Clear();
                foreach (var t in StingOnlyForTest)
                {
                    if (t == null) continue;
                    var dd = t.transform.position - transform.position; dd.y = 0f;
                    if (dd.magnitude <= P.StarStingRadius) _stingList.Add(t);
                }
            }
            var hf = HitFeedback.Instance;
            foreach (var c in _stingList)
            {
                if (c == null || c.IsDead || c == _body) continue;
                Vector3 d = c.transform.position - transform.position; d.y = 0f;
                float dealt = c.TakeDamage(dmg, d.sqrMagnitude > 1e-4f ? d : transform.forward, P.StarStingKnock, false);
                if (dealt <= 0f) continue;
                StarStingHits++;
                DamageNumber.Spawn(c.transform.position + Vector3.up * 1.5f, Mathf.RoundToInt(dealt).ToString());
                if (hf != null && P.StarStingSparks > 0) hf.Burst(c.transform.position + Vector3.up * 0.6f, P.StarStingSparks, P.StarStaffColor);
            }
            _stingList.Clear();
        }

        internal void StarStingForTest(float cost) => StarSting(cost);
        internal float StarStingRadiusForTest => MP.StarStingRadius;
        internal float StarStingPerManaForTest => MP.StarStingPerMana;
        internal bool StarStingEnabledForTest => MP.StarStingEnabled;
    }
}
