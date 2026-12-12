using UnityEngine;
using Morion.Data;

namespace Morion.Player
{
    // HMOTION_ULTPOSE: her body language for the ultimate (UltimateStrike). Through the gather she sinks at the hips,
    // folds her chest in, bows her head and draws her shoulders up, as if holding the power in; the moment it blooms
    // she lets go: the fold springs out (UltReleaseSeconds) into an arch, chest back and chin up, which eases away over
    // UltBloomSeconds. Real time, since the world is slowed meanwhile. Spine, head, shoulders and hips only; eyes are
    // left alone; the leg IK after it bends her knees for the sink. A self-test cast at a test point (no heroine) is
    // ignored. Numbers: HeroineMotionProfile.Ult*.
    public partial class HeroineMotion
    {
        UltimateStrike.Phase _ultSeen = UltimateStrike.Phase.Ready;
        float _ultBloomT = -1f, _ultHold;
        internal float? UltGatherForTest;   // self-test: behave as if gathering at this share

        public float UltGatherNow { get; private set; }   // 0..1 fold this frame
        public float UltBloomNow { get; private set; }    // 0..1 arch this frame
        public int UltBlooms { get; private set; }

        // Pure rules: how far folded at gather share u; the arch's rise and fall over the bloom (0 at both ends, 1 at peakAt).
        public static float UltGatherAmount(float u)
        {
            u = Mathf.Clamp01(u);
            return u * u * (3f - 2f * u);
        }
        public static float UltBloomCurve(float u, float peakAt)
        {
            if (u <= 0f || u >= 1f) return 0f;
            peakAt = Mathf.Clamp(peakAt, 0.05f, 0.9f);
            if (u < peakAt) return Mathf.Sin(u / peakAt * Mathf.PI * 0.5f);
            float c = Mathf.Cos((u - peakAt) / (1f - peakAt) * Mathf.PI * 0.5f);
            return c * c;
        }

        internal void UltBloomForTest() { _ultBloomT = 0f; UltBlooms++; }

        partial void StepUltPose(float dt)
        {
            var P = Profile;
            UltGatherNow = 0f; UltBloomNow = 0f;
            float rdt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            var u = UltimateStrike.Instance;
            float g = 0f;
            if (P.UltPoseEnabled && UltGatherForTest.HasValue) g = UltGatherAmount(UltGatherForTest.Value);
            else if (P.UltPoseEnabled && u != null && !u.CenterForTest.HasValue)
            {
                if (u.Now == UltimateStrike.Phase.Gather) g = UltGatherAmount(u.GatherShare);
                if (u.Now == UltimateStrike.Phase.Bloom && _ultSeen == UltimateStrike.Phase.Gather) { _ultBloomT = 0f; UltBlooms++; }
                _ultSeen = u.Now;
            }
            else _ultSeen = UltimateStrike.Phase.Ready;
            // the fold lets go quickly rather than in one frame
            _ultHold = g >= _ultHold ? g : Mathf.Max(g, _ultHold - rdt / Mathf.Max(0.01f, P.UltReleaseSeconds));
            float b = 0f;
            if (_ultBloomT >= 0f)
            {
                _ultBloomT += rdt;
                float bu = _ultBloomT / Mathf.Max(0.05f, P.UltBloomSeconds);
                if (bu >= 1f) _ultBloomT = -1f; else b = UltBloomCurve(bu, P.UltBloomPeakAt);
            }
            float f = _ultHold;
            UltGatherNow = f; UltBloomNow = b;
            if (f <= 1e-4f && b <= 1e-4f) return;
            Vector3 up = Vector3.up, right = Right;
            Transform chestBone = _spine2 != null ? _spine2 : _spine1;
            float chest = P.UltFoldDeg * f - P.UltArchDeg * b;   // + folds forward, - arches back
            if (chestBone != null) chestBone.rotation = Quaternion.AngleAxis(chest, right) * chestBone.rotation;
            if (_head != null) _head.rotation = Quaternion.AngleAxis(P.UltBowDeg * f - P.UltChinDeg * b, right) * _head.rotation;
            float shoulder = P.UltShoulderDeg * (f - 0.5f * b);
            if (_lClav != null) _lClav.rotation = Quaternion.AngleAxis(shoulder, Vector3.Cross(-right, up)) * _lClav.rotation;
            if (_rClav != null) _rClav.rotation = Quaternion.AngleAxis(shoulder, Vector3.Cross(right, up)) * _rClav.rotation;
            if (_hip != null && P.UltSink > 0f) _hip.position -= up * (P.UltSink * f);
        }
    }
}
