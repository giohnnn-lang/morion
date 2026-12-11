using UnityEngine;
using Morion.Core;
using Morion.Data;

namespace Morion.Combat
{
    // Fox details on top of the gallop rock: leans into turns, the nose dips when it brakes (and rocks once
    // as it settles) and rises when it speeds off, the body reaches out mid-stride, and when it stands still
    // it sniffs the ground and looks around. A hit snaps it back. Only runs when FoxDetails is on.
    public partial class MonsterBounce
    {
        Spring _foxPitch;
        float _foxBank, _sniffT, _sniffLeft, _lookT, _lookYaw, _lookYawNow;

        public float FoxBank => _foxBank;

        partial void StepFox(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale)
        {
            var P = Profile;
            if (!P.FoxDetails) return;

            _foxBank = Mathf.Lerp(_foxBank, FoxBankFor(_yawRate, _energy, P), 1f - Mathf.Exp(-dt * P.FoxBankSmoothing));
            euler.z += _foxBank;

            float pitchTarget = Mathf.Clamp(-_accelFwd * P.FoxAccelPitchDeg, -P.FoxAccelPitchMax, P.FoxAccelPitchMax);
            euler.x += _foxPitch.Step(pitchTarget, P.FoxPitchHz, P.FoxPitchDamping, dt);

            float reach = Mathf.Sin(_phase) * P.FoxGallopStretch * _energy;   // longest mid-stride
            scale.z *= 1f + reach;
            scale.x *= 1f - reach * 0.3f;

            bool idle = _energy < 0.08f;
            // Sniff: nose dip with quick twitches.
            if (idle)
            {
                _sniffT -= dt;
                if (_sniffT <= 0f) { _sniffT = Random.Range(P.FoxSniffEvery.x, P.FoxSniffEvery.y); _sniffLeft = P.FoxSniffDuration; }
            }
            if (_sniffLeft > 0f)
            {
                _sniffLeft -= dt;
                float k = Mathf.Clamp01(_sniffLeft / Mathf.Max(0.05f, P.FoxSniffDuration));
                float env = Mathf.Sin(k * Mathf.PI);   // ease in and out
                euler.x += env * (P.FoxSniffDipDeg + Mathf.Sin(Time.time * P.FoxSniffTwitchHz * Mathf.PI * 2f) * P.FoxSniffTwitchDeg);
                if (!idle) _sniffLeft = Mathf.Min(_sniffLeft, 0.15f);   // stop sniffing when it moves off
            }
            // Look around (slow body yaw on the visual), back to straight when moving.
            if (idle)
            {
                _lookT -= dt;
                if (_lookT <= 0f) { _lookT = Random.Range(P.FoxLookAroundEvery.x, P.FoxLookAroundEvery.y); _lookYaw = Random.Range(-P.FoxLookAroundDeg, P.FoxLookAroundDeg); }
            }
            else _lookYaw = 0f;
            _lookYawNow = Mathf.Lerp(_lookYawNow, _lookYaw, 1f - Mathf.Exp(-dt * 3f));
            euler.y += _lookYawNow;
        }

        // Roll into the turn (turning right leans right = negative Euler z), scaled by gallop energy.
        static float FoxBankFor(float yawRate, float energy, CreatureMotionProfile P)
            => Mathf.Clamp(-yawRate * P.FoxBankPerDegS, -P.FoxBankMax, P.FoxBankMax) * Mathf.Clamp01(energy * 1.3f);

        partial void OnHitFox(float dmg, bool crit)
        {
            if (Profile == null || !Profile.FoxDetails) return;
            _foxPitch.Kick(-Profile.FoxHitKick * (crit ? 1.5f : 1f));
            _sniffLeft = 0f;
        }
    }
}
