using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // BOSS_BREAK: the boss has a break gauge. Every hit fills it by the share of its health dealt (crits more);
    // left alone it drains. Full, the boss breaks: a word, sparks, a ring and a camera shake, then it slumps
    // groggy, swaying with dizzy stars, for a few seconds while her hits land harder. A charge or slam under way
    // finishes first. Afterwards the gauge stays empty for a while. Only the boss. Pose source 22.
    // Numbers: CreatureMotionProfile.Break*.
    public partial class MonsterAI
    {
        float _brFill, _brLastHit = -99f, _brStart = -1f, _brReadyAt = -99f;
        bool _brPending;
        int _brLife = -1;

        public float BreakFill => _brFill;
        public bool BreakGroggy => _brStart >= 0f && (_body == null || !_body.IsDead);
        public bool BreakPending => _brPending;
        // While groggy: the share of the groggy time still to go (1 -> 0); otherwise 0.
        public float BreakGroggyShare => BreakGroggy && Motion != null ? Mathf.Clamp01(1f - (Time.time - _brStart) / Mathf.Max(0.1f, Motion.BreakSeconds)) : 0f;
        public int Breaks { get; private set; }
        public int BreaksDone { get; private set; }
        public float BreakBonusDealt { get; private set; }
        internal bool Breakable => Heavy || GetComponent<BossPulse>() != null;

        // ---- pure rules -------------------------------------------------------------------------------------------
        public static float BreakGain(CreatureMotionProfile M, float raw, float maxHp, bool crit)
        {
            if (M == null || maxHp <= 0f || raw <= 0f) return 0f;
            return raw / maxHp * Mathf.Max(0f, M.BreakFillPerHp) * (crit ? 1f + Mathf.Max(0f, M.BreakCritBonus) : 1f);
        }

        public static float BreakDrain(CreatureMotionProfile M, float fill, float sinceHit, float dt)
        {
            if (M == null || sinceHit < M.BreakDecayDelay) return fill;
            return Mathf.Max(0f, fill - Mathf.Max(0f, M.BreakDecayPerSec) * dt);
        }

        public static void BreakPose(CreatureMotionProfile M, float t, out Vector3 offset, out Vector3 scale, out float tilt)
        {
            offset = Vector3.zero; scale = Vector3.one; tilt = 0f;
            if (M == null || t < 0f) return;
            float len = Mathf.Max(0.1f, M.BreakSeconds);
            float into = Mathf.Clamp01(t / 0.25f), outOf = Mathf.Clamp01((len - t) / 0.3f);
            float w = EaseOut(into) * outOf;
            float sq = Mathf.Clamp(M.BreakSlump, 0f, 0.5f) * w;
            scale = new Vector3(1f + sq * 0.5f, 1f - sq, 1f + sq * 0.5f);
            float sway = Mathf.Sin(t * M.BreakSwayHz * Mathf.PI * 2f) * M.BreakSwayDeg * w;
            tilt = M.BreakDroopDeg * w + sway;
        }

        // ---- running ----------------------------------------------------------------------------------------------
        // Combatant.Break: every hit on this creature passes through here before defence.
        internal void BreakIncoming(ref float raw, ref bool crit)
        {
            var M = Motion;
            if (M == null || !M.BreakEnabled || _body == null || _body.IsDead || !Breakable) return;
            if (BreakGroggy)
            {
                float extra = raw * (Mathf.Max(1f, M.BreakDamageMul) - 1f);
                raw += extra; BreakBonusDealt += extra;
                return;
            }
            if (_brPending || Time.time < _brReadyAt) return;
            _brFill = Mathf.Min(1f, _brFill + BreakGain(M, raw, _body.MaxHP, crit));
            _brLastHit = Time.time;
            if (_brFill >= 1f) _brPending = true;
        }

        void BeginBreak()
        {
            var M = Motion;
            _brPending = false; _brFill = 1f;
            _brStart = Time.time; Breaks++;
            if (Feinting) EndFeint(false);
            if (Flanking) EndFlank(false);
            if (SporeNow != SporePhase.None) EndSporePuff();
            if (GlobNow != GlobPhase.None) EndGlobs();
            _attackStart = -1f; _moveVel = Vector3.zero;
            var hf = HitFeedback.Instance;
            if (hf != null) { hf.ShakeCamera(M.BreakShake); if (M.BreakBurst > 0) hf.Burst(transform.position + Vector3.up * 1.4f, M.BreakBurst, M.BreakColor); }
            if (M.BreakRing > 0f) CombatFx.Ring(transform.position, M.BreakColor, M.BreakRing);
            if (!string.IsNullOrEmpty(M.BreakText))
                DamageNumber.Show(transform.position + Vector3.up * 2.8f, M.BreakText, DamageNumber.NumberKind.Crit)?.Tint(M.BreakColor, 1.1f);
            DizzyStars.Show(this);
        }

        void EndBreak()
        {
            _brStart = -1f; _brFill = 0f;
            _brReadyAt = Time.time + Mathf.Max(0f, Motion != null ? Motion.BreakCooldown : 0f);
            _staggerUntil = -1f;
            BreaksDone++;
            ResetPose();
        }

        // Called early each frame; true while it stands groggy (Update stops there).
        bool StepBreak()
        {
            var M = Motion;
            if (M == null) return false;
            if (_brLife != Respawns) { _brLife = Respawns; _brFill = 0f; _brPending = false; _brStart = -1f; _brReadyAt = -99f; }
            if (_brStart < 0f)
            {
                if (_brPending && ChargeNow == ChargePhase.None && SlamNow == SlamPhase.None) BeginBreak();
                else { _brFill = BreakDrain(M, _brFill, Time.time - _brLastHit, Time.deltaTime); if (_brFill < 1f) _brPending = false; return false; }
            }
            float t = Time.time - _brStart;
            _moveVel = Vector3.zero;
            if (t >= Mathf.Max(0.1f, M.BreakSeconds)) { EndBreak(); return false; }
            BreakPose(M, t, out var o, out var s, out var tl);
            SetPose(22, o, s, tl);
            return true;
        }

        internal void FillBreakForTest(float share) { _brFill = Mathf.Clamp01(share); _brLastHit = Time.time; _brReadyAt = -99f; if (_brFill >= 1f) _brPending = true; }
        internal void ClearBreakForTest() { _brFill = 0f; _brPending = false; _brStart = -1f; _brReadyAt = -99f; }
    }
}
