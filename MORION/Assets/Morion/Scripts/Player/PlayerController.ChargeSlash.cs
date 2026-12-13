using System.Collections;
using UnityEngine;
using Morion.Combat;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    // COMBAT_CHARGESLASH: keep holding attack after a swing and she winds up: sparks gather at the blade, more as it
    // fills, and when it is full a bright burst and a ring at her feet say it is ready. Let go then and she lands a
    // big slash ahead of her (wider, harder and further-shoving than the finisher) with a ground ring, sparks and a
    // shake; let go earlier and nothing happens. A dodge breaks the wind-up. Tapping attack is unchanged.
    // Numbers: HeroineMotionProfile.Charge*.
    public partial class PlayerController
    {
        public float ChargeLevel { get; private set; }
        public bool Charging => _chHeld > 0f && ChargeLevel > 0f;
        public bool ChargeReady => ChargeLevel >= 1f;
        public int ChargeReleases { get; private set; }
        public int ChargeFizzles { get; private set; }
        public int ChargeReadies { get; private set; }
        public float LastChargeRaw { get; private set; }
        public float LastChargeRadius { get; private set; }

        internal bool? ChargeHoldForTest;
        internal bool ChargeNoHitForTest;

        float _chHeld, _chSpark;
        bool _chWasHeld;

        // Rule: how full the wind-up is after holding `held` seconds.
        public static float ChargeLevelAt(float held, float holdStart, float seconds)
        {
            if (held <= holdStart) return 0f;
            if (seconds <= 0f) return 1f;
            return Mathf.Clamp01((held - holdStart) / seconds);
        }

        partial void StepCharge(float dt, bool held, Morion.Core.StatBlock stats)
        {
            var P = MP;
            StepChargeGauge(dt);   // PlayerController.ChargeGauge: the fill ring under her feet
            if (ChargeHoldForTest.HasValue) held = ChargeHoldForTest.Value;
            if (!P.ChargeEnabled || _dodgeTimer > 0f) { held = false; if (_chHeld > 0f) { _chHeld = 0f; ChargeLevel = 0f; } _chWasHeld = false; return; }
            if (held)
            {
                _chHeld += dt;
                float was = ChargeLevel;
                ChargeLevel = ChargeLevelAt(_chHeld, P.ChargeHoldStart, P.ChargeSeconds);
                if (ChargeLevel > 0f)
                {
                    _chSpark += dt;
                    if (_chSpark >= Mathf.Max(0.02f, P.ChargeSparkEvery) && ChargeLevel < 1f)
                    {
                        _chSpark = 0f;
                        var hf = HitFeedback.Instance;
                        int n = Mathf.Max(1, Mathf.RoundToInt(P.ChargeSparksMax * ChargeLevel));
                        if (hf != null) hf.Burst(BladeTip(), n, P.ChargeColor);
                    }
                    if (was < 1f && ChargeLevel >= 1f)
                    {
                        ChargeReadies++;
                        _chFullAt = Time.time;   // PlayerController.ChargePerfect: the window opens
                        var hf = HitFeedback.Instance;
                        if (hf != null && P.ChargeReadySparks > 0) hf.Burst(BladeTip(), P.ChargeReadySparks, Color.Lerp(P.ChargeColor, Color.white, 0.4f));
                        if (P.ChargeReadyRing > 0f) CombatFx.Ring(transform.position, P.ChargeColor, P.ChargeReadyRing);
                    }
                }
            }
            else if (_chWasHeld)
            {
                if (ChargeLevel >= 1f) ReleaseCharge(stats);
                else if (ChargeLevel > 0f) ChargeFizzles++;
                _chHeld = 0f; _chSpark = 0f; ChargeLevel = 0f;
            }
            _chWasHeld = held;
        }

        partial void ChargeImpactFx(Vector3 ground);
        partial void StepChargeGauge(float dt);
        partial void ChargePerfect(ref bool crit);
        partial void ChargeAfterHit(int hits);

        Vector3 BladeTip()
        {
            if (WeaponSocket != null) return WeaponSocket.position + transform.forward * 0.5f + Vector3.up * 0.2f;
            return transform.position + Vector3.up * 1.1f + transform.forward * 0.5f;
        }

        void ReleaseCharge(Morion.Core.StatBlock stats)
        {
            var P = MP;
            ChargeReleases++;
            bool crit = Random.value < stats.CritChance;
            ChargePerfect(ref crit);   // PlayerController.ChargePerfect: let go right as it fills, and it is sure to crit
            float raw = stats.Attack * Mathf.Max(0f, P.ChargeDamageMul) * (crit ? 1.8f : 1f) * (State.CurrentJob?.BasicAttackMultiplier ?? 1f);
            LastChargeRaw = raw;
            LastChargeRadius = Mathf.Max(0.1f, P.ChargeRadius);
            Sfx.PlaySwing(2);
            if (_animator != null) { _animator.ResetTrigger("Attack"); _animator.ResetTrigger("Attack2"); _animator.CrossFadeInFixedTime("Slash", 0.04f, 0, 0f); }
            AimAtNearest(P.AimRange);
            _swingT = 0f;
            _comboStep = 0; _comboWindow = 0f;
            _attackCd = Mathf.Max(_attackCd, Mathf.Max(0f, P.ChargeRecover));
            Swung?.Invoke(2);
            StartCoroutine(ChargeStrike(raw, crit));
        }

        IEnumerator ChargeStrike(float raw, bool crit)
        {
            yield return new WaitForSeconds(StrikeDelay);
            if (_body != null && _body.IsDead) yield break;
            var P = MP;
            Vector3 at = transform.position + transform.forward * Mathf.Max(0f, P.ChargeReach);
            try
            {
                CombatFx.Slash(transform, 2);
                Vector3 ground = at; ground.y = transform.position.y;
                if (P.ChargeSlashRing > 0f) CombatFx.Ring(ground, P.ChargeColor, P.ChargeSlashRing);
                ChargeImpactFx(ground);   // PlayerController.ChargeImpact: crescent wave and cracked ground
                var hf = HitFeedback.Instance;
                if (hf != null)
                {
                    if (P.ChargeSlashSparks > 0) hf.Burst(at + Vector3.up * 0.6f, P.ChargeSlashSparks, P.ChargeColor);
                    if (P.ChargeSlashShake > 0f) hf.ShakeCamera(P.ChargeSlashShake);
                }
            }
            catch (System.Exception e) { Debug.LogException(e); }   // a look must never stop the hit
            if (ChargeNoHitForTest) yield break;
            Combatant.FinisherBlow = true;
            _chargeLanding = true; _chargeHits = 0;
            try { HitSphere(at, Mathf.Max(0.1f, P.ChargeRadius), raw, crit ? "CRIT " : "", Mathf.Max(0f, P.ChargeKnockback)); }
            finally { Combatant.FinisherBlow = false; _chargeLanding = false; }
            ChargeAfterHit(_chargeHits);   // PlayerController.PerfectStop: a perfect release that connects freezes the moment
            GrassField.Wave(transform.position + transform.forward * (P.ChargeReach * 0.5f), Morion.UiSkin.Look.GrassWaveBend);
        }

        internal HeroineMotionProfile ChargeProfileForTest => MP;
        internal void ChargeResetForTest() { ChargeHoldForTest = null; ChargeNoHitForTest = false; _chHeld = 0f; _chSpark = 0f; ChargeLevel = 0f; _chWasHeld = false; }
    }
}
