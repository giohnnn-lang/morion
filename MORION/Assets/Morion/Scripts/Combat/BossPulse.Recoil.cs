using UnityEngine;
using Morion.Core;

namespace Morion.Combat
{
    // Directional hit recoil for the slime-king boss: the body tips away from the attacker
    // (Combatant.LastHitDirection), slides a little along the hit and rocks back with one heavy overshoot.
    // Applied to the MotionPivot only (base stays put, root and CharacterController untouched), in world
    // space so it reads the same whichever way the boss faces. The old random-side wobble is turned down.
    public partial class BossPulse
    {
        Spring _recX, _recZ, _shoveX, _shoveZ;

        // World-space tip vector (deg; its direction is where the top leans) and slide (m).
        public Vector3 RecoilTilt => new Vector3(_recX.Value, 0f, _recZ.Value);
        public Vector3 RecoilShove => new Vector3(_shoveX.Value, 0f, _shoveZ.Value);

        bool RecoilOn => Detailed && Profile.BossRecoilEnabled;

        partial void AdjustHitWobble(ref float wobbleKick)
        {
            if (RecoilOn) wobbleKick *= Profile.BossRecoilRandomWobble;
        }

        partial void OnHitRecoil(bool crit)
        {
            if (_body != null) RecoilFrom(_body.LastHitDirection, crit);
        }

        // Velocity kick that makes a spring (from rest) peak at about 'peak'.
        static float KickForPeak(float peak, float hz, float damping)
        {
            float w = 2f * Mathf.PI * Mathf.Max(0.1f, hz);
            float z = Mathf.Clamp(damping, 0.05f, 0.95f);
            float s = Mathf.Sqrt(1f - z * z);
            return peak * w / Mathf.Exp(-z / s * Mathf.Atan2(s, z));
        }

        // worldDir: direction the hit pushes (attacker -> boss). Zero = rock straight back from its heading.
        public void RecoilFrom(Vector3 worldDir, bool crit)
        {
            if (!RecoilOn) return;
            var P = Profile;
            worldDir.y = 0f;
            if (worldDir.sqrMagnitude < 1e-6f) worldDir = -HeadingDir();
            worldDir.Normalize();
            float m = crit ? P.BossRecoilCritMul : 1f;
            float k = KickForPeak(P.BossRecoilDeg * m, P.BossRecoilHz, P.BossRecoilDamping);
            float ks = KickForPeak(P.BossRecoilShove * m, P.BossRecoilHz, P.BossRecoilDamping);
            _recX.Kick(worldDir.x * k); _recZ.Kick(worldDir.z * k);
            _shoveX.Kick(worldDir.x * ks); _shoveZ.Kick(worldDir.z * ks);
        }

        partial void StepRecoil(float dt, ref Quaternion worldDelta, ref Vector3 worldOffset)
        {
            if (!RecoilOn) return;
            var P = Profile;
            float hz = P.BossRecoilHz, d = P.BossRecoilDamping;
            Vector3 tip = new Vector3(_recX.Step(0f, hz, d, dt), 0f, _recZ.Step(0f, hz, d, dt));
            Vector3 shove = new Vector3(_shoveX.Step(0f, hz, d, dt), 0f, _shoveZ.Step(0f, hz, d, dt));
            float deg = Mathf.Min(tip.magnitude, P.BossRecoilMaxDeg);
            // Rotating up about cross(up, dir) by +deg tips the top toward dir; the pivot is at the base.
            if (deg > 1e-3f) worldDelta = Quaternion.AngleAxis(deg, Vector3.Cross(Vector3.up, tip.normalized)) * worldDelta;
            worldOffset += Vector3.ClampMagnitude(shove, P.BossRecoilMaxShove);
        }
    }
}
