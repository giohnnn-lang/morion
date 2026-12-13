using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    // MMOTION_WINDLEAN: when the gusts pick up (WindDirector.Gust01 above WindLeanFrom) every creature leans with the
    // wind, the way the grass and the pond reeds already do (PondPlants.WindDir), hunkers a little lower and wider, and
    // flutters on top of it. The lean follows the gust smoothly, so it swells and settles with each gust rather than
    // snapping. It is pure look: no effect on movement or fights. Numbers: CreatureMotionProfile.WindLean*.
    public partial class MonsterBounce
    {
        internal static float? WindGustForTest;   // self-tests: pretend the gust is this (0..1)
        float _windShare, _windT;
        public float WindLeanShare => _windShare;          // the smoothed push, 0..1
        public Vector3 WindLeanTilt { get; private set; }  // this frame's (pitch, 0, roll) added by the wind, deg

        // Rule: how hard a gust of `gust01` pushes (0 at or below `from`, 1 at a full gust).
        public static float WindPush(float gust01, float from)
        {
            float f = Mathf.Clamp(from, 0f, 0.99f);
            return Mathf.Clamp01((Mathf.Clamp01(gust01) - f) / (1f - f));
        }

        // The wind's heading over the ground, the same one the reeds lean along.
        public static Vector3 WindWorld => new Vector3(PondPlants.WindDir.x, 0f, PondPlants.WindDir.y).normalized;

        static float GustNow => WindGustForTest ?? (WindDirector.Instance != null && Morion.UiSkin.Look != null && Morion.UiSkin.Look.WindEnabled ? WindDirector.Instance.Gust01 : 0f);

        partial void StepWindLean(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale)
        {
            var P = Profile;
            bool still = P == null || !P.WindLeanEnabled || (_body != null && _body.IsDead) || (_ai != null && _ai.Vanished);
            float want = still ? 0f : WindPush(GustNow, P.WindLeanFrom);
            float follow = P != null ? Mathf.Max(0.1f, P.WindLeanFollow) : 3f;
            _windShare = Mathf.MoveTowards(_windShare, want, follow * Mathf.Max(0f, dt));
            if (_windShare <= 1e-4f || P == null) { WindLeanTilt = Vector3.zero; _windT = 0f; return; }
            _windT += dt;
            float flutter = TrembleWave(_windT, P.WindLeanFlutterHz) * P.WindLeanFlutterDeg;
            float deg = (P.WindLeanDeg + flutter) * _windShare;
            Vector3 l = transform.InverseTransformDirection(WindWorld);   // the wind in the Visual's parent frame
            var tilt = new Vector3(l.z * deg, 0f, -l.x * deg);            // the top tips over toward where the wind blows
            euler += tilt;
            WindLeanTilt = tilt;
            float h = Mathf.Clamp(P.WindLeanHunker, 0f, 0.5f) * _windShare;
            scale.y *= 1f - h;
            scale.x *= 1f + h * 0.5f;
            scale.z *= 1f + h * 0.5f;
        }
    }
}
