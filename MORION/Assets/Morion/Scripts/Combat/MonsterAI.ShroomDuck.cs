using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // MMOTION_SHROOMDUCK: a mushroom hit down to low health may duck under its cap: it squashes down quickly, cap
    // spread wide, stays put shivering for a moment while her blows glance off the cap (it takes ShroomDuckDamageMul of
    // each hit), then pops back up past its height with a puff of spores and carries on. Not for the boss or elites,
    // once per cooldown. Its chance and the damage change are off in the automated runs (tests force it). Pose
    // source 23. Numbers: CreatureMotionProfile.ShroomDuck*.
    public partial class MonsterAI
    {
        public enum DuckPhase { None, Down, Hold, Up }
        public DuckPhase DuckNow { get; private set; } = DuckPhase.None;
        public int Ducks { get; private set; }
        public float DuckDamageSaved { get; private set; }
        internal static bool ShroomDuckLiveForTest;
        internal static bool ShroomDuckLive => AutoRuns || ShroomDuckLiveForTest;

        float _dkStart = -1f, _dkCd, _dkHpSeen = -1f, _dkStepAt = -99f;
        int _dkLife = -1;

        // While it is really down under its cap (the step ran this frame or the last).
        public bool DuckGuarding => (DuckNow == DuckPhase.Down || DuckNow == DuckPhase.Hold) && Time.time - _dkStepAt < 0.1f
                                    && (_body == null || !_body.IsDead);

        // ---- pure rules ---------------------------------------------------------------------------------------
        public static bool DuckSpeciesOf(CreatureMotionProfile M, string id)
        {
            if (M == null || string.IsNullOrEmpty(id) || string.IsNullOrEmpty(M.ShroomDuckSpecies)) return false;
            foreach (var s in M.ShroomDuckSpecies.Split(','))
                if (s.Trim() == id) return true;
            return false;
        }

        public static bool DuckDue(CreatureMotionProfile M, bool species, bool boss, bool elite, float hpShare, float cooldownLeft, float roll)
            => M != null && M.ShroomDuckEnabled && species && !boss && !elite && hpShare > 0f && hpShare <= M.ShroomDuckHpShare
               && cooldownLeft <= 0f && roll < M.ShroomDuckChance;

        public static float DuckDamage(CreatureMotionProfile M, float raw) => M != null ? raw * Mathf.Clamp(M.ShroomDuckDamageMul, 0.1f, 1f) : raw;

        // Phase and progress at time t since it started.
        public static DuckPhase DuckPhaseAt(CreatureMotionProfile M, float t, out float k)
        {
            k = 0f;
            if (M == null || t < 0f) return DuckPhase.None;
            float d = Mathf.Max(0.02f, M.ShroomDuckDown), h = Mathf.Max(0.1f, M.ShroomDuckHold), u = Mathf.Max(0.05f, M.ShroomDuckUp);
            if (t < d) { k = t / d; return DuckPhase.Down; }
            if (t < d + h) { k = (t - d) / h; return DuckPhase.Hold; }
            if (t < d + h + u) { k = (t - d - h) / u; return DuckPhase.Up; }
            k = 1f; return DuckPhase.None;
        }

        public static void DuckPose(CreatureMotionProfile M, DuckPhase p, float k, float time, out Vector3 offset, out Vector3 scale, out float tilt)
        {
            offset = Vector3.zero; scale = Vector3.one; tilt = 0f;
            if (M == null || p == DuckPhase.None) return;
            k = Mathf.Clamp01(k);
            float low = 1f - Mathf.Clamp(M.ShroomDuckHeight, 0.2f, 0.9f), wide = Mathf.Max(0f, M.ShroomDuckWiden);
            float down = p == DuckPhase.Down ? 1f - (1f - k) * (1f - k) : p == DuckPhase.Hold ? 1f : 0f;
            if (p == DuckPhase.Up)
            {
                // straight up past its height, then a damped wobble back to rest
                float e = Mathf.Clamp01(k / 0.35f);
                down = 1f - e;
                float pop = Mathf.Max(0f, M.ShroomDuckPop) * Mathf.Sin(Mathf.Clamp01(k) * Mathf.PI) * (1f - k * 0.6f);
                scale = new Vector3(1f - pop * 0.4f, 1f + pop, 1f - pop * 0.4f);
            }
            float shiver = p == DuckPhase.Hold ? Mathf.Sin(time * 47f) * Mathf.Max(0f, M.ShroomDuckShiver) : 0f;
            scale = new Vector3(scale.x * (1f + wide * down + shiver), scale.y * (1f - low * down), scale.z * (1f + wide * down - shiver));
            tilt = p == DuckPhase.Hold ? Mathf.Sin(time * 3.1f) * 2f : 0f;
        }

        // ---- running ------------------------------------------------------------------------------------------
        public bool ForceDuckForTest()
        {
            if (_body == null || _body.IsDead) return false;
            BeginDuck();
            return true;
        }
        internal void ReadyDuckForTest() { _dkCd = 0f; }
        internal void EndDuckForTest() { if (DuckNow != DuckPhase.None) EndDuck(false); }

        void BeginDuck()
        {
            var M = Motion;
            _attackStart = -1f; _whiff = 0f; _gloat = 0f; _moveVel = Vector3.zero;
            _dkStart = Time.time; _dkStepAt = Time.time; _dkLife = Respawns;
            DuckNow = DuckPhase.Down;
            Ducks++;
            if (M != null && !string.IsNullOrEmpty(M.ShroomDuckText))
                DamageNumber.Show(transform.position + Vector3.up * 1.4f, M.ShroomDuckText, DamageNumber.NumberKind.Guard);
        }

        void EndDuck(bool popped)
        {
            var M = Motion;
            DuckNow = DuckPhase.None;
            _dkStart = -1f;
            _dkCd = M != null ? Mathf.Max(0f, M.ShroomDuckCooldown) : 0f;
            _attackCd = Mathf.Max(_attackCd, 0.3f);
            ResetPose();
            if (popped && M != null && M.ShroomDuckPopSparks > 0 && HitFeedback.Instance != null)
                HitFeedback.Instance.Burst(transform.position + Vector3.up * 0.5f, M.ShroomDuckPopSparks, M.ShroomDuckPopColor);
        }

        // Called early each frame; true while it hides (Update stops there).
        bool StepShroomDuck()
        {
            var M = Motion;
            if (M == null || Data == null || _body == null) return false;
            if (_dkLife != Respawns && DuckNow != DuckPhase.None) { DuckNow = DuckPhase.None; _dkStart = -1f; }
            if (DuckNow == DuckPhase.None)
            {
                _dkCd -= Time.deltaTime;
                float hp = _body.HP;
                bool hurt = _dkHpSeen >= 0f && hp < _dkHpSeen - 0.01f;
                _dkHpSeen = hp;
                if (!hurt || !ShroomDuckLive) return false;
                bool boss = Heavy || GetComponent<BossPulse>() != null;
                float share = _body.MaxHP > 0f ? hp / _body.MaxHP : 1f;
                if (!DuckDue(M, DuckSpeciesOf(M, Data.Id), boss, IsElite, share, _dkCd, Random.value)) return false;
                if (Launching || KnockedDown || FrozenNow || BreakGroggy || SporeNow != SporePhase.None) return false;
                BeginDuck();
            }
            _dkStepAt = Time.time;
            _dkHpSeen = _body.HP;
            float t = Time.time - _dkStart;
            var p = DuckPhaseAt(M, t, out float k);
            if (p == DuckPhase.None) { EndDuck(true); return false; }
            DuckNow = p;
            _moveVel = Vector3.zero;
            DuckPose(M, p, k, Time.time, out var o, out var s, out var tl);
            SetPose(23, o, s, tl);
            return true;
        }

        // Combatant.ShroomDuck: a blow on the cap while it is down lands softer.
        internal void DuckIncoming(ref float raw)
        {
            if (!ShroomDuckLive || !DuckGuarding) return;
            float soft = DuckDamage(Motion, raw);
            DuckDamageSaved += raw - soft;
            raw = soft;
        }
    }
}
