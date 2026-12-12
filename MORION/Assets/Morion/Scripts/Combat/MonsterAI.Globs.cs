using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    // The boss's jelly barrage. From mid range the slime king sometimes stops, swells up wide and tall, then lobs a
    // volley of jelly globs one after another in high arcs: the first right at her, the rest on a ring around her, each
    // with a circle on the ground marking where it will splat (JellyGlob). Each throw gives its body a little recoil;
    // after the last it settles for a moment and goes back to chasing. A hit while it swells stops the volley.
    // Boss only, once per GlobCooldown (shorter when enraged), never in the automated runs.
    // Numbers: CreatureMotionProfile.Globs.
    public partial class MonsterAI
    {
        public enum GlobPhase { None, Swell, Throw, Recover }
        public GlobPhase GlobNow { get; private set; } = GlobPhase.None;
        public int GlobVolleys { get; private set; }
        public int GlobsLobbed { get; private set; }
        float _glT, _glStart = -1f, _glCd, _glTurn;
        int _glLife = -1, _glDone;

        // ---- pure rules ---------------------------------------------------------------------------------------
        public static bool WantGlobs(CreatureMotionProfile M, bool boss, float dist, bool engaged, float cooldownLeft)
            => M != null && M.GlobEnabled && boss && engaged && cooldownLeft <= 0f && M.GlobCount > 0
               && dist >= M.GlobMinRange && dist <= M.GlobMaxRange;

        // How many globs are out by t seconds into the throw phase (one at 0, then one every GlobEvery).
        public static int GlobsBy(CreatureMotionProfile M, float t)
        {
            if (M == null || M.GlobCount <= 0 || t < 0f) return 0;
            int n = 1 + Mathf.FloorToInt(t / Mathf.Max(0.01f, M.GlobEvery));
            return Mathf.Min(M.GlobCount, n);
        }

        public static float ThrowSeconds(CreatureMotionProfile M)
            => M == null ? 0f : Mathf.Max(0, M.GlobCount - 1) * Mathf.Max(0.01f, M.GlobEvery) + Mathf.Max(0.01f, M.GlobEvery);

        // Body pose: swells wide and tall (ease in, with a quiver near the end), a squash-and-pop on each throw, and
        // eases back while it recovers. sinceThrow = seconds since the last glob left (for the recoil).
        public static void GlobPose(CreatureMotionProfile M, GlobPhase p, float k, float t, float sinceThrow,
                                    out Vector3 offset, out Vector3 scale, out float tilt)
        {
            offset = Vector3.zero; scale = Vector3.one; tilt = 0f;
            if (M == null) return;
            k = Mathf.Clamp01(k);
            float sw = Mathf.Max(0f, M.GlobSwell);
            switch (p)
            {
                case GlobPhase.Swell:
                {
                    float e = k * k * (3f - 2f * k);
                    float quiver = k > 0.6f ? Mathf.Sin(t * 40f) * 0.03f * (k - 0.6f) / 0.4f : 0f;
                    scale = new Vector3(1f + sw * e + quiver, 1f + sw * 0.8f * e - quiver, 1f + sw * e + quiver);
                    tilt = -6f * e;   // leans back, gathering
                    break;
                }
                case GlobPhase.Throw:
                {
                    float r = Mathf.Max(0f, M.GlobRecoil) * Mathf.Exp(-Mathf.Max(0f, sinceThrow) * 14f);
                    scale = new Vector3(1f + sw * 0.7f + r * 0.5f, 1f + sw * 0.6f - r, 1f + sw * 0.7f + r * 0.5f);
                    tilt = 8f * r / Mathf.Max(0.01f, M.GlobRecoil);   // a nod forward on each lob
                    break;
                }
                case GlobPhase.Recover:
                {
                    float e = 1f - k;
                    float wob = Mathf.Sin(k * Mathf.PI * 3f) * 0.05f * e;
                    scale = new Vector3(1f + sw * 0.7f * e * e + wob, 1f + sw * 0.6f * e * e - wob, 1f + sw * 0.7f * e * e + wob);
                    break;
                }
            }
        }

        // ---- running ------------------------------------------------------------------------------------------
        // Self-test: start a volley now (from wherever it is).
        public bool ForceGlobsForTest()
        {
            if (_target == null || _body == null || _body.IsDead) return false;
            BeginGlobs();
            return true;
        }

        void BeginGlobs()
        {
            GlobVolleys++;
            _attackStart = -1f; _whiff = 0f; _gloat = 0f; _moveVel = Vector3.zero;
            _glLife = Respawns; _glDone = 0;
            _glTurn = Random.value * Mathf.PI * 2f;
            GlobNow = GlobPhase.Swell; _glT = 0f; _glStart = Time.time;
        }

        void EndGlobs()
        {
            GlobNow = GlobPhase.None;
            _glCd = Motion.GlobCooldown * EnrageSlamCd;   // MonsterAI.Enrage: comes sooner once enraged
            _attackCd = Mathf.Max(_attackCd, 0.3f);
            _moveVel = Vector3.zero;
            ResetPose();
        }

        Vector3 GlobMouth()
        {
            float h = _cc != null ? _cc.height * transform.lossyScale.y : 1.5f;
            return transform.position + Vector3.up * Mathf.Max(0.5f, h * 0.85f) + transform.forward * 0.4f;
        }

        void LobOne()
        {
            var M = Motion;
            Vector3 her = _target.position;
            Vector3 spot = JellyGlob.SpotFor(_glDone, M.GlobCount, her, M.GlobSpread, _glTurn);
            float ground = GroundUnder(spot, float.NaN);
            spot.y = float.IsNaN(ground) ? her.y : ground;
            float dmg = (Data != null ? Data.Attack : 8f) * AttackMul * M.GlobDamageMul;
            JellyGlob.Throw(M, GlobMouth(), spot, dmg, _target.GetComponent<Combatant>());
            _glDone++; GlobsLobbed++;
        }

        // Called each frame from Update before the chase; true while the barrage owns the body.
        bool StepGlobs()
        {
            var M = Motion;
            if (M == null) return false;
            if (GlobNow == GlobPhase.None)
            {
                _glCd -= Time.deltaTime;
                if (!AutoCharge || _target == null || SlamNow != SlamPhase.None || ChargeNow != ChargePhase.None) return false;
                if (GetComponent<BossPulse>() == null) return false;
                Vector3 d0 = _target.position - transform.position; d0.y = 0f;
                float dist = d0.magnitude;
                bool engaged = dist <= ChaseRange(Data.SightRange, Provoked, M.ProvokeRangeMul);
                if (!WantGlobs(M, true, dist, engaged, _glCd)) return false;
                if (Random.value > Mathf.Clamp01(M.GlobChance * Time.deltaTime)) return false;
                BeginGlobs();
            }
            if (_glLife != Respawns || _target == null) { EndGlobs(); return false; }
            if (GlobNow == GlobPhase.Swell && _staggerUntil > _glStart) { EndGlobs(); return false; }
            _glT += Time.deltaTime;
            _moveVel = Vector3.zero;
            Vector3 d = _target.position - transform.position; d.y = 0f;
            if (d.sqrMagnitude > 1e-4f && GlobNow != GlobPhase.Recover) Face(d.normalized);
            float sinceThrow = 99f;
            float k = 0f;
            switch (GlobNow)
            {
                case GlobPhase.Swell:
                    k = _glT / Mathf.Max(0.01f, M.GlobSwellSeconds);
                    if (k >= 1f) { GlobNow = GlobPhase.Throw; _glT = 0f; k = 0f; }
                    break;
                case GlobPhase.Throw:
                {
                    int want = GlobsBy(M, _glT);
                    while (_glDone < want) LobOne();
                    float every = Mathf.Max(0.01f, M.GlobEvery);
                    sinceThrow = _glT - (_glDone - 1) * every;
                    if (_glT >= ThrowSeconds(M)) { GlobNow = GlobPhase.Recover; _glT = 0f; }
                    break;
                }
                case GlobPhase.Recover:
                    k = _glT / Mathf.Max(0.01f, M.GlobRecover);
                    if (k >= 1f) { EndGlobs(); return true; }
                    break;
            }
            GlobPose(M, GlobNow, k, _glT, sinceThrow, out var o, out var s, out var tl);
            SetPose(14, o, s, tl);
            return true;
        }
    }
}
