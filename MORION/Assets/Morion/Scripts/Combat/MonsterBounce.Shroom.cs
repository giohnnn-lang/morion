using UnityEngine;
using Morion.Core;

namespace Morion.Combat
{
    // Mushroom details. The body is top-heavy: on top of the waddle roll, a slow loose spring leans the cap
    // back when it speeds up, forward when it stops and out of turns, and keeps it rocking side to side for
    // a moment after the waddle stops. Standing still it sways like a plant and shivers now and then.
    // A hit sets the cap wobbling. The base waddle itself is untouched. Only runs when ShroomDetails is on.
    public partial class MonsterBounce
    {
        Spring _capRoll, _capPitch;
        float _shroomPrevEnergy, _shiverT, _shiverLeft, _swayPhase;

        public float CapRoll => _capRoll.Value;
        public float CapPitch => _capPitch.Value;

        partial void StepShroom(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale)
        {
            var P = Profile;
            if (!P.ShroomDetails) return;

            // Waddle stops: keep the cap rocking in the direction it was going.
            if (_shroomPrevEnergy > 0.5f && _energy <= 0.3f)
                _capRoll.Kick(Mathf.Sign(Mathf.Cos(_phase)) * P.CapStopKick);
            _shroomPrevEnergy = _energy;

            float pitchT = Mathf.Clamp(-_accelFwd * P.CapAccelDeg, -P.CapMaxDeg, P.CapMaxDeg);
            float rollT = Mathf.Clamp(_yawRate * P.CapTurnDeg, -P.CapMaxDeg, P.CapMaxDeg);   // out of the turn
            euler.x += _capPitch.Step(pitchT, P.CapHz, P.CapDamping, dt);
            euler.z += _capRoll.Step(rollT, P.CapHz, P.CapDamping, dt);

            float still = 1f - Mathf.Clamp01(_energy * 2f);
            _swayPhase += dt * P.ShroomIdleSwayHz * Mathf.PI * 2f;
            euler.z += Mathf.Sin(_swayPhase) * P.ShroomIdleSwayDeg * still;
            euler.x += Mathf.Sin(_swayPhase * 0.61f + 1.3f) * P.ShroomIdleSwayDeg * 0.5f * still;

            if (still > 0.9f)
            {
                _shiverT -= dt;
                if (_shiverT <= 0f) { _shiverT = Random.Range(P.ShroomShiverEvery.x, P.ShroomShiverEvery.y); _shiverLeft = P.ShroomShiverDuration; }
            }
            if (_shiverLeft > 0f)
            {
                _shiverLeft -= dt;
                float env = Mathf.Clamp01(_shiverLeft / Mathf.Max(0.05f, P.ShroomShiverDuration));
                euler.z += Mathf.Sin(Time.time * P.ShroomShiverHz * Mathf.PI * 2f) * P.ShroomShiverDeg * env;
            }
        }

        partial void OnHitShroom(float dmg, bool crit)
        {
            if (Profile == null || !Profile.ShroomDetails) return;
            float k = Profile.ShroomHitKick * (crit ? 1.5f : 1f);
            _capRoll.Kick(k * (Random.value < 0.5f ? -1f : 1f));
            _capPitch.Kick(-k * 0.6f);
        }
    }
}
