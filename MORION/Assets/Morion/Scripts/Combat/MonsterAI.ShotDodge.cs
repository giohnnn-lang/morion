using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // MMOTION_SHOTDODGE: a nimble creature (the sidestep species) that sees one of her fireballs or bolts coming
    // straight at it may hop out of its path: to the side away from the shot's line, a short reaction after she
    // lets it go and well before it arrives. The hop is the sidestep's own (pose, evade window, quick counter-bite),
    // and while it is evading the shot neither homes in on it nor strikes it (SkillCaster), so a well-timed hop
    // really saves it. Never the boss; only while it is after her; not while busy; one roll per shot. No rolls in
    // the automated runs, where a test turns it on. Numbers: CreatureMotionProfile.ShotDodge*.
    public partial class MonsterAI
    {
        internal static bool ShotDodgeLiveForTest;
        internal static bool ShotDodgeLive => AutoRuns || ShotDodgeLiveForTest;

        float _shotDodgeAt = -1f;
        Vector3 _shotDodgeSide;
        public int ShotDodges { get; private set; }
        public bool ShotDodgePending => _shotDodgeAt >= 0f;

        // ---- pure rules ----
        // Is a creature at `pos` in the path of a shot from `origin` along `dir` (unit)? along = distance down the line.
        public static bool InShotLane(CreatureMotionProfile M, Vector3 origin, Vector3 dir, Vector3 pos, out float along, out float lateral)
        {
            Vector3 d = dir; d.y = 0f; Vector3 to = pos - origin; to.y = 0f;
            along = 0f; lateral = float.MaxValue;
            if (M == null || d.sqrMagnitude < 1e-6f) return false;
            d.Normalize();
            along = Vector3.Dot(to, d);
            lateral = (to - d * along).magnitude;
            return along > 0.5f && along <= Mathf.Max(0f, M.ShotDodgeRange) && lateral <= Mathf.Max(0f, M.ShotDodgeLane);
        }
        // Which way to hop: square to the shot's line, away from the side the line passes (either way when dead centre).
        public static Vector3 ShotDodgeDir(Vector3 dir, Vector3 origin, Vector3 pos, float tieBreak)
        {
            Vector3 d = dir; d.y = 0f;
            if (d.sqrMagnitude < 1e-6f) d = Vector3.forward;
            d.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, d);
            Vector3 to = pos - origin; to.y = 0f;
            float side = Vector3.Dot(to, right);
            float s = Mathf.Abs(side) > 0.05f ? Mathf.Sign(side) : (tieBreak < 0f ? -1f : 1f);
            return right * s;
        }
        // Seconds after the shot leaves before it hops: its reaction, but never later than a share of the flight time.
        public static float ShotDodgeDelay(CreatureMotionProfile M, float along, float speed)
        {
            if (M == null) return 0f;
            float arrive = along / Mathf.Max(0.1f, speed);
            return Mathf.Max(0f, Mathf.Min(Mathf.Max(0f, M.ShotDodgeReact), arrive * Mathf.Clamp(M.ShotDodgeReactShare, 0.1f, 0.9f)));
        }

        // Called by SkillCaster for every shot she lets go.
        public static void ShotLaunched(Vector3 origin, Vector3 dir, float speed)
        {
            if (!ShotDodgeLive) return;
            for (int i = Live.Count - 1; i >= 0; i--)
            {
                var ai = Live[i];
                if (ai != null) ai.ConsiderShot(origin, dir, speed, Random.value, Random.value);
            }
        }

        // Returns whether it will hop.
        internal bool ConsiderShot(Vector3 origin, Vector3 dir, float speed, float roll, float tieBreak)
        {
            var M = Motion;
            if (M == null || !M.ShotDodgeEnabled || Data == null || _body == null || _body.IsDead || Vanished || _target == null) return false;
            if (!SidestepSpecies(M, Data.Id) || Data.XPReward >= 100 || GetComponent<BossPulse>() != null) return false;
            if (Sidestepping || ShotDodgePending || _sideCd > 0f || _attackStart >= 0f || ChargeNow != ChargePhase.None || SlamNow != SlamPhase.None || Fleeing || FrozenNow || Launching || KnockedDown) return false;
            if (!InShotLane(M, origin, dir, transform.position, out float along, out _)) return false;
            if (roll >= Mathf.Clamp01(M.ShotDodgeChance)) return false;
            _shotDodgeSide = ShotDodgeDir(dir, origin, transform.position, tieBreak * 2f - 1f);
            _shotDodgeAt = Time.time + ShotDodgeDelay(M, along, speed);
            return true;
        }

        // Each frame from StepSidestep: hop once the reaction time is up.
        partial void ShotDodgeDue()
        {
            if (_shotDodgeAt < 0f || Time.time < _shotDodgeAt) return;
            _shotDodgeAt = -1f;
            if (Motion == null || _body == null || _body.IsDead || Sidestepping || _attackStart >= 0f) return;
            Vector3 side = _shotDodgeSide;
            float d = Mathf.Max(0.1f, Motion.SidestepDistance);
            if (Physics.Raycast(transform.position + Vector3.up * 0.4f, side, out var hit, d + 0.3f, ~0, QueryTriggerInteraction.Ignore)
                && hit.transform != transform && !hit.transform.IsChildOf(transform)) side = -side;   // blocked: the other way
            BeginSidestep(side);
            ShotDodges++;
        }

        internal void ClearShotDodgeForTest() { _shotDodgeAt = -1f; }
        internal void ReadyShotDodgeForTest() { _shotDodgeAt = -1f; _sideCd = 0f; }
    }
}
