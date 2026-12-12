using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // Lying in wait: some slimes (AmbushSpecies) spawn melted flat into the ground like a puddle, wide and low, barely
    // breathing, and do not wander or notice her. When she comes within AmbushRange, or it is hit, or a packmate calls
    // (anything that provokes it), it springs up at her: a stretched leap toward her that lands squashed, a word over
    // it, and her startle (it counts as being noticed), then it bites at once. One roll per spawn; not the boss or an
    // elite; no rolls in the automated runs (a test makes one lie in wait). Pose source 13.
    // Numbers: CreatureMotionProfile.Ambush.
    public partial class MonsterAI
    {
        int _ambushLife = -1;
        bool _lurking;
        float _popStart = -99f;
        Vector3 _popFrom, _popTo;

        public bool Lurking => _lurking && (_body == null || !_body.IsDead);
        public bool Springing => _popStart >= 0f && Motion != null && Time.time - _popStart < Mathf.Max(0.05f, Motion.AmbushPopSeconds)
                                 && (_body == null || !_body.IsDead);
        public int Ambushes { get; private set; }
        public int Springs { get; private set; }

        public static bool AmbushSpeciesOf(CreatureMotionProfile M, string id)
        {
            if (M == null || string.IsNullOrEmpty(id) || string.IsNullOrEmpty(M.AmbushSpecies)) return false;
            foreach (var s in M.AmbushSpecies.Split(','))
                if (s.Trim() == id) return true;
            return false;
        }

        public static bool AmbushRoll(CreatureMotionProfile M, bool species, bool boss, bool elite, float roll)
            => M != null && M.AmbushEnabled && species && !boss && !elite && roll < Mathf.Clamp01(M.AmbushChance);

        public static bool SpringDue(CreatureMotionProfile M, float dist, bool provoked, bool hurt)
            => provoked || hurt || dist <= M.AmbushRange;

        // Flat in the ground, breathing slowly.
        public static void LurkPose(CreatureMotionProfile M, float time, out Vector3 offset, out Vector3 scale, out float tilt)
        {
            float b = Mathf.Sin(time * M.AmbushBreatheRate * Mathf.PI * 2f) * M.AmbushBreathe;
            float y = Mathf.Clamp(M.AmbushFlat, 0.05f, 1f) * (1f + b);
            float w = Mathf.Max(0.1f, M.AmbushWide) * (1f - b * 0.5f);
            offset = Vector3.down * M.AmbushSink;
            scale = new Vector3(w, y, w);
            tilt = 0f;
        }

        // The spring at k = 0..1: from flat it shoots up stretched, arcs, and lands squashed; rest at the end.
        public static void SpringPose(CreatureMotionProfile M, float k, out Vector3 offset, out Vector3 scale, out float tilt, out float along)
        {
            k = Mathf.Clamp01(k);
            along = 1f - (1f - k) * (1f - k);
            float arc = Mathf.Sin(k * Mathf.PI);
            float flat = k < 0.12f ? 1f - k / 0.12f : 0f;
            float land = k > 0.8f ? Mathf.Sin((k - 0.8f) / 0.2f * Mathf.PI) : 0f;
            float lowY = Mathf.Clamp(M.AmbushFlat, 0.05f, 1f);
            float y = Mathf.Lerp(1f, lowY, flat) + M.AmbushStretch * arc * (1f - flat) - 0.2f * land;
            float w = Mathf.Lerp(1f, M.AmbushWide, flat) - M.AmbushStretch * 0.4f * arc * (1f - flat) + 0.12f * land;
            offset = Vector3.up * (M.AmbushPopHeight * arc) + Vector3.down * (M.AmbushSink * flat);
            scale = new Vector3(w, y, w);
            tilt = -10f * arc;
        }

        internal void LurkForTest() { _ambushLife = Respawns; _lurking = true; _popStart = -99f; Ambushes++; }
        internal void SpringForTest() { if (_lurking) Spring(); }

        void Spring()
        {
            _lurking = false;
            _popStart = Time.time;
            _popFrom = transform.position;
            Vector3 to = _target != null ? _target.position - transform.position : transform.forward; to.y = 0f;
            float reach = Mathf.Min(Mathf.Max(0f, Motion.AmbushPopReach), Mathf.Max(0f, to.magnitude - 1f));
            _popTo = transform.position + (to.sqrMagnitude > 1e-4f ? to.normalized : transform.forward) * reach;
            _aware = true; _lastNotice = Time.time; _noticeStart = -99f;   // it has seen her: no separate notice
            AnyNotices++; LastNoticeAt = transform.position;                 // she startles (HeroineMotion.Startle)
            Springs++;
            if (!string.IsNullOrEmpty(Motion.AmbushText))
                DamageNumber.Show(transform.position + Vector3.up * 1.6f, Motion.AmbushText, DamageNumber.NumberKind.Crit);
            var hf = HitFeedback.Instance;
            if (hf != null) hf.Burst(transform.position + Vector3.up * 0.2f, 10, new Color(0.55f, 0.75f, 0.4f));
        }

        // Called each frame before StepNotice; true while it lies in wait or springs.
        bool StepAmbush()
        {
            var M = Motion;
            if (M == null || _target == null || _body == null || Data == null) return false;
            if (_ambushLife != Respawns)
            {
                _ambushLife = Respawns; _popStart = -99f;
                bool boss = Data.XPReward >= 100 || GetComponent<BossPulse>() != null;
                _lurking = AutoCharge && AmbushRoll(M, AmbushSpeciesOf(M, Data.Id), boss, IsElite, Random.value);
                if (_lurking) Ambushes++;
            }
            if (_lurking)
            {
                Vector3 to = _target.position - transform.position; to.y = 0f;
                if (SpringDue(M, to.magnitude, Provoked, _body.HP < _body.MaxHP - 0.01f)) Spring();
                else
                {
                    LurkPose(M, Time.time, out var lo, out var ls, out var lt);
                    SetPose(13, lo, ls, lt);
                    _moveVel = Vector3.zero;
                    return true;
                }
            }
            if (_popStart < 0f) return false;
            float k = (Time.time - _popStart) / Mathf.Max(0.05f, M.AmbushPopSeconds);
            if (k >= 1f) { _popStart = -99f; _attackCd = Mathf.Min(_attackCd, Mathf.Max(0f, M.AmbushBiteAfter)); ResetPose(); return false; }
            SpringPose(M, k, out var o, out var s, out var t, out float along);
            Vector3 want = Vector3.Lerp(_popFrom, _popTo, along);
            Vector3 step = want - transform.position; step.y = 0f;
            if (_cc != null && _cc.enabled) _cc.Move(step); else transform.position += step;
            Vector3 look = _target.position - transform.position; look.y = 0f;
            Face(look);
            SetPose(13, o, s, t);
            return true;
        }
    }
}
