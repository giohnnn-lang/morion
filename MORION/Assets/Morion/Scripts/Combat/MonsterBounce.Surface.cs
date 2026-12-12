using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    // A creature's touchdown reads the ground the way her steps do (StepSurfaces): the dust takes the ground's
    // colour, stone and wood throw fewer puffs, and a soft paw pad (a wet blob for squishy species) is heard,
    // quieter the farther it is from her and at a walk than at a run. Bigger strides sound lower.
    // Numbers: CreatureMotionProfile.Touchdown and SfxProfile.CreatureSteps.
    public partial class MonsterBounce
    {
        public StepSurface LastTouchdownSurface { get; private set; }
        public Color LastTouchdownDust { get; private set; }
        public int LastTouchdownPuffs { get; private set; }
        public float LastTouchdownDistance { get; private set; } = -1f;
        public bool LastTouchdownHeard { get; private set; }

        static Transform _ear;
        static float _earLookedAt = -10f;

        void TouchdownFx()
        {
            var P = Profile;
            bool read = P == null || P.TouchdownSurfaceEnabled;
            var surface = read ? StepSurfaces.At(transform.position, transform) : StepSurface.Soil;
            int baseline = P != null ? P.TouchdownPuffs : 2;
            LastTouchdownSurface = surface;
            LastTouchdownDust = P != null ? DustColorFor(surface, P) : DustColor;
            LastTouchdownPuffs = P != null ? PuffsFor(baseline, surface, P.TouchdownHardPuffShare) : baseline;
            if (HitFeedback.Instance != null && LastTouchdownPuffs > 0)
                HitFeedback.Instance.Burst(transform.position + Vector3.up * 0.12f, LastTouchdownPuffs, LastTouchdownDust);
            Footprints.LeavePaws(_id, transform.position, HeadingDir(), surface, transform, transform.position.y);   // paws only, soft ground
            Footprints.LeaveSmear(_id, transform.position, Mathf.Abs(transform.lossyScale.x), transform, transform.position.y);   // slimes: wet patch

            LastTouchdownHeard = false;
            if (!read) return;
            var ear = Ear();
            Vector3 d = ear != null ? ear.position - transform.position : Vector3.zero;
            d.y = 0f;
            LastTouchdownDistance = ear != null ? d.magnitude : -1f;
            float level = Mathf.Lerp(P != null ? P.TouchdownWalkLevel : 0.6f, 1f, Mathf.Clamp01(_energy));
            LastTouchdownHeard = Sfx.PlayCreatureStep(surface, Sfx.IsSquishy(_id), LastTouchdownDistance, PitchFor(P), level);
        }

        // The heroine (where the player listens from); looked up at most once a second while missing.
        static Transform Ear()
        {
            if (_ear == null && Time.unscaledTime - _earLookedAt > 1f)
            {
                _earLookedAt = Time.unscaledTime;
                var pc = Object.FindAnyObjectByType<Morion.Player.PlayerController>();
                _ear = pc != null ? pc.transform : null;
            }
            return _ear;
        }

        public static Color DustColorFor(StepSurface surface, CreatureMotionProfile P)
            => surface == StepSurface.Stone ? P.TouchdownStoneDustColor
             : surface == StepSurface.Wood ? P.TouchdownWoodDustColor : P.TouchdownSoilDustColor;

        // Soil keeps every puff; hard ground keeps `hardShare` of them, rounded half up.
        public static int PuffsFor(int count, StepSurface surface, float hardShare)
            => surface == StepSurface.Soil ? count : Mathf.FloorToInt(count * Mathf.Clamp01(hardShare) + 0.5f);

        // Bigger strides (bigger creatures) sound lower.
        public static float PitchFor(CreatureMotionProfile P)
        {
            if (P == null) return 1f;
            float ratio = Mathf.Max(0.05f, P.TouchdownRefStride) / Mathf.Max(0.05f, P.CycleDist);
            return Mathf.Clamp(P.TouchdownStepPitch * Mathf.Pow(ratio, P.TouchdownPitchBySize), 0.5f, 2f);
        }
    }
}
