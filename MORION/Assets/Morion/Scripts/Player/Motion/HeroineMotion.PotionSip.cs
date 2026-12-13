using UnityEngine;
using Morion.Data;

namespace Morion.Player
{
    // HMOTION_POTIONSIP: when she drinks a potion (PlayerController.PotionUsed) she tips her head back for the swig,
    // her chest arching a little with it, then comes forward into a satisfied little nod. Game time, so hit stop
    // holds the pose. Bones only, no blend shapes. Numbers: HeroineMotionProfile.PotionSip*.
    public partial class HeroineMotion
    {
        float _sipT = -1f;
        bool _sipHooked;
        public int PotionSips { get; private set; }
        public bool PotionSipping => _sipT >= 0f;
        public float PotionSipHeadNow { get; private set; }   // degrees back (+) or forward (-) applied this frame

        // Rules over the sip's progress k (0..1): the swig's share (up fast, held, back down by 3/4) and the nod's
        // share (a bump in the last quarter), both 0 at the start and the end.
        public static float PotionSipSwig(float k)
        {
            if (k <= 0f || k >= 0.75f) return 0f;
            if (k < 0.2f) return Mathf.SmoothStep(0f, 1f, k / 0.2f);
            if (k < 0.5f) return 1f;
            return Mathf.SmoothStep(1f, 0f, (k - 0.5f) / 0.25f);
        }
        public static float PotionSipNod(float k) => k <= 0.7f || k >= 1f ? 0f : Mathf.Sin(Mathf.PI * (k - 0.7f) / 0.3f);

        void OnPotionSip(PlayerController who, bool red, float restored)
        {
            if (this == null) { PlayerController.PotionUsed -= OnPotionSip; return; }
            if (who == null || who != _ctl) return;
            StartPotionSip();
        }

        void StartPotionSip()
        {
            var P = Profile;
            if (P == null || !P.PotionSipEnabled || (_body != null && _body.IsDead)) return;
            _sipT = 0f;
            PotionSips++;
        }

        partial void StepPotionSip(float dt)
        {
            if (!_sipHooked) { PlayerController.PotionUsed += OnPotionSip; _sipHooked = true; }
            if (_sipT < 0f) { PotionSipHeadNow = 0f; return; }
            var P = Profile;
            float len = Mathf.Max(0.1f, P.PotionSipSeconds);
            _sipT += dt;
            float k = _sipT / len;
            if (!P.PotionSipEnabled || k >= 1f) { _sipT = -1f; PotionSipHeadNow = 0f; return; }
            float swig = PotionSipSwig(k), nod = PotionSipNod(k);
            PotionSipHeadNow = P.PotionSipHeadDeg * swig - P.PotionSipNodDeg * nod;
            Transform chestBone = _spine2 != null ? _spine2 : _spine1;
            if (chestBone != null) chestBone.rotation = Quaternion.AngleAxis(-P.PotionSipChestDeg * swig, Right) * chestBone.rotation;
            if (_head != null) _head.rotation = Quaternion.AngleAxis(-PotionSipHeadNow, Right) * _head.rotation;
        }

        internal void PotionSipForTest(PlayerController who) => OnPotionSip(who, true, 10f);
        internal void PotionSipClearForTest() { _sipT = -1f; PotionSipHeadNow = 0f; }
    }
}
