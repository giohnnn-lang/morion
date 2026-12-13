using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // MMOTION_LAUNCH: a heavy skill hit pops the creature into the air: it rises in an arc and flips over backwards
    // (stretched as it goes up), lands with a squash and a puff of dust, then wobbles dazed for a moment before it
    // carries on. Its knockback still carries it back along the hit. Not the boss, not while charging, slamming,
    // lobbing or frozen. Pose source 18. Numbers: CreatureMotionProfile.Launch*.
    public partial class MonsterAI
    {
        float _laStart = -1f, _laReadyAt = -99f, _laFlipStart = -1f;   // the flip keeps its own clock (MonsterAI.AirJuggle lifts move _laStart back)
        bool _laLanded;

        public bool Launching => _laStart >= 0f && (_body == null || !_body.IsDead);
        public int Launches { get; private set; }
        public int LaunchesDone { get; private set; }

        // Pure rules: height and flip at share k (0..1) of the time in the air; the whole length of a launch.
        public static float LaunchHeightAt(float k, float height) => k <= 0f || k >= 1f ? 0f : 4f * height * k * (1f - k);
        public static float LaunchFlipAt(float k, float spin)
        {
            k = Mathf.Clamp01(k);
            float e = k * k * (3f - 2f * k);
            return -spin * e;
        }
        public static float LaunchSeconds(CreatureMotionProfile M)
            => Mathf.Max(0.05f, M.LaunchAirSeconds) + Mathf.Max(0f, M.LaunchLandSeconds) + Mathf.Max(0f, M.LaunchDazeSeconds);

        // A heavy hit landed (SkillCaster). True when it took off.
        public bool TryLaunch()
        {
            var M = Motion;
            if (M == null || !M.LaunchEnabled || _body == null || _body.IsDead || Vanished) return false;
            if (Heavy || FreezeBusy || FrozenNow || Launching || Time.time < _laReadyAt) return false;
            if (Feinting) EndFeint(false);
            if (Flanking) EndFlank(false);
            if (SporeNow != SporePhase.None) EndSporePuff();
            _attackStart = -1f; _moveVel = Vector3.zero;
            _laStart = Time.time; _laFlipStart = _laStart; _laLanded = false;
            _laReadyAt = Time.time + Mathf.Max(0f, M.LaunchCooldown);
            Launches++;
            return true;
        }

        // Called early each frame; true while it is in the air, landing or dazed (Update stops there).
        bool StepLaunch()
        {
            if (_laStart < 0f) return false;
            var M = Motion;
            float t = Time.time - _laStart;
            float air = Mathf.Max(0.05f, M.LaunchAirSeconds), land = Mathf.Max(0f, M.LaunchLandSeconds), daze = Mathf.Max(0f, M.LaunchDazeSeconds);
            _moveVel = Vector3.zero;
            if (t < air)
            {
                float k = t / air;
                float up = Mathf.Clamp01(1f - 2f * k) * M.LaunchStretch;   // stretched on the way up, round at the top
                SetPose(18, new Vector3(0f, LaunchHeightAt(k, M.LaunchHeight), 0f), new Vector3(1f - up * 0.5f, 1f + up, 1f - up * 0.5f),
                        Mathf.DeltaAngle(0f, LaunchFlipAt(Mathf.Max(k, (Time.time - _laFlipStart) / air), M.LaunchSpinDeg)));
                return true;
            }
            if (!_laLanded)
            {
                _laLanded = true;
                var mb = GetComponent<MonsterBounce>();
                if (mb != null) mb.LaunchLandFx();
            }
            if (t < air + land)
            {
                float w = land > 0f ? 1f - (t - air) / land : 0f;
                float sq = Mathf.Clamp(M.LaunchLandSquash, 0f, 0.6f) * w * w;
                SetPose(18, Vector3.zero, new Vector3(1f + sq * 0.6f, 1f - sq, 1f + sq * 0.6f), 0f);
                return true;
            }
            if (t < air + land + daze)
            {
                float d = (t - air - land) / Mathf.Max(0.01f, daze);
                float wob = Mathf.Sin((t - air - land) * M.LaunchDazeHz * Mathf.PI * 2f) * M.LaunchDazeDeg * (1f - d);
                SetPose(18, Vector3.zero, Vector3.one, wob);
                return true;
            }
            EndLaunch();
            return false;
        }

        void EndLaunch()
        {
            _laStart = -1f;
            _staggerUntil = -1f;   // the launch was its reaction to the hit
            LaunchesDone++;
            ResetPose();
        }

        internal bool RunsForTest => _target != null && Data != null && _body != null && !_body.IsDead && !Vanished;
        internal void ClearLaunchForTest() { _laStart = -1f; _laReadyAt = -99f; }
    }
}
