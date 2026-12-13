using UnityEngine;
using Morion.Combat;

namespace Morion.Player
{
    // HMOTION_COUNTERPOSE: when one of her blows lands as a counter (Combatant.Counter: a creature left open by a
    // missed charge, a slam or her parry) she drives through it: the chest pitches in and turns on through the
    // swing, the sword shoulder rolls forward and her head stays on the creature. It snaps in fast and settles out
    // slower, so the counter reads as her committing to the blow. Numbers: HeroineMotionProfile.CounterPose*.
    public partial class HeroineMotion
    {
        int _countersSeen = -1;
        float _cdT = 99f, _cdNow;
        public float CounterDriveNow => _cdNow;
        public int CounterDrives { get; private set; }

        // Rule: the drive's size `t` seconds after a counter: eased up to 1 over the first `rise` share of `seconds`,
        // then eased away to nothing by `seconds`.
        public static float CounterDriveAt(float t, float seconds, float rise)
        {
            if (seconds <= 0f || t < 0f || t >= seconds) return 0f;
            float up = Mathf.Clamp01(rise) * seconds;
            if (t < up) return Mathf.SmoothStep(0f, 1f, t / up);
            float k = 1f - (t - up) / Mathf.Max(1e-4f, seconds - up);
            return k * k;
        }

        void StartCounterDrive() { _cdT = 0f; CounterDrives++; }
        internal void CounterDriveForTest() => StartCounterDrive();

        partial void StepCounterPose(float dt)
        {
            var P = Profile;
            if (!P.CounterPoseEnabled) { _cdNow = 0f; _countersSeen = Combatant.CountersLanded; return; }
            if (_countersSeen < 0) _countersSeen = Combatant.CountersLanded;
            if (Combatant.CountersLanded != _countersSeen) { _countersSeen = Combatant.CountersLanded; StartCounterDrive(); }
            _cdT += dt;
            _cdNow = CounterDriveAt(_cdT, P.CounterPoseSeconds, P.CounterPoseRise);
            if (_cdNow <= 0.001f) return;
            float d = _cdNow;
            Vector3 up = Vector3.up, right = Right;
            Transform chestBone = _spine2 != null ? _spine2 : _spine1;
            if (chestBone != null)
            {
                chestBone.rotation = Quaternion.AngleAxis(P.CounterTwistDeg * d, up) * chestBone.rotation;
                chestBone.rotation = Quaternion.AngleAxis(P.CounterLeanDeg * d, right) * chestBone.rotation;
            }
            if (_head != null) _head.rotation = Quaternion.AngleAxis(-P.CounterTwistDeg * Mathf.Clamp01(P.CounterHeadHold) * d, up) * _head.rotation;
            if (_rClav != null) _rClav.rotation = Quaternion.AngleAxis(P.CounterShoulderDeg * d, right) * _rClav.rotation;
        }
    }
}
