using UnityEngine;
using Morion.Combat;
using Morion.Data;

namespace Morion.Player
{
    // GEAR_WAYFARER: the traveler's tunic is made for the road. Walking a while with no swing and no blow taken, she
    // finds her rhythm: after WayfarerQuiet seconds it builds over WayfarerBuild seconds, and at full rhythm she moves
    // WayfarerBonus faster, with dust kicking up at her heels. Standing still drains it; a swing or a blow taken ends
    // it at once. The extra speed is gameplay, so it is off in automated runs unless a test turns it on; the dust
    // always shows. Numbers: HeroineMotionProfile.Wayfarer*.
    public partial class PlayerController
    {
        internal static bool WayfarerLiveForTest;
        internal static bool WayfarerLive => MonsterAI.AutoRuns || WayfarerLiveForTest;
        float _wayCalm, _wayDust, _wayHp = -1f;
        public float LastWayfarerMul { get; private set; } = 1f;
        public int WayfarerDustPuffs { get; private set; }
        public int WayfarerBreaks { get; private set; }

        public static bool IsWayfarerGear(HeroineMotionProfile P, string id)
        {
            if (P == null || P.WayfarerItems == null || string.IsNullOrEmpty(id)) return false;
            foreach (var w in P.WayfarerItems) if (w == id) return true;
            return false;
        }

        // Rules: how much rhythm after `calm` seconds of calm walking, and the speed it gives.
        public static float WayfarerShare(float calm, float quiet, float build) =>
            Mathf.Clamp01((calm - Mathf.Max(0f, quiet)) / Mathf.Max(0.01f, build));
        public static float WayfarerMul(float share, float bonus) => 1f + Mathf.Clamp01(share) * Mathf.Max(0f, bonus);

        public float WayfarerShareNow
        {
            get { var P = MP; return P != null ? WayfarerShare(_wayCalm, P.WayfarerQuiet, P.WayfarerBuild) : 0f; }
        }

        // One step of the calm: it builds while she moves, drains while she stands, and a swing or a blow ends it.
        void WayfarerAdvance(float dt, bool moving, bool broken)
        {
            var P = MP;
            if (broken) { if (WayfarerShare(_wayCalm, P.WayfarerQuiet, P.WayfarerBuild) > 0f) WayfarerBreaks++; _wayCalm = 0f; return; }
            if (moving) _wayCalm = Mathf.Min(_wayCalm + dt, Mathf.Max(0f, P.WayfarerQuiet) + Mathf.Max(0.01f, P.WayfarerBuild));
            else _wayCalm = Mathf.Max(0f, _wayCalm - dt * Mathf.Max(0f, P.WayfarerFade));
        }

        partial void Wayfarer(ref Vector3 velocity, bool moving)
        {
            LastWayfarerMul = 1f;
            var P = MP;
            if (P == null || !P.WayfarerEnabled || !IsWayfarerGear(P, WornTorsoId())) { _wayCalm = 0f; return; }
            float hp = _body != null ? _body.HP : 0f;
            bool hurt = _wayHp >= 0f && hp < _wayHp - 0.01f;
            _wayHp = hp;
            bool swinging = _lungeTimer > -MP.SwingSettleSeconds;
            WayfarerAdvance(Time.deltaTime, moving, hurt || swinging);
            WayfarerApply(ref velocity, Time.deltaTime);
        }

        void WayfarerApply(ref Vector3 velocity, float dt)
        {
            var P = MP;
            float share = WayfarerShareNow;
            if (share <= 0f) { _wayDust = 0f; return; }
            if (share >= P.WayfarerDustFrom && new Vector2(velocity.x, velocity.z).sqrMagnitude > 0.25f)
            {
                _wayDust -= dt;
                var hf = HitFeedback.Instance;
                if (_wayDust <= 0f && hf != null && P.WayfarerDust > 0)
                {
                    _wayDust = Mathf.Max(0.05f, P.WayfarerDustEvery);
                    hf.Burst(transform.position - transform.forward * 0.25f + Vector3.up * 0.08f, P.WayfarerDust, P.WayfarerDustColor);   // the road's dust at her heels
                    WayfarerDustPuffs++;
                }
            }
            if (!WayfarerLive) return;
            float mul = WayfarerMul(share, P.WayfarerBonus);
            velocity.x *= mul; velocity.z *= mul;
            LastWayfarerMul = mul;
        }

        internal void WayfarerStepForTest(float dt, bool moving, bool broken) => WayfarerAdvance(dt, moving, broken);
        internal Vector3 WayfarerVelForTest(Vector3 v) { LastWayfarerMul = 1f; if (MP.WayfarerEnabled && IsWayfarerGear(MP, WornTorsoId())) WayfarerApply(ref v, 0.3f); return v; }
        internal void WayfarerClearForTest() { _wayCalm = 0f; _wayDust = 0f; _wayHp = -1f; }
        internal float WayfarerQuietForTest => MP.WayfarerQuiet;
        internal float WayfarerBuildForTest => MP.WayfarerBuild;
        internal float WayfarerBonusForTest => MP.WayfarerBonus;
        internal bool WayfarerEnabledForTest => MP.WayfarerEnabled;
    }
}
