using UnityEngine;
using Morion.Combat;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    // HMOTION_WINDBRACE: when the gusts pick up she braces against them, the same gusts the creatures lean with
    // (MonsterBounce.WindLean): her chest leans into where the wind comes from, her head tucks down a little and she
    // sways with each gust. It swells and settles with the gust and gives way to her ready stance in a fight (fades
    // by the guard weight). Bones only, no blend shapes. Numbers: HeroineMotionProfile.WindBrace*.
    public partial class HeroineMotion
    {
        float _windW, _windT;
        [System.NonSerialized] public float? WindGustOverride;   // self-tests: pretend the gust is this (0..1)

        public float WindBraceNow { get; private set; }   // weight applied this frame, 0..1

        // Rule: the brace weight for a gust, against the threshold, faded by her ready stance.
        public static float WindBraceTarget(bool enabled, float gust01, float from, float guardW)
            => enabled ? MonsterBounce.WindPush(gust01, from) * (1f - Mathf.Clamp01(guardW)) : 0f;

        partial void StepWindBrace(float dt)
        {
            var P = Profile;
            var L = Morion.UiSkin.Look;
            float gust = WindGustOverride ?? (WindDirector.Instance != null && L != null && L.WindEnabled ? WindDirector.Instance.Gust01 : 0f);
            _windW = Mathf.MoveTowards(_windW, WindBraceTarget(P.WindBraceEnabled, gust, P.WindBraceFrom, _guardW), dt * Mathf.Max(0.1f, P.WindBraceRate));
            WindBraceNow = _windW;
            if (_windW <= 1e-3f) { _windT = 0f; return; }
            _windT += dt;
            float w = Mathf.SmoothStep(0f, 1f, _windW);
            Vector3 into = -MonsterBounce.WindWorld;   // where the wind comes from
            Vector3 axis = Vector3.Cross(Vector3.up, into);
            float sway = Mathf.Sin(_windT * Mathf.Max(0.05f, P.WindBraceSwayHz) * Mathf.PI * 2f) * P.WindBraceSwayDeg;
            float chest = (P.WindBraceChestDeg + sway) * w;
            Transform chestBone = _spine2 != null ? _spine2 : _spine1;
            if (chestBone != null && axis.sqrMagnitude > 1e-6f) chestBone.rotation = Quaternion.AngleAxis(chest, axis.normalized) * chestBone.rotation;
            if (_head != null) _head.rotation = Quaternion.AngleAxis(P.WindBraceHeadDeg * w, Right) * _head.rotation;
        }
    }
}
