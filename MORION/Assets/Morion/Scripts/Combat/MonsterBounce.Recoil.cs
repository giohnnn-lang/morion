using UnityEngine;
using Morion.Core;

namespace Morion.Combat
{
    // Directional hit recoil for every MonsterBounce species: the body tips away from the attacker
    // (Combatant.LastHitDirection), pops up a little and springs back with an overshoot. Runs on game time,
    // so it holds still during hit stop and plays out right after it. Layers on the squash punch and knockback.
    public partial class MonsterBounce
    {
        Spring _recPitch, _recRoll, _recHop;

        public Vector3 RecoilEuler => new Vector3(_recPitch.Value, 0f, _recRoll.Value);
        public float RecoilHopValue => _recHop.Value;

        partial void OnHitRecoil(float dmg, bool crit)
        {
            if (_body != null) RecoilFrom(_body.LastHitDirection, crit);
        }

        // Velocity kick that makes a spring (from rest) peak at about 'peak'.
        static float KickForPeak(float peak, float hz, float damping)
        {
            float w = 2f * Mathf.PI * Mathf.Max(0.1f, hz);
            float z = Mathf.Clamp(damping, 0.05f, 0.95f);
            float s = Mathf.Sqrt(1f - z * z);
            float f = Mathf.Exp(-z / s * Mathf.Atan2(s, z));   // peak = v0 / w * f
            return peak * w / f;
        }

        // worldDir: direction the hit pushes (attacker -> monster). Zero = rock straight back.
        public void RecoilFrom(Vector3 worldDir, bool crit)
        {
            var P = Profile;
            if (P == null || !P.RecoilEnabled) return;
            worldDir.y = 0f;
            if (worldDir.sqrMagnitude < 1e-6f) worldDir = -HeadingDir();
            Vector3 l = transform.InverseTransformDirection(worldDir.normalized);   // Visual's parent frame
            float deg = P.RecoilDeg * (crit ? P.RecoilCritMul : 1f);
            float k = KickForPeak(deg, P.RecoilHz, P.RecoilDamping);
            // +x euler tips the top toward +z, +z euler tips it toward -x: tip the top along the push
            _recPitch.Kick(l.z * k);
            _recRoll.Kick(-l.x * k);
            _recHop.Kick(KickForPeak(P.RecoilHop * (crit ? P.RecoilCritMul : 1f), P.RecoilHz, P.RecoilDamping));
        }

        partial void StepRecoil(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale)
        {
            var P = Profile;
            if (P == null || !P.RecoilEnabled) return;
            float hz = P.RecoilHz, d = P.RecoilDamping;
            float pitch = Mathf.Clamp(_recPitch.Step(0f, hz, d, dt), -P.RecoilMaxDeg, P.RecoilMaxDeg);
            float roll = Mathf.Clamp(_recRoll.Step(0f, hz, d, dt), -P.RecoilMaxDeg, P.RecoilMaxDeg);
            float hop = _recHop.Step(0f, hz, d, dt);
            euler.x += pitch;
            euler.z += roll;
            pos.y += Mathf.Max(0f, hop);   // pops up, never sinks into the ground
        }
    }
}
