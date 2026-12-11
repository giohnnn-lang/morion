using UnityEngine;
using Morion.Combat;
using Morion.Data;

namespace Morion.Player
{
    // Ready stance: when a living monster that has picked a target is close, she settles into a guard: the
    // pelvis sinks a little (the foot IK bends the knees to keep the feet down) and the chest leans in, the
    // head turning back so her gaze stays level. Full when standing, a share while moving or swinging; it
    // lingers a moment after the fight and eases out. Runs after the feet are measured, before the upper body.
    // Numbers: HeroineMotionProfile.Guard.
    public partial class HeroineMotion
    {
        float _guardW, _guardScanT, _guardSeenT = -100f, _guardPeak, _guardAir;
        bool _guardWasEngaged;

        public float GuardWeight => _guardW;
        public float GuardDrop { get; private set; }
        public bool GuardEngaged => Time.time - _guardSeenT <= Profile.GuardLinger;
        [System.NonSerialized] public bool GuardEngagedForTest;
        [System.NonSerialized] public bool GuardIgnoreSceneForTest;   // self-test: real monsters do not count

        // Stance weight wanted now.
        public static float GuardTarget(bool engaged, bool grounded, bool dodging, bool attacking, float speed, HeroineMotionProfile P)
        {
            if (!engaged || !grounded || dodging) return 0f;
            if (attacking) return P.GuardInAttack;
            return speed > P.GuardStandSpeed ? P.GuardWhileMoving : 1f;
        }

        void ScanGuard()
        {
            var P = Profile;
            Vector3 me = _root.position;
            foreach (var m in Object.FindObjectsByType<MonsterAI>(FindObjectsSortMode.None))
            {
                if (m == null || m.Vanished || !m.isActiveAndEnabled || !m.HasTarget) continue;
                var c = m.GetComponent<Combatant>();
                if (c != null && c.IsDead) continue;
                Vector3 d = m.transform.position - me; d.y = 0f;
                if (d.sqrMagnitude <= P.GuardRange * P.GuardRange) { _guardSeenT = Time.time; return; }
            }
        }

        partial void StepGuard(float dt)
        {
            var P = Profile;
            GuardDrop = 0f;
            if (!P.GuardEnabled) { _guardW = 0f; return; }
            _guardScanT -= dt;
            if (_guardScanT <= 0f) { _guardScanT = 0.3f; if (!GuardIgnoreSceneForTest) ScanGuard(); }
            if (GuardEngagedForTest) _guardSeenT = Time.time;
            bool dodging = _ctl != null && _ctl.IsDodging;
            bool attacking = StateIs("Slash", "Attack2", "Cast", "Slash_fast", "Attack2_fast", "Cast_fast");
            bool engaged = GuardEngaged;
            _guardAir = _grounded ? 0f : _guardAir + dt;   // ignore the controller's one-frame grounded flicker
            float want = GuardTarget(engaged, _guardAir <= 0.2f, dodging, attacking, _speed, P);
            _guardW = Mathf.MoveTowards(_guardW, want, dt * (want > _guardW ? P.GuardInRate : P.GuardOutRate));
            if (engaged) _guardPeak = Mathf.Max(_guardPeak, _guardW);
            else if (_guardWasEngaged) { GuardEnded(_guardPeak); _guardPeak = 0f; }
            _guardWasEngaged = engaged;
            if (_guardW <= 1e-3f) return;
            float w = Mathf.SmoothStep(0f, 1f, _guardW);

            // Sink only as far as the foot IK can keep the feet on the ground.
            GuardDrop = P.GuardPelvisDrop * w * _ikWeight;
            if (GuardDrop > 0f) _hip.position -= Vector3.up * GuardDrop;

            float lean = P.GuardChestDeg * w;
            Vector3 right = Right;
            Transform chest = _spine2 != null ? _spine2 : _spine1;
            if (chest != null) chest.rotation = Quaternion.AngleAxis(lean, right) * chest.rotation;
            if (_head != null) _head.rotation = Quaternion.AngleAxis(-lean * P.GuardHeadKeep, right) * _head.rotation;
        }
    }
}
