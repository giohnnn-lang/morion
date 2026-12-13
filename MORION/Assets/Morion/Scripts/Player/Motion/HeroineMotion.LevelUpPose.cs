using UnityEngine;
using Morion.Combat;
using Morion.Data;

namespace Morion.Player
{
    // HMOTION_LEVELUP: when she levels up (LevelUpFx plays), a beat later she gathers in for a moment (chest folds,
    // shoulders drop), then opens up into the rising light: chest arched back, chin up to it, shoulders lifted and
    // drawn back; she holds it, then lets it go with a pleased exhale that settles her shoulders a touch below rest.
    // Moving off, dodging, leaving the ground or a hit cuts it short. Numbers: HeroineMotionProfile.LevelUpPose.
    public partial class HeroineMotion
    {
        int _lvlPlaysSeen = -1;
        float _lvlDue = -1f, _lvlT = -1f;
        bool _lvlHeardForTest;

        public int LevelUpPoses { get; private set; }
        public int LevelUpCuts { get; private set; }
        public float LevelUpAmount { get; private set; }   // the open-up weight this frame (0..1)
        public bool LevelUpPending => _lvlDue >= 0f;

        // u = 0..1 over the pose. Gather: a quick dip in before the rise.
        public static float LevelUpGather(float u)
        {
            if (u <= 0f || u >= 0.24f) return 0f;
            return u < 0.12f ? Mathf.SmoothStep(0f, 1f, u / 0.12f) : Mathf.SmoothStep(1f, 0f, (u - 0.12f) / 0.12f);
        }

        // Open up: rises from 0.18 to full by 0.36, holds to 0.72, settles by 0.92.
        public static float LevelUpRise(float u)
        {
            if (u <= 0.18f || u >= 0.92f) return 0f;
            if (u < 0.36f) return Mathf.SmoothStep(0f, 1f, (u - 0.18f) / 0.18f);
            if (u < 0.72f) return 1f;
            return Mathf.SmoothStep(1f, 0f, (u - 0.72f) / 0.2f);
        }

        // The exhale: a soft dip after the hold, gone by the end.
        public static float LevelUpExhale(float u)
        {
            if (u <= 0.76f || u >= 1f) return 0f;
            return Mathf.Sin((u - 0.76f) / 0.24f * Mathf.PI);
        }

        partial void StepLevelUpPose(float dt)
        {
            LevelUpAmount = 0f;
            var P = Profile;
            var fx = LevelUpFx.Instance;
            int plays = fx != null ? fx.Plays : 0;
            if (_lvlPlaysSeen < 0) _lvlPlaysSeen = plays;
            if (plays != _lvlPlaysSeen || _lvlHeardForTest)
            {
                _lvlPlaysSeen = plays; _lvlHeardForTest = false;
                if (P.LevelUpPoseEnabled && (_body == null || !_body.IsDead)) _lvlDue = Time.time + Mathf.Max(0f, P.LevelUpPoseDelay);
            }
            if (_lvlDue >= 0f && Time.time >= _lvlDue) { _lvlDue = -1f; _lvlT = 0f; LevelUpPoses++; }
            if (_lvlT < 0f) return;
            if (!P.LevelUpPoseEnabled || !_grounded || _speed > P.LevelUpMaxSpeed || (_ctl != null && _ctl.IsDodging)) { CutLevelUp(); return; }
            _lvlT += dt;
            float u = _lvlT / Mathf.Max(0.4f, P.LevelUpPoseSeconds);
            if (u >= 1f) { _lvlT = -1f; return; }

            float gather = LevelUpGather(u), rise = LevelUpRise(u), exhale = LevelUpExhale(u);
            LevelUpAmount = rise;
            Vector3 up = Vector3.up, right = Right;
            float chest = rise * P.LevelUpArchDeg - gather * P.LevelUpGatherDeg;           // + = arch back
            float chin = rise * P.LevelUpChinDeg - gather * P.LevelUpGatherDeg * 0.5f;     // + = look up
            float shoulder = rise * P.LevelUpShoulderDeg - gather * P.LevelUpGatherDeg * 0.6f - exhale * P.LevelUpExhaleDeg;
            Transform chestBone = _spine2 != null ? _spine2 : _spine1;
            if (chestBone != null) chestBone.rotation = Quaternion.AngleAxis(-chest, right) * chestBone.rotation;
            if (_head != null) _head.rotation = Quaternion.AngleAxis(-chin, right) * _head.rotation;
            if (_lClav != null) _lClav.rotation = Quaternion.AngleAxis(shoulder, Vector3.Cross(-right, up)) * _lClav.rotation;
            if (_rClav != null) _rClav.rotation = Quaternion.AngleAxis(shoulder, Vector3.Cross(right, up)) * _rClav.rotation;
        }

        void CutLevelUp() { if (_lvlT >= 0f || _lvlDue >= 0f) LevelUpCuts++; _lvlDue = -1f; _lvlT = -1f; LevelUpAmount = 0f; }

        internal void LevelUpHeardForTest() { _lvlHeardForTest = true; }   // the next step hears a level-up
        internal void LevelUpClearForTest() { _lvlHeardForTest = false; _lvlDue = -1f; _lvlT = -1f; LevelUpAmount = 0f; var fx = LevelUpFx.Instance; _lvlPlaysSeen = fx != null ? fx.Plays : 0; }
    }
}
