using UnityEngine;

namespace Morion.Combat
{
    // Hit-stop shudder: while the world is frozen by the hit stop, the struck body shakes quickly back and forth
    // along the blow and calms to rest by the end, so the frozen frame still reads as a hard contact. Real time.
    // MonsterBounce and BossPulse add ShudderWorld to their visual offset. Tunables: HitFeelData.Shudder*.
    public partial class HitPunch
    {
        float _shkStart = -1f, _shkSecs, _shkAmp, _shkHz = 28f;
        Vector3 _shkDir;

        public static int Shudders { get; private set; }
        public float ShudderSeconds => _shkSecs;
        public float ShudderAmp => _shkAmp;
        public Vector3 ShudderDir => _shkDir;

        public void Shudder(Vector3 worldDir, float seconds, float amp, float hz)
        {
            worldDir.y = 0f;
            if (worldDir.sqrMagnitude < 1e-6f || seconds <= 0f || amp <= 0f) return;
            _shkDir = worldDir.normalized; _shkSecs = seconds; _shkAmp = amp; _shkHz = Mathf.Max(1f, hz);
            _shkStart = Time.realtimeSinceStartup;
            Shudders++;
        }

        // Signed travel (m) t real seconds in: starts at 0, alternates sides, fades to exactly 0 at `seconds`.
        public static float ShudderAt(float t, float seconds, float amp, float hz)
        {
            if (t <= 0f || seconds <= 0f || t >= seconds || amp <= 0f) return 0f;
            return Mathf.Sin(t * hz * 2f * Mathf.PI) * amp * (1f - t / seconds);
        }

        public bool Shuddering => _shkStart >= 0f && Time.realtimeSinceStartup - _shkStart < _shkSecs;

        public Vector3 ShudderWorld
        {
            get
            {
                if (_shkStart < 0f) return Vector3.zero;
                float s = ShudderAt(Time.realtimeSinceStartup - _shkStart, _shkSecs, _shkAmp, _shkHz);
                return s == 0f ? Vector3.zero : _shkDir * s;
            }
        }

        // ShudderWorld in the space of `parent` (a visual's parent), for a local-position offset.
        public Vector3 ShudderLocal(Transform parent)
        {
            Vector3 w = ShudderWorld;
            if (w == Vector3.zero || parent == null) return w;
            return parent.InverseTransformVector(w);
        }
    }
}
