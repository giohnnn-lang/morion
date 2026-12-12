using UnityEngine;
using Morion.Data;
using Morion.Combat;

namespace Morion.Player
{
    // HMOTION_JUSTGLANCE: on a perfect dodge (Combat/JustDodge) she snaps her head toward the creature that bit at her,
    // her chest following part of the way and leaning back from it, then eases out (the startle curve). It runs on real
    // time because the world is slowed meanwhile. Eyes are left alone. Numbers: HeroineMotionProfile.JustGlance.
    public partial class HeroineMotion
    {
        int _perfectsSeen = -1;
        float _justT = -1f, _justYaw;

        public int JustGlances { get; private set; }
        public float JustGlanceAmount { get; private set; }   // 0..1 this frame
        public float JustHeadYawNow { get; private set; }     // degrees turned this frame (+ = to her right)

        // Signed flat angle from her facing to the attacker, clamped to the most she turns (+ = to her right).
        public static float JustYawTo(Vector3 fwd, Vector3 toFoe, float maxDeg)
        {
            fwd.y = 0f; toFoe.y = 0f;
            if (fwd.sqrMagnitude < 1e-6f || toFoe.sqrMagnitude < 1e-6f) return 0f;
            float a = Vector3.SignedAngle(fwd, toFoe, Vector3.up);
            return Mathf.Clamp(a, -Mathf.Abs(maxDeg), Mathf.Abs(maxDeg));
        }

        internal void JustGlanceForTest(Vector3 from) => StartJustGlance(from);

        void StartJustGlance(Vector3 from)
        {
            _justT = 0f;
            _justYaw = JustYawTo(Fwd, from - _root.position, Profile.JustGlanceMaxDeg);
            JustGlances++;
        }

        partial void StepJustGlance(float dt)
        {
            var P = Profile;
            JustGlanceAmount = 0f; JustHeadYawNow = 0f;
            int now = JustDodge.Perfects;
            if (_perfectsSeen < 0) _perfectsSeen = now;
            if (now != _perfectsSeen)
            {
                _perfectsSeen = now;
                var her = JustDodge.LastBody;
                if (P.JustGlanceEnabled && her != null && _ctl != null && her.gameObject == _ctl.gameObject) StartJustGlance(JustDodge.LastFrom);
            }
            if (_justT < 0f) return;
            _justT += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            float u = _justT / Mathf.Max(0.05f, P.JustGlanceSeconds);
            if (u >= 1f) { _justT = -1f; return; }
            float k = StartleCurve(u);
            JustGlanceAmount = k;
            Vector3 up = Vector3.up, right = Right;
            Transform chestBone = _spine2 != null ? _spine2 : _spine1;
            float chestYaw = _justYaw * Mathf.Clamp01(P.JustGlanceChestShare) * k;
            if (chestBone != null)
                chestBone.rotation = Quaternion.AngleAxis(chestYaw, up) * Quaternion.AngleAxis(-P.JustGlanceLeanDeg * k, right) * chestBone.rotation;
            if (_head != null)
            {
                float headYaw = _justYaw * k - chestYaw;   // the chest already carries part of the turn
                _head.rotation = Quaternion.AngleAxis(headYaw, up) * _head.rotation;
            }
            JustHeadYawNow = _justYaw * k;
        }
    }
}
