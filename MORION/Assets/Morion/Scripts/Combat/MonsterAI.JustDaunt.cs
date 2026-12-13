using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // MMOTION_JUSTDAUNT: a just parry (PlayerController.JustParry) shakes the pack too. Light creatures within
    // JustDauntRadius of the one she turned aside flinch toward it (the same jolt and turn as at a fallen packmate,
    // MonsterAI.Fallen) and their next bite waits at least JustDauntDelay, so a clean parry buys her a breath.
    // Not a creature mid-attack, not the heavy ones. Numbers: CreatureMotionProfile.JustDaunt*.
    public partial class MonsterAI
    {
        public int JustDaunts { get; private set; }      // times this one was daunted
        public int JustDauntsCaused { get; private set; } // creatures this one's just parry daunted (last time)

        public static bool JustDauntDue(bool enabled, bool alive, bool attacking, bool heavy, float dist, float radius)
            => enabled && alive && !attacking && !heavy && dist <= Mathf.Max(0f, radius);

        void DauntPack(CreatureMotionProfile M)
        {
            JustDauntsCaused = 0;
            if (M == null || M.JustDauntRadius <= 0f) return;
            Vector3 here = transform.position;
            foreach (var other in FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
            {
                if (other == null || other == this || other.Vanished || !other.isActiveAndEnabled || other.Motion == null) continue;
                var c = other.GetComponent<Combatant>();
                Vector3 d = other.transform.position - here; d.y = 0f;
                if (!JustDauntDue(other.Motion.JustDauntEnabled, c == null || !c.IsDead, other.Attacking, other.Heavy, d.magnitude, M.JustDauntRadius)) continue;
                other.StartFallenFlinch(here);
                other._attackCd = Mathf.Max(other._attackCd, Mathf.Max(0f, other.Motion.JustDauntDelay));
                other.JustDaunts++;
                JustDauntsCaused++;
            }
        }

        internal void JustDauntForTest() { if (Motion != null) DauntPack(Motion); }
        internal void FallenStopForTest() { _fallenStart = -99f; }
        internal void AttackCdSetForTest(float cd) { _attackCd = cd; }
    }
}
