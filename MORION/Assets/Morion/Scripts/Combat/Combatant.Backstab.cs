using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // COMBAT_BACKSTAB: reward for getting round a creature. A blow of hers that travels the way it faces (she struck
    // from within BackstabDeg of straight behind it) lands BackstabMul harder, and BackstabUnawareMul harder if it had
    // not noticed anyone yet (a sneak attack). A burst of warm sparks and "뒤치기!" / "기습!" pop over it (not more often
    // than BackstabTextGap per creature, so a whirl does not spam words). The extra damage is gameplay, so it is off in
    // automated runs unless a test turns it on; the sparks and words always show. Ticks with no direction (burns)
    // never count. Numbers: CreatureMotionProfile.Backstab*.
    public partial class Combatant
    {
        internal static bool BackstabLiveForTest;
        internal static bool BackstabLive => MonsterAI.AutoRuns || BackstabLiveForTest;
        public int BackstabsTaken { get; private set; }
        public static int BackstabsLanded { get; private set; }
        public static bool LastBackstabUnaware { get; private set; }
        float _backstabShown = -99f;

        // Rule: does a blow travelling `hitDir` strike a creature facing `facing` from behind?
        public static bool StruckFromBehind(Vector3 facing, Vector3 hitDir, float deg)
        {
            facing.y = 0f; hitDir.y = 0f;
            if (facing.sqrMagnitude < 1e-6f || hitDir.sqrMagnitude < 1e-6f) return false;
            return Vector3.Angle(facing, hitDir) <= Mathf.Clamp(deg, 0f, 90f);
        }

        // Rule: the multiplier for such a blow.
        public static float BackstabFactor(bool behind, bool unaware, float mul, float unawareMul)
            => !behind ? 1f : Mathf.Max(1f, unaware ? unawareMul : mul);

        partial void Backstab(ref float raw, Vector3 from)
        {
            if (IsPlayer) return;
            var ai = GetComponent<MonsterAI>();
            var M = ai != null ? ai.Motion : null;
            if (M == null || !M.BackstabEnabled) return;
            if (!StruckFromBehind(ai.FacingDir(), from, M.BackstabDeg)) return;
            bool unaware = !ai.HasTarget;
            BackstabsTaken++; BackstabsLanded++;
            LastBackstabUnaware = unaware;
            GetComponent<MonsterBounce>()?.BackJolt(unaware);   // MonsterBounce.BackJolt: it jumps and glances back over its shoulder
            try
            {
                Vector3 at = transform.position + Vector3.up * 1f;
                var hf = HitFeedback.Instance;
                if (hf != null && M.BackstabSparks > 0) hf.Burst(at, M.BackstabSparks, M.BackstabColor);
                string word = unaware ? M.BackstabUnawareText : M.BackstabText;
                if (!string.IsNullOrEmpty(word) && Time.time - _backstabShown >= Mathf.Max(0f, M.BackstabTextGap))
                {
                    _backstabShown = Time.time;
                    DamageNumber.Show(at + Vector3.up * 1.3f, word, DamageNumber.NumberKind.Crit);
                }
            }
            catch (System.Exception e) { Debug.LogException(e); }   // a look must never stop the blow
            if (!BackstabLive) return;
            raw *= BackstabFactor(true, unaware, M.BackstabMul, M.BackstabUnawareMul);
            ai.BackTurn(from);   // MonsterAI.BackTurn: it whips round to face her, so the next blow is not free
        }

        internal float BackstabRawForTest(float raw, Vector3 from) { Backstab(ref raw, from); return raw; }
    }
}
