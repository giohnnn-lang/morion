using UnityEngine;
using Morion.Data;

namespace Morion.Player
{
    // HMOTION_BLADEADMIRE: the moment her iron longsword climbs to full heat (PlayerController.IronTemper) she gives
    // it a quick pleased glance: her head turns toward her sword hand and tips down, her chest turning a little with
    // it, then she looks back up. Once each time the blade reaches full heat (it has to cool below it before the next
    // glance). Game time, so hit stop holds the pose. Bones only, no blend shapes. Numbers: HeroineMotionProfile.BladeAdmire*.
    public partial class HeroineMotion
    {
        float _baT = -1f;
        bool _baWasFull;
        internal float? AdmireHeatForTest;   // self-tests: pretend the blade is this hot
        public int BladeAdmires { get; private set; }
        public bool BladeAdmiring => _baT >= 0f;
        public float BladeAdmireYawNow { get; private set; }

        // Rule over the glance's progress k (0..1): in fast, held, back out; 0 at both ends.
        public static float BladeAdmireShape(float k)
        {
            if (k <= 0f || k >= 1f) return 0f;
            if (k < 0.2f) return Mathf.SmoothStep(0f, 1f, k / 0.2f);
            if (k < 0.6f) return 1f;
            return Mathf.SmoothStep(1f, 0f, (k - 0.6f) / 0.4f);
        }

        partial void StepBladeAdmire(float dt)
        {
            var P = Profile;
            float heat = AdmireHeatForTest ?? (_ctl != null ? _ctl.TemperShare : 0f);
            bool full = P != null && heat >= P.BladeAdmireAt;
            if (full && !_baWasFull && P.BladeAdmireEnabled && (_body == null || !_body.IsDead)) { _baT = 0f; BladeAdmires++; }
            _baWasFull = full;
            if (_baT < 0f) { BladeAdmireYawNow = 0f; return; }
            float len = Mathf.Max(0.1f, P.BladeAdmireSeconds);
            _baT += dt;
            float k = _baT / len;
            if (!P.BladeAdmireEnabled || k >= 1f) { _baT = -1f; BladeAdmireYawNow = 0f; return; }
            float s = BladeAdmireShape(k);
            BladeAdmireYawNow = P.BladeAdmireYawDeg * s;   // + turns her face toward her right (sword) hand
            Transform chestBone = _spine2 != null ? _spine2 : _spine1;
            if (chestBone != null) chestBone.rotation = Quaternion.AngleAxis(P.BladeAdmireChestDeg * s, Vector3.up) * chestBone.rotation;
            if (_head != null)
                _head.rotation = Quaternion.AngleAxis(P.BladeAdmirePitchDeg * s, Right) * Quaternion.AngleAxis(BladeAdmireYawNow, Vector3.up) * _head.rotation;
        }

        internal void BladeAdmireClearForTest() { _baT = -1f; BladeAdmireYawNow = 0f; }
    }
}
