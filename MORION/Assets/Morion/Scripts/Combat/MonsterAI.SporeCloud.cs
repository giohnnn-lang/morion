using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // A mushroom's spore puff. When she comes within SporeCloudRange, a mushroom (SporeCloudSpecies) may stop, squat
    // down with its cap pressed wide, then spring up and puff a lingering spore cloud around itself (SporeCloud) that
    // slows her while she stands in it. Then it goes back to its usual fight. A hit while it squats stops it. Not for
    // the boss or elites, once per SporeCloudCooldown, never in the automated runs. Numbers:
    // CreatureMotionProfile.SporeCloud.
    public partial class MonsterAI
    {
        public enum SporePhase { None, Squat, Pop }
        public SporePhase SporeNow { get; private set; } = SporePhase.None;
        public int SporePuffs { get; private set; }
        float _spT, _spStart = -1f, _spCd;
        int _spLife = -1;

        // ---- pure rules ---------------------------------------------------------------------------------------
        public static bool SporeSpeciesOf(CreatureMotionProfile M, string id)
        {
            if (M == null || string.IsNullOrEmpty(id) || string.IsNullOrEmpty(M.SporeCloudSpecies)) return false;
            foreach (var s in M.SporeCloudSpecies.Split(','))
                if (s.Trim() == id) return true;
            return false;
        }

        public static bool WantSporePuff(CreatureMotionProfile M, bool species, bool boss, bool elite, float dist, float cooldownLeft)
            => M != null && M.SporeCloudEnabled && species && !boss && !elite && cooldownLeft <= 0f && dist <= M.SporeCloudRange;

        // Body pose: squats (lower and wider, cap pressed down), then pops up tall as it puffs and settles back.
        public static void SporePose(CreatureMotionProfile M, SporePhase p, float k, out Vector3 offset, out Vector3 scale, out float tilt)
        {
            offset = Vector3.zero; scale = Vector3.one; tilt = 0f;
            if (M == null) return;
            k = Mathf.Clamp01(k);
            if (p == SporePhase.Squat)
            {
                float e = k * k * (3f - 2f * k), q = Mathf.Max(0f, M.SporeSquat) * e;
                float shiver = k > 0.7f ? Mathf.Sin(k * 90f) * 0.02f : 0f;
                scale = new Vector3(1f + q * 0.6f + shiver, 1f - q, 1f + q * 0.6f + shiver);
            }
            else if (p == SporePhase.Pop)
            {
                // up past rest at once, then a damped wobble back to 1
                float pop = Mathf.Max(0f, M.SporePop) * Mathf.Exp(-k * 4f) * Mathf.Cos(k * Mathf.PI * 2.5f) * (1f - k);
                scale = new Vector3(1f - pop * 0.5f, 1f + pop, 1f - pop * 0.5f);
                offset = Vector3.up * Mathf.Max(0f, pop) * 0.3f;
            }
        }

        // ---- running ------------------------------------------------------------------------------------------
        public bool ForceSporePuffForTest()
        {
            if (_target == null || _body == null || _body.IsDead) return false;
            BeginSporePuff();
            return true;
        }

        void BeginSporePuff()
        {
            _attackStart = -1f; _whiff = 0f; _gloat = 0f; _moveVel = Vector3.zero;
            _spLife = Respawns;
            SporeNow = SporePhase.Squat; _spT = 0f; _spStart = Time.time;
        }

        void EndSporePuff()
        {
            SporeNow = SporePhase.None;
            _spCd = Motion.SporeCloudCooldown;
            _attackCd = Mathf.Max(_attackCd, 0.2f);
            ResetPose();
        }

        bool StepSporePuff()
        {
            var M = Motion;
            if (M == null || Data == null) return false;
            if (SporeNow == SporePhase.None)
            {
                _spCd -= Time.deltaTime;
                if (!AutoCharge || _target == null) return false;
                Vector3 d0 = _target.position - transform.position; d0.y = 0f;
                bool boss = GetComponent<BossPulse>() != null || Data.XPReward >= 100;
                if (!WantSporePuff(M, SporeSpeciesOf(M, Data.Id), boss, IsElite, d0.magnitude, _spCd)) return false;
                if (Random.value > Mathf.Clamp01(M.SporeCloudChance * Time.deltaTime)) return false;
                BeginSporePuff();
            }
            if (_spLife != Respawns || _target == null) { EndSporePuff(); return false; }
            if (SporeNow == SporePhase.Squat && _staggerUntil > _spStart) { EndSporePuff(); return false; }
            _spT += Time.deltaTime;
            _moveVel = Vector3.zero;
            float k;
            if (SporeNow == SporePhase.Squat)
            {
                Vector3 d = _target.position - transform.position; d.y = 0f;
                if (d.sqrMagnitude > 1e-4f) Face(d.normalized);
                k = _spT / Mathf.Max(0.01f, M.SporeSquatSeconds);
                if (k >= 1f)
                {
                    SporeNow = SporePhase.Pop; _spT = 0f; k = 0f;
                    SporeCloud.Puff(M, transform.position, _target);
                    SporePuffs++;
                }
            }
            else
            {
                k = _spT / Mathf.Max(0.01f, M.SporePopSeconds);
                if (k >= 1f) { EndSporePuff(); return true; }
            }
            SporePose(M, SporeNow, k, out var o, out var s, out var tl);
            SetPose(15, o, s, tl);
            return true;
        }
    }
}
