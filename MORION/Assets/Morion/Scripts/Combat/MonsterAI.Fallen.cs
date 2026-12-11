using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // When a monster falls, the others close by flinch: a quick squash and rear-back jolt, a turn toward the fallen
    // one and a moment's hesitation before they carry on. A monster mid-attack does not react. It reads the fight
    // better (each kill lands on the pack) and gives the player a beat. Numbers: CreatureMotionProfile.Fallen.
    public partial class MonsterAI
    {
        float _fallenStart = -99f;
        Vector3 _fallenAt;

        public int FallenFlinches { get; private set; }
        public bool FallenFlinching => _fallenStart >= 0f && Motion != null && Time.time - _fallenStart < Mathf.Max(0.05f, Motion.FallenFlinchSeconds);

        public static bool FallenFlinchDue(bool enabled, bool alive, bool attacking, float dist, float radius)
            => enabled && alive && !attacking && dist <= radius;

        // Pose at k = 0..1: jolt (squash, rear back) early, easing back to rest.
        public static void FallenPose(CreatureMotionProfile M, float k, out Vector3 scale, out float tilt)
        {
            k = Mathf.Clamp01(k);
            float j = k < 0.25f ? Mathf.Sin(k / 0.25f * Mathf.PI * 0.5f) : Mathf.Cos((k - 0.25f) / 0.75f * Mathf.PI * 0.5f);
            j = Mathf.Max(0f, j);
            float sq = M.FallenFlinchSquash * j;
            scale = new Vector3(1f + sq * 0.6f, 1f - sq, 1f + sq * 0.6f);
            tilt = -M.FallenFlinchTiltDeg * j;
        }

        internal void FallenFlinchForTest(Vector3 at) => StartFallenFlinch(at);

        void StartFallenFlinch(Vector3 at)
        {
            _fallenStart = Time.time;
            _fallenAt = at;
            FallenFlinches++;
        }

        // From HandleDeath: tell the monsters close by.
        partial void OnFell()
        {
            Vector3 here = transform.position;
            foreach (var other in FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
            {
                if (other == null || other == this || other.Vanished || !other.isActiveAndEnabled || other.Motion == null) continue;
                var c = other.GetComponent<Combatant>();
                Vector3 d = other.transform.position - here; d.y = 0f;
                if (FallenFlinchDue(other.Motion.FallenFlinchEnabled, c == null || !c.IsDead, other.Attacking, d.magnitude, other.Motion.FallenFlinchRadius))
                    other.StartFallenFlinch(here);
            }
        }

        // Called each frame after StepGiveUp; true while the flinch holds the monster in place.
        bool StepFallen()
        {
            if (!FallenFlinching) return false;
            var M = Motion;
            float k = (Time.time - _fallenStart) / Mathf.Max(0.05f, M.FallenFlinchSeconds);
            FallenPose(M, k, out var s, out var t);
            SetPose(5, Vector3.zero, s, t);
            Vector3 to = _fallenAt - transform.position; to.y = 0f;
            if (to.sqrMagnitude > 0.01f) Face(to);
            _moveVel = Vector3.Lerp(_moveVel, Vector3.zero, 1f - Mathf.Exp(-12f * Time.deltaTime));
            if (_cc != null && _cc.enabled) _cc.Move(_moveVel * Time.deltaTime);
            return true;
        }
    }
}
