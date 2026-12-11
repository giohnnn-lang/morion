using UnityEngine;
using Morion.Combat;
using Morion.Systems;

namespace Morion.Player
{
    // What a dodge kick or a landing throws up depends on the ground under her: soil dust, grey stone dust or
    // brown wood dust (the colours of her footsteps), fewer puffs on hard ground, and a splash with a ripple in
    // pond water. Numbers: HeroineMotionProfile.Dust and FootfallSurface.
    public partial class PlayerController
    {
        public string LastKickGround { get; private set; } = "";
        public int LastKickPuffs { get; private set; }
        public Color LastKickColor { get; private set; }

        // Splash size for a kick of `count` puffs.
        public static float KickWaterScale(Morion.Data.HeroineMotionProfile P, int count)
        {
            float t = Mathf.Clamp01(count / (float)Mathf.Max(1, P.KickWaterFullPuffs));
            return Mathf.Lerp(P.KickWaterScaleMin, P.KickWaterScaleMax, t);
        }

        void KickGround(int count)
        {
            if (count <= 0) return;
            var P = MP;
            Vector3 feet = transform.position;
            if (P.KickBySurface && Wading.InWater(feet) && Wading.Instance != null)
            {
                LastKickGround = "water";
                LastKickPuffs = 0;
                Wading.Instance.Splash(feet, count * Mathf.Max(0, P.KickWaterDropletsPerPuff), KickWaterScale(P, count));
                return;
            }
            var surface = P.KickBySurface ? StepSurfaces.At(feet, transform) : StepSurface.Soil;
            LastKickGround = surface.ToString();
            LastKickColor = HeroineMotion.DustColorFor(surface, P);
            LastKickPuffs = HeroineMotion.PuffsFor(count, surface, P.FootfallHardPuffShare);
            var hf = HitFeedback.Instance;
            if (hf != null && LastKickPuffs > 0) hf.Burst(feet + Vector3.up * 0.12f, LastKickPuffs, LastKickColor);
        }
    }
}
