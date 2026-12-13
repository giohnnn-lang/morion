using UnityEngine;
using Morion.Combat;
using Morion.Data;

namespace Morion.Player
{
    // HMOTION_BLOOMBASK: while she stands on the blessed patch her heal leaves (SkillCaster.HealBloom), she basks in
    // its warm light: her face tips up a little and her chest lifts, easing in as she steps on and out as she steps
    // off or the patch fades. Same easing rule as the creatures' MMOTION_BLOOMLULL. Game time, so hit stop holds the
    // pose. Bones only, no blend shapes. Numbers: HeroineMotionProfile.BloomBask*.
    public partial class HeroineMotion
    {
        SkillCaster _bbCaster;
        float _bbAmp;
        internal bool? BaskOnForTest;   // self-tests: pretend she is (or is not) on the patch
        public float BloomBaskAmpNow => _bbAmp;
        public float BloomBaskHeadNow { get; private set; }   // + face up (deg)

        partial void StepBloomBask(float dt)
        {
            var P = Profile;
            if (_bbCaster == null) _bbCaster = GetComponent<SkillCaster>();
            bool on = BaskOnForTest ?? (_bbCaster != null && _bbCaster.OnBloomAt(transform.position));
            on &= P != null && P.BloomBaskEnabled && (_body == null || !_body.IsDead);
            _bbAmp = MonsterBounce.BloomLullStep(_bbAmp, on ? 1f : 0f, dt, P != null ? P.BloomBaskEase : 0.6f);
            if (_bbAmp <= 0f || P == null) { _bbAmp = 0f; BloomBaskHeadNow = 0f; return; }
            float a = Mathf.SmoothStep(0f, 1f, _bbAmp);
            BloomBaskHeadNow = P.BloomBaskHeadDeg * a;
            Transform chestBone = _spine2 != null ? _spine2 : _spine1;
            if (chestBone != null) chestBone.rotation = Quaternion.AngleAxis(-P.BloomBaskChestDeg * a, Right) * chestBone.rotation;   // - lifts back
            if (_head != null) _head.rotation = Quaternion.AngleAxis(-BloomBaskHeadNow, Right) * _head.rotation;              // - face up
        }

        internal void BloomBaskClearForTest() { _bbAmp = 0f; BloomBaskHeadNow = 0f; }
    }
}
