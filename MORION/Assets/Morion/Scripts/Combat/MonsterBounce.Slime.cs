using UnityEngine;
using Morion.Core;

namespace Morion.Combat
{
    // Slime jelly. The body is a spring that chases the hop squash and overshoots, so it wobbles after
    // each landing; touchdowns add a little splat. Speeding up makes it sway back, turning makes it lean
    // out; a hit squashes it and wobbles it sideways. A slime that sits still now and then pulls itself
    // up and plops back (fidget). Only runs when the species profile turns SlimeJelly on.
    public partial class MonsterBounce
    {
        Spring _jelly, _swayPitch, _swayRoll;
        float _fidgetT;

        public float JellyValue => _jelly.Value;

        partial void StepSlime(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale)
        {
            var P = Profile;
            if (!P.SlimeJelly) return;

            // Fidget when idle.
            if (_energy < 0.08f)
            {
                _fidgetT -= dt;
                if (_fidgetT <= 0f)
                {
                    _fidgetT = Random.Range(P.FidgetEvery.x, P.FidgetEvery.y);
                    _jelly.Kick(P.FidgetKick);
                }
            }
            else if (_fidgetT <= 0f) _fidgetT = Random.Range(P.FidgetEvery.x, P.FidgetEvery.y);

            // Jelly on the vertical squash, volume kept sideways.
            float t = scale.y - 1f;
            float j = _jelly.Step(t, P.JellyHz, P.JellyDamping, dt);
            float y = 1f + Mathf.Lerp(t, j, P.JellyFollow);
            y = Mathf.Max(0.4f, y);
            float side = Mathf.Pow(Mathf.Max(0.4f, 1f + t) / y, 0.5f * P.JellyVolumeKeep);
            scale = new Vector3(scale.x * side, y, scale.z * side);

            // Sway: back on acceleration, out of turns.
            float pitchTarget = Mathf.Clamp(-_accelFwd * P.JiggleAccelDeg, -P.JiggleMaxDeg, P.JiggleMaxDeg);
            float rollTarget = Mathf.Clamp(_yawRate * P.JiggleTurnDeg, -P.JiggleMaxDeg, P.JiggleMaxDeg);
            euler.x += _swayPitch.Step(pitchTarget, P.JiggleHz, P.JiggleDamping, dt);
            euler.z += _swayRoll.Step(rollTarget, P.JiggleHz, P.JiggleDamping, dt);
        }

        partial void OnTouchdownSlime()
        {
            if (Profile != null && Profile.SlimeJelly) _jelly.Kick(-Profile.JellyLandKick * _energy);
        }

        partial void OnHitSlime(float dmg, bool crit)
        {
            if (Profile == null || !Profile.SlimeJelly) return;
            float k = crit ? 1.5f : 1f;
            _jelly.Kick(-Profile.HitJellyKick * k);
            _swayPitch.Kick(Profile.HitWobbleKick * k);
            _swayRoll.Kick(Profile.HitWobbleKick * 0.6f * k * (Random.value < 0.5f ? -1f : 1f));
        }
    }
}
