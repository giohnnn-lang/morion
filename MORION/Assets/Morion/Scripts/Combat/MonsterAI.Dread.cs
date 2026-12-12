using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // MMOTION_ULTDREAD: while her ultimate gathers (Player.UltimateStrike, Gather phase), a creature within its reach
    // stops whatever it was doing, turns to face her and cowers: crouched low and wide, leaning back, trembling (the
    // shake runs in real time so it reads through the slow motion). The bloom then strikes it as usual; one the bloom
    // does not reach straightens up when the gather ends. Not the boss, not mid-charge, slam or volley. Pose source 19.
    // Numbers: CreatureMotionProfile.Dread*.
    public partial class MonsterAI
    {
        bool _dreading;
        public bool Dreading => _dreading && (_body == null || !_body.IsDead);
        public int Dreads { get; private set; }
        internal Vector3? DreadCenterForTest;   // self-test: behave as if the ultimate were gathering here
        internal float DreadShareForTest = 1f;

        // Pure rules: in reach of the ultimate gathering at `center`; how cowed at gather share `share`.
        public static bool DreadInReach(Vector3 at, Vector3 center, float ultRadius, float share)
        {
            Vector3 d = at - center; d.y = 0f;
            float r = Mathf.Max(0f, ultRadius) * Mathf.Max(0f, share);
            return r > 0f && d.sqrMagnitude <= r * r;
        }
        public static float DreadAmount(float gatherShare, float onset)
        {
            float k = onset <= 0f ? 1f : Mathf.Clamp01(gatherShare / onset);
            return k * k * (3f - 2f * k);
        }

        // Called early each frame; true while it cowers (Update stops there).
        bool StepDread()
        {
            var M = Motion;
            bool gathering = false; Vector3 center = Vector3.zero; float share = 0f;
            if (DreadCenterForTest.HasValue) { gathering = true; center = DreadCenterForTest.Value; share = DreadShareForTest; }
            else
            {
                var u = Morion.Player.UltimateStrike.Instance;
                if (u != null && u.Now == Morion.Player.UltimateStrike.Phase.Gather) { gathering = true; center = u.Center; share = u.GatherShare; }
            }
            bool due = gathering && M != null && M.DreadEnabled && !Heavy && !FreezeBusy
                       && DreadInReach(transform.position, center, Feel.UltRadius, M.DreadRadiusShare);
            if (!due)
            {
                if (_dreading) { _dreading = false; ResetPose(); }
                return false;
            }
            if (!_dreading)
            {
                _dreading = true; Dreads++;
                if (Feinting) EndFeint(false);
                if (Flanking) EndFlank(false);
                if (SporeNow != SporePhase.None) EndSporePuff();
                _attackStart = -1f;
            }
            _moveVel = Vector3.zero;
            Vector3 to = center - transform.position; to.y = 0f;
            if (to.sqrMagnitude > 0.001f)
            {
                Quaternion q = Quaternion.LookRotation(to) * ModelRotation;
                float udt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
                transform.rotation = Quaternion.Slerp(transform.rotation, q, 1f - Mathf.Exp(-Mathf.Max(0.1f, M.DreadTurnRate) * udt));
            }
            float k = DreadAmount(share, M.DreadOnsetShare);
            float shiver = Mathf.Sin(Time.unscaledTime * M.DreadShiverHz * Mathf.PI * 2f) * M.DreadShiverAmp * k;
            float c = Mathf.Clamp(M.DreadCrouch, 0f, 0.5f) * k, w = Mathf.Max(0f, M.DreadWiden) * k;
            SetPose(19, new Vector3(shiver, -M.DreadSink * k, 0f), new Vector3(1f + w, 1f - c, 1f + w), -M.DreadLeanDeg * k);
            return true;
        }
    }
}
