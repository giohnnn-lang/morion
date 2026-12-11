using UnityEngine;

namespace Morion.Player
{
    // Feet stay reachable. The foot targets are fixed on the ground before the upper body moves; the idle weight
    // shift and hip roll (Breath) and a hit shove (HitReact) then move the hip. With the legs almost straight at
    // idle, the side whose hip rises can end up a centimetre or so short of its planted foot, and the solver
    // leaves that foot hanging (PC: HMOTION_FEET err=3.1cm once). Just before the legs are solved, the pelvis
    // sinks by exactly the shortfall of the worse leg (capped by FootReachDropMax), so both feet touch down.
    public partial class HeroineMotion
    {
        public float LastReachDrop { get; private set; }

        // How far a hip at `hip` must come straight down so a leg of length `reach` touches `target` (0 if it already does).
        public static float ReachDrop(Vector3 hip, Vector3 target, float reach)
        {
            Vector3 d = target - hip;
            float flat2 = d.x * d.x + d.z * d.z;
            if (flat2 >= reach * reach) return 0f;                    // too far sideways to fix by sinking; leave it
            float lowest = -Mathf.Sqrt(reach * reach - flat2);        // lowest the target may sit under the hip
            return Mathf.Max(0f, lowest - d.y);
        }

        void SettleForReach()
        {
            LastReachDrop = 0f;
            var P = Profile;
            if (P.FootReachDropMax <= 0f || _ikWeight <= 1e-3f || _hip == null || _lThigh == null || _lCalf == null || _rThigh == null || _rCalf == null) return;
            float lReach = ((_lCalf.position - _lThigh.position).magnitude + (_lFoot.position - _lCalf.position).magnitude) * P.FootReachShare;
            float rReach = ((_rCalf.position - _rThigh.position).magnitude + (_rFoot.position - _rCalf.position).magnitude) * P.FootReachShare;
            float drop = Mathf.Max(ReachDrop(_lThigh.position, _lTarget, lReach), ReachDrop(_rThigh.position, _rTarget, rReach));
            drop = Mathf.Min(drop, P.FootReachDropMax) * _ikWeight;
            if (drop <= 1e-5f) return;
            _hip.position -= Vector3.up * drop;
            LastReachDrop = drop;
        }
    }
}
