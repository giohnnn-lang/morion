using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // COMBAT_AIRJUGGLE: a creature popped into the air by a heavy hit (MonsterAI.Launch) that she hits again before
    // it lands takes a share more damage and is knocked back up toward the top of its arc, so quick follow-ups keep
    // it aloft. Each air hit gets a word ("공중 2연타!") and a spray of sparks. Only AirJuggleMax lifts per launch;
    // later air hits still land harder but no longer hold it up, so it always comes down. The backflip keeps its
    // own clock, so a lift never spins it backwards. Off in the automated runs (tests turn it on).
    // Numbers: CreatureMotionProfile.AirJuggle*.
    public partial class MonsterAI
    {
        internal static bool AirJuggleLiveForTest;
        internal static bool AirJuggleLive => AutoRuns || AirJuggleLiveForTest;

        int _ajLaunch = -1, _ajCount;
        public int AirHits { get; private set; }
        public int AirLifts { get; private set; }
        public int AirHitsThisLaunch => _ajLaunch == Launches ? _ajCount : 0;

        // ---- pure rules ----
        public static float AirHitMul(CreatureMotionProfile M) => M == null || !M.AirJuggleEnabled ? 1f : 1f + Mathf.Max(0f, M.AirJuggleBonus);
        // Where in its arc (0..1) a lift at k puts it: back toward the top by the lift share, never forward.
        public static float LiftTo(CreatureMotionProfile M, float k)
        {
            if (M == null || k <= 0.5f) return k;
            return Mathf.Lerp(k, 0.5f, Mathf.Clamp01(M.AirJuggleLift));
        }
        public static bool CanLift(CreatureMotionProfile M, int liftsSoFar) => M != null && liftsSoFar < Mathf.Max(0, M.AirJuggleMax);

        // Is it in the rising/falling part of a launch (not landing or dazed)?
        bool InLaunchAir(out float t, out float air)
        {
            t = 0f; air = 0f;
            var M = Motion;
            if (M == null || !Launching) return false;
            air = Mathf.Max(0.05f, M.LaunchAirSeconds);
            t = Time.time - _laStart;
            return t >= 0f && t < air;
        }

        // A blow is landing on it (Combatant.AirJuggle). Returns the damage multiplier; lifts it when it can.
        internal float AirHit()
        {
            var M = Motion;
            if (!AirJuggleLive || M == null || !M.AirJuggleEnabled || !InLaunchAir(out float t, out float air)) return 1f;
            if (_ajLaunch != Launches) { _ajLaunch = Launches; _ajCount = 0; }
            int lifted = AirLifts;
            if (CanLift(M, _ajCount))
            {
                float k = t / air, k2 = LiftTo(M, k);
                if (k2 < k) { _laStart = Time.time - k2 * air; AirLifts++; }
            }
            _ajCount++; AirHits++;
            Vector3 at = transform.position + Vector3.up * 1.0f;
            var hf = HitFeedback.Instance;
            if (hf != null && M.AirJuggleSparks > 0) hf.Burst(at, M.AirJuggleSparks, M.AirJuggleColor);
            if (!string.IsNullOrEmpty(M.AirJuggleText))
            {
                string word = M.AirJuggleText.Contains("{0}") ? string.Format(M.AirJuggleText, _ajCount + 1) : M.AirJuggleText;
                DamageNumber.Show(at + Vector3.up * 0.5f, word, DamageNumber.NumberKind.Crit);
            }
            return AirHitMul(M);
        }

        internal bool InLaunchAirForTest => InLaunchAir(out _, out _);
        internal float LaunchKForTest { get { InLaunchAir(out float t, out float air); return air > 0f ? t / air : 0f; } }
        internal void AgeLaunchForTest(float k) { var M = Motion; if (M != null && _laStart >= 0f) { float air = Mathf.Max(0.05f, M.LaunchAirSeconds); _laStart = Time.time - k * air; _laFlipStart = _laStart; } }
    }
}
