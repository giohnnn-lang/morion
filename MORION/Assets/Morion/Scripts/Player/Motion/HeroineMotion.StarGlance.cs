using UnityEngine;
using Morion.Combat;
using Morion.Data;

namespace Morion.Player
{
    // HMOTION_STARGLANCE: each time her star staff throws stardust up (PlayerController.StarStaff) she watches it:
    // her face tips up, chest arching a little, while it hangs in the air, and when it falls back round her feet
    // (StarStaffDelay later) her head dips to see it settle. Same up/down shape as the creatures' MMOTION_STARGAZE.
    // Game time, so hit stop holds the pose. Bones only, no blend shapes. Numbers: HeroineMotionProfile.StarGlance*.
    public partial class HeroineMotion
    {
        float _sglT = -1f, _sglRise = 0.7f;
        int _sglSeen = -1;
        public int StarGlances { get; private set; }
        public bool StarGlancing => _sglT >= 0f;
        public float StarGlanceHeadNow { get; private set; }   // + face up, - dipping

        internal void StarGlanceStartForTest(float rise) { _sglT = 0f; _sglRise = Mathf.Max(0.05f, rise); StarGlances++; }

        partial void StepStarGlance(float dt)
        {
            var P = Profile;
            int casts = _ctl != null ? _ctl.StarCasts : 0;
            if (_sglSeen < 0) _sglSeen = casts;
            if (casts != _sglSeen)
            {
                _sglSeen = casts;
                if (P != null && P.StarGlanceEnabled && (_body == null || !_body.IsDead))
                    StarGlanceStartForTest(_ctl != null ? _ctl.StarDelayForTest : 0.7f);
            }
            if (_sglT < 0f) { StarGlanceHeadNow = 0f; return; }
            float settle = Mathf.Max(0.05f, P.StarGlanceSettle);
            _sglT += dt;
            if (!P.StarGlanceEnabled || _sglT >= _sglRise + settle) { _sglT = -1f; StarGlanceHeadNow = 0f; return; }
            float up = MonsterBounce.StarGazeUp(_sglT, _sglRise), down = MonsterBounce.StarGazeDown(_sglT, _sglRise, settle);
            StarGlanceHeadNow = P.StarGlanceUpDeg * up - P.StarGlanceDownDeg * down;
            Transform chestBone = _spine2 != null ? _spine2 : _spine1;
            if (chestBone != null) chestBone.rotation = Quaternion.AngleAxis(-P.StarGlanceChestDeg * up, Right) * chestBone.rotation;
            if (_head != null) _head.rotation = Quaternion.AngleAxis(-StarGlanceHeadNow, Right) * _head.rotation;
        }

        internal void StarGlanceClearForTest() { _sglT = -1f; StarGlanceHeadNow = 0f; }
    }
}
