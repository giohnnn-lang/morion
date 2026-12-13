using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // MMOTION_STEAMSHY: when her heated iron longsword cools with a hiss of steam (PlayerController.IronTemper), any
    // creature close by flinches away from the sound: a little start upward, then it leans and shrinks away from the
    // blade and slowly eases back, more the nearer it was. Pure look; its real position and facing are the AI's.
    // Numbers: CreatureMotionProfile.SteamShy*.
    public partial class MonsterBounce
    {
        float _ssT = -1f, _ssMul = 1f;
        Vector2 _ssAway;   // local x/z of the hiss, flattened and normalised
        public int SteamShies { get; private set; }
        public bool SteamShying => _ssT >= 0f;
        public float SteamShyPitchNow { get; private set; }
        public float SteamShyRollNow { get; private set; }

        // Rules: the flinch's size at distance d inside radius r (1 beside the blade, edge share at the rim, 0 beyond),
        // and its shape over progress k (fast in, held, eased out; 0 at both ends) and the start's hop (early only).
        public static float SteamShySize(float d, float r, float edge)
        {
            if (r <= 0f || d > r) return 0f;
            return Mathf.Lerp(1f, Mathf.Clamp01(edge), Mathf.Clamp01(d / r));
        }
        public static float SteamShyShape(float k)
            => k <= 0f || k >= 1f ? 0f : Mathf.Min(1f, k / 0.12f) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 1f, k)));
        public static float SteamShyHopArc(float k) => k <= 0f || k >= 0.3f ? 0f : Mathf.Sin(Mathf.PI * k / 0.3f);

        // Flinch away from a hiss at world point `at`; false when out of reach, dead or switched off.
        internal bool SteamShy(Vector3 at)
        {
            var P = Profile;
            if (P == null || !P.SteamShyEnabled || (_body != null && _body.IsDead)) return false;
            var to = at - transform.position; to.y = 0f;
            float size = SteamShySize(to.magnitude, P.SteamShyRadius, P.SteamShyEdgeShare);
            if (size <= 0f) return false;
            var local = transform.InverseTransformDirection(to);
            var flat = new Vector2(local.x, local.z);
            _ssAway = flat.sqrMagnitude > 1e-6f ? flat.normalized : new Vector2(0f, 1f);   // right on top of it: treat it as in front
            _ssMul = size;
            _ssT = 0f;
            SteamShies++;
            return true;
        }

        partial void StepSteamShy(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale)
        {
            if (_ssT < 0f) { SteamShyPitchNow = 0f; SteamShyRollNow = 0f; return; }
            var P = Profile;
            float len = P != null ? Mathf.Max(0.05f, P.SteamShySeconds) : 0.8f;
            _ssT += dt;
            float k = _ssT / len;
            if (P == null || k >= 1f) { _ssT = -1f; SteamShyPitchNow = 0f; SteamShyRollNow = 0f; return; }
            float s = SteamShyShape(k) * _ssMul;
            // lean the top away from the hiss: a hiss in front (+z) tips it back (-x pitch); on its right (+x) rolls it left (+z roll)
            SteamShyPitchNow = -_ssAway.y * P.SteamShyLeanDeg * s;
            SteamShyRollNow = _ssAway.x * P.SteamShyLeanDeg * s;
            euler.x += SteamShyPitchNow;
            euler.z += SteamShyRollNow;
            pos.y += P.SteamShyHop * _ssMul * SteamShyHopArc(k);
            float cr = Mathf.Clamp01(P.SteamShyCrouch * s);
            scale.y *= 1f - cr;
            float side = 1f / Mathf.Sqrt(Mathf.Max(0.1f, 1f - cr));   // keep its volume: wider as it shrinks down
            scale.x *= side; scale.z *= side;
        }

        internal void SteamShyClearForTest() { _ssT = -1f; }
    }
}
