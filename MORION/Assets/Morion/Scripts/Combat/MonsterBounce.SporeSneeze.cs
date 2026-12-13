using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // MMOTION_SPORESNEEZE: when her mushroom ring looses its healing spores (Player/PlayerController.SporeRing), the
    // creatures close to her sneeze, each a moment apart: a breath in (rearing back and stretching up), then a snap
    // forward with a little pop on the hit recoil's spring, sneezing out a few spores. Its next bite waits a little,
    // so the sneeze buys her a breath; that wait is gameplay, so it is off in automated runs unless a test turns it
    // on. Numbers: CreatureMotionProfile.SporeSneeze*.
    public partial class MonsterBounce
    {
        internal static bool SneezeLiveForTest;
        internal static bool SneezeLive => MonsterAI.AutoRuns || SneezeLiveForTest;
        float _snAt = -1f;
        bool _snOn, _snSnapped;
        public int Sneezes { get; private set; }
        public bool Sneezing => _snOn;
        public float SneezeLeanNow { get; private set; }

        // Rule: how far into the breath in (0..1, eased) at `t` seconds of `inhale`.
        public static float SneezeInhale(float t, float inhale)
        {
            if (inhale <= 0f) return 1f;
            float u = Mathf.Clamp01(t / inhale);
            return u * u * (3f - 2f * u);
        }

        public bool StartSneeze(float delay)
        {
            var P = Profile;
            if (P == null || !P.SporeSneezeEnabled || _snOn || (_body != null && _body.IsDead)) return false;
            if (_ai != null && _ai.Vanished) return false;
            _snAt = Time.time + Mathf.Max(0f, delay);
            _snOn = true; _snSnapped = false;
            return true;
        }

        // Every creature within its radius of `at` starts a sneeze. Returns how many did.
        public static int SneezeAround(Vector3 at)
        {
            int n = 0;
            foreach (var b in Object.FindObjectsByType<MonsterBounce>(FindObjectsSortMode.None))
            {
                if (b == null || !b.isActiveAndEnabled || b.Profile == null || !b.Profile.SporeSneezeEnabled) continue;
                Vector3 d = b.transform.position - at; d.y = 0f;
                if (d.magnitude > b.Profile.SporeSneezeRadius) continue;
                if (!b.StartSneeze(Random.Range(0f, Mathf.Max(0f, b.Profile.SporeSneezeJitter)))) continue;
                if (SneezeLive && b._ai != null) b._ai.SneezeHold(b.Profile.SporeSneezeBiteHold);
                n++;
            }
            return n;
        }

        partial void StepSneeze(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale)
        {
            SneezeLeanNow = 0f;
            if (!_snOn) return;
            var P = Profile;
            if (P == null || (_body != null && _body.IsDead)) { _snOn = false; return; }
            float t = Time.time - _snAt;
            if (t < 0f) return;
            float inh = Mathf.Max(0.05f, P.SporeSneezeInhale);
            if (t < inh)
            {
                float u = SneezeInhale(t, inh);
                float lean = P.SporeSneezeInhaleDeg * u;
                Vector3 l = transform.InverseTransformDirection(HeadingDir());   // its facing in the Visual's parent frame
                euler.x -= l.z * lean; euler.z += l.x * lean;   // the top tips back, away from its face: breathing in
                float st = Mathf.Max(0f, P.SporeSneezeStretch) * u;
                scale.y *= 1f + st; scale.x *= 1f - st * 0.5f; scale.z *= 1f - st * 0.5f;
                SneezeLeanNow = lean;
                return;
            }
            if (!_snSnapped)
            {
                _snSnapped = true;
                if (P.RecoilEnabled)
                {
                    Vector3 l = transform.InverseTransformDirection(HeadingDir());
                    float k = KickForPeak(P.SporeSneezeSnapDeg, P.RecoilHz, P.RecoilDamping);
                    _recPitch.Kick(l.z * k); _recRoll.Kick(-l.x * k);   // the top snaps forward, toward its face
                    _recHop.Kick(KickForPeak(P.SporeSneezeHop, P.RecoilHz, P.RecoilDamping));
                }
                var hf = HitFeedback.Instance;
                if (hf != null && P.SporeSneezePuff > 0) hf.Burst(transform.position + HeadingDir() * 0.5f + Vector3.up * 0.5f, P.SporeSneezePuff, P.SporeSneezeColor);
                Sneezes++;
            }
            if (t > inh + 0.6f) _snOn = false;
        }

        internal void SneezeClearForTest() { _snOn = false; _snSnapped = false; }
    }
}
