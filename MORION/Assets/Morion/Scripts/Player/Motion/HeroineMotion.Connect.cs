using UnityEngine;
using Morion.Combat;
using Morion.Core;
using Morion.Data;

namespace Morion.Player
{
    // When her swing lands on a monster, the blow kicks back into her: the chest tips back a few degrees on a
    // spring and settles, harder on a critical, a kill or the finisher. Once per swing. Game time, so the hit
    // stop holds it at the moment of contact and it springs out after. Numbers: HeroineMotionProfile.Connect.
    public partial class HeroineMotion
    {
        Spring _connect;
        float _connectSwingT = -99f;
        bool _connectUsed = true, _connectFinisher;

        public float ConnectValue => _connect.Value;
        public int Connects { get; private set; }

        // Does a monster hurt `since` seconds after her swing started count as her blade landing?
        public static bool ConnectDue(bool enabled, bool used, float since, float window, float dist, float range)
            => enabled && !used && since >= 0f && since <= window && dist <= range;

        public static float ConnectPeak(HeroineMotionProfile P, bool crit, bool killed, bool finisher)
            => P.ConnectDeg * (crit ? P.ConnectCritMul : 1f) * (killed ? P.ConnectKillMul : 1f) * (finisher ? P.ConnectFinisherMul : 1f);

        partial void EnableConnect()
        {
            Combatant.AnyDamaged -= ConnectDamaged;
            Combatant.AnyDamaged += ConnectDamaged;
            if (_ctl != null) { _ctl.Swung -= ConnectSwung; _ctl.Swung += ConnectSwung; }
        }

        partial void DisableConnect()
        {
            Combatant.AnyDamaged -= ConnectDamaged;
            if (_ctl != null) _ctl.Swung -= ConnectSwung;
        }

        void ConnectSwung(int swing) { _connectSwingT = Time.time; _connectUsed = false; _connectFinisher = swing == 2; }

        void ConnectDamaged(Combatant c, float dmg, bool crit, bool killed)
        {
            var P = Profile;
            if (P == null || c == null || c.IsPlayer || dmg <= 0f || _root == null) return;
            if (_body != null && _body.IsDead) return;
            Vector3 d = c.transform.position - _root.position; d.y = 0f;
            if (!ConnectDue(P.ConnectEnabled, _connectUsed, Time.time - _connectSwingT, P.ConnectWindow, d.magnitude, P.ConnectRange)) return;
            _connectUsed = true;
            _connect.Kick(ReactKickForPeak(ConnectPeak(P, crit, killed, _connectFinisher), P.ConnectHz, P.ConnectDamping));
            Connects++;
        }

        partial void StepConnect(float dt)
        {
            var P = Profile;
            if (!P.ConnectEnabled || _spine1 == null) return;
            float v = _connect.Step(0f, P.ConnectHz, P.ConnectDamping, dt);
            if (Mathf.Abs(v) < 1e-3f) return;
            Vector3 right = Right;
            // +deg about Right tips the chest forward, so the kick back is -v.
            if (_spine2 != null)
            {
                _spine1.rotation = Quaternion.AngleAxis(-v * P.ConnectSpine1Share, right) * _spine1.rotation;
                _spine2.rotation = Quaternion.AngleAxis(-v * (1f - P.ConnectSpine1Share), right) * _spine2.rotation;
            }
            else _spine1.rotation = Quaternion.AngleAxis(-v, right) * _spine1.rotation;
            if (_head != null) _head.rotation = Quaternion.AngleAxis(v * P.ConnectHeadCounter, right) * _head.rotation;
        }

        // Self-test: as if a swing started now, then a monster at `c` was hurt.
        public void ConnectSwingForTest(int swing) => ConnectSwung(swing);
        public void ConnectHitForTest(Combatant c, bool crit, bool killed) => ConnectDamaged(c, 1f, crit, killed);
    }
}
