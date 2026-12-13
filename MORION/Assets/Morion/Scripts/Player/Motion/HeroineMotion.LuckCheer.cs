using UnityEngine;
using Morion.Data;

namespace Morion.Player
{
    // HMOTION_LUCKCHEER: when her wooden sword's lucky blow lands (PlayerController.NoviceLuck) she is delighted: her
    // chest lifts back a little and her head gives a happy side-to-side wiggle, then she settles. Same in/hold/out
    // envelope as HMOTION_BLADEADMIRE. Game time, so hit stop holds the pose. Bones only, no blend shapes.
    // Numbers: HeroineMotionProfile.LuckCheer*.
    public partial class HeroineMotion
    {
        float _lcT = -1f;
        int _lcSeen = -1;
        internal int? LuckSwingsForTest;   // self-tests: pretend this many lucky swings have landed
        public int LuckCheers { get; private set; }
        public bool LuckCheering => _lcT >= 0f;
        public float LuckCheerTiltNow { get; private set; }   // head side tilt (deg)
        public float LuckCheerLeanNow { get; private set; }   // chest lean back (deg)

        // Rule: the head wiggle at progress k (0..1) with `wiggles` side-to-side swings, inside the envelope.
        public static float LuckCheerTilt(float k, float wiggles) => BladeAdmireShape(k) * Mathf.Cos(2f * Mathf.PI * Mathf.Max(0f, wiggles) * k);

        partial void StepLuckCheer(float dt)
        {
            var P = Profile;
            int n = LuckSwingsForTest ?? (_ctl != null ? _ctl.LuckySwings : 0);
            if (_lcSeen < 0) _lcSeen = n;
            if (n != _lcSeen)
            {
                bool more = n > _lcSeen;
                _lcSeen = n;
                if (more && P != null && P.LuckCheerEnabled && (_body == null || !_body.IsDead)) { _lcT = 0f; LuckCheers++; }
            }
            if (_lcT < 0f) { LuckCheerTiltNow = 0f; LuckCheerLeanNow = 0f; return; }
            float len = Mathf.Max(0.1f, P.LuckCheerSeconds);
            _lcT += dt;
            float k = _lcT / len;
            if (!P.LuckCheerEnabled || k >= 1f) { _lcT = -1f; LuckCheerTiltNow = 0f; LuckCheerLeanNow = 0f; return; }
            LuckCheerTiltNow = P.LuckCheerTiltDeg * LuckCheerTilt(k, P.LuckCheerWiggles);
            LuckCheerLeanNow = P.LuckCheerLeanDeg * BladeAdmireShape(k);
            Transform chestBone = _spine2 != null ? _spine2 : _spine1;
            if (chestBone != null) chestBone.rotation = Quaternion.AngleAxis(-LuckCheerLeanNow, Right) * chestBone.rotation;   // - leans back
            if (_head != null) _head.rotation = Quaternion.AngleAxis(LuckCheerTiltNow, Fwd) * _head.rotation;
        }

        internal void LuckCheerClearForTest() { _lcT = -1f; LuckCheerTiltNow = 0f; LuckCheerLeanNow = 0f; }
    }
}
