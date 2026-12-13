using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // COMBAT_PARRY (creature side): a bite that lands while her blade is raised (PlayerController.Parry) is turned
    // aside: no damage, and the creature reels back off balance (the stagger pose, a shove away from her) and its
    // next bite waits a full cooldown. The boss's bite is turned aside too, but the boss does not reel.
    // Numbers: CreatureMotionProfile.Parry*.
    public partial class MonsterAI
    {
        public int Parried { get; private set; }
        public bool Staggered => Time.time < _staggerUntil && (_body == null || !_body.IsDead);

        // Called where a bite lands on `victim`; true when she turned it aside.
        bool TryParried(Combatant victim)
        {
            var pc = victim != null ? victim.GetComponent<Morion.Player.PlayerController>() : null;
            if (pc == null || !pc.ParryActive) return false;
            var M = Motion;
            Parried++;
            pc.ParryLanded(transform.position);
            _attackStart = -1f; _whiff = 0f; _gloat = 0f; _moveVel = Vector3.zero;
            _attackCd = Mathf.Max(_attackCd, M.AttackCooldown);
            if (!Heavy)
            {
                _staggerUntil = Time.time + Mathf.Max(0f, M.ParryStaggerSeconds);
                OpenRiposte(M);   // MonsterAI.Riposte: her next blow on it is a counter
                if (pc.LastParryJust) JustParryStretch(M);   // MonsterAI.JustParry: a just parry leaves it reeling and open longer
                RattleNote(M);    // MonsterAI.Rattle: parried twice in quick succession, it loses its nerve
                Vector3 away = transform.position - victim.transform.position; away.y = 0f;
                if (_body != null && away.sqrMagnitude > 1e-4f) _body.ParryShove(away.normalized * Mathf.Max(0f, M.ParryShove));
            }
            return true;
        }

        // self-test hygiene: no reel or opening left behind for the tests after
        internal void ParryClearForTest() { _staggerUntil = -1f; RiposteClearForTest(); RattleClearForTest(); }
    }
}
