using UnityEngine;
using Morion.Data;

namespace Morion.Player
{
    // HMOTION_STRIDEPROUD: once her traveler's tunic has found its walking rhythm (PlayerController.Wayfarer), she
    // walks tall: her chest lifts and her chin comes up, growing with the rhythm, and it gives way to her ready
    // stance in a fight (fades by the guard weight). Bones only, no blend shapes. Numbers: HeroineMotionProfile.StrideProud*.
    public partial class HeroineMotion
    {
        float _proudW;
        [System.NonSerialized] public float? StrideRhythmOverride;   // self-tests: pretend the rhythm is this (0..1)

        public float StrideProudNow { get; private set; }   // weight applied this frame, 0..1

        // Rule: the pose's weight for a rhythm share, faded by her ready stance.
        public static float StrideProudTarget(bool enabled, float rhythm, float guardW)
            => enabled ? Mathf.Clamp01(rhythm) * (1f - Mathf.Clamp01(guardW)) : 0f;

        partial void StepStrideProud(float dt)
        {
            var P = Profile;
            float rhythm = StrideRhythmOverride ?? (_ctl != null ? _ctl.WayfarerShareNow : 0f);
            _proudW = Mathf.MoveTowards(_proudW, StrideProudTarget(P.StrideProudEnabled, rhythm, _guardW), dt * Mathf.Max(0.1f, P.StrideProudRate));
            StrideProudNow = _proudW;
            if (_proudW <= 1e-3f) return;
            float w = Mathf.SmoothStep(0f, 1f, _proudW);
            Transform chestBone = _spine2 != null ? _spine2 : _spine1;
            if (chestBone != null) chestBone.rotation = Quaternion.AngleAxis(-P.StrideProudChestDeg * w, Right) * chestBone.rotation;   // chest up
            if (_head != null) _head.rotation = Quaternion.AngleAxis(-P.StrideProudHeadDeg * w, Right) * _head.rotation;            // chin up
        }
    }
}
