using UnityEngine;
using Morion.Combat;
using Morion.Data;

namespace Morion.Player
{
    // When the monster she is looking at falls, her gaze no longer jumps straight to the next one: it stays on the
    // fallen one for a moment (LookKillLinger) and then moves on. Numbers: HeroineMotionProfile.LookKill.
    public partial class HeroineMotion
    {
        Transform _killHeld;
        float _killSeenT = -99f;

        public int KillLooks { get; private set; }
        public bool HoldingKill => _killHeld != null && _lookTarget == _killHeld && Time.time - _killSeenT <= Profile.LookKillLinger;

        // Keep looking at a fallen target while it is still within the linger.
        public static bool KillHoldDue(bool enabled, bool targetFallen, float sinceFallen, float linger)
            => enabled && targetFallen && sinceFallen <= linger;

        partial void HoldKillTarget(ref bool hold)
        {
            var P = Profile;
            if (_lookTarget == null || !_lookTarget.gameObject.activeInHierarchy) { _killHeld = null; return; }
            var c = _lookTarget.GetComponent<Combatant>();
            bool fallen = c != null && !c.IsPlayer && c.IsDead;
            if (!fallen) { _killHeld = null; return; }
            if (_killHeld != _lookTarget) { _killHeld = _lookTarget; _killSeenT = Time.time; KillLooks++; }
            hold = KillHoldDue(P.LookKillEnabled, true, Time.time - _killSeenT, P.LookKillLinger);
        }
    }
}
