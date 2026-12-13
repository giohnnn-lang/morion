using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // UI_PARRYCUE: a small white glint flashes on a creature's head a beat before its bite lands on her, when she is
    // in reach and her parry (PlayerController.Parry, key L) is ready, so the moment to raise the blade can be read
    // instead of guessed. Once per bite. It never shows when the parry is still cooling down or she is out of reach.
    // Numbers: CreatureMotionProfile.ParryCue*.
    public partial class MonsterAI
    {
        float _cueFor = -99f;
        public int ParryCues { get; private set; }
        public int ParryCuesHeld { get; private set; }

        // Rule: when in the attack the glint shows (seconds after it starts): `lead` before the bite lands.
        public static float ParryCueAt(float windup, float pounce, float lead) => Mathf.Max(0f, windup + pounce * 0.5f - Mathf.Max(0f, lead));

        partial void StepParryCue(float t)
        {
            var M = Motion;
            if (M == null || !M.ParryCueEnabled || _cueFor == _attackStart) return;
            float at = ParryCueAt(Windup, Pounce, M.ParryCueLead);
            if (t < at || t >= Windup + Pounce * 0.5f) return;
            _cueFor = _attackStart;
            if (!CueWanted()) { ParryCuesHeld++; return; }
            ParryCues++;
            try
            {
                Vector3 head = transform.position + Vector3.up * Mathf.Max(0.2f, M.ParryCueHeight);
                var hf = HitFeedback.Instance;
                if (hf != null && M.ParryCueSparks > 0) hf.Burst(head, M.ParryCueSparks, M.ParryCueColor);
                if (M.ParryCueLight > 0f) CombatFx.ImpactLight(head, M.ParryCueColor, M.ParryCueLight);
            }
            catch (System.Exception e) { Debug.LogException(e); }   // a look must never stop play
        }

        bool CueWanted()
        {
            if (_target == null || Data == null) return false;
            var pc = _target.GetComponent<Morion.Player.PlayerController>();
            if (pc == null || pc.ParryCooldownLeft > 0f) return false;
            var her = _target.GetComponent<Combatant>();
            if (her != null && her.IsDead) return false;
            Vector3 gap = _target.position - transform.position; gap.y = 0f;
            return gap.magnitude <= Data.AttackRange + 0.35f;
        }

        internal void ParryCueStepForTest(float t) => StepParryCue(t);
        internal void ParryCueResetForTest() => _cueFor = -99f;
        internal Transform TargetForTest => _target;
    }
}
