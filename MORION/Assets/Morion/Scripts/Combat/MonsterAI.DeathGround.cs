using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    // A defeated monster's landing reacts to the ground: soil, stone or wood coloured dust, a ripple through
    // grass, or a splash with a ring in pond water (no dust there). Numbers: LookProfile.DeathGround.
    public partial class MonsterAI
    {
        public string LastDeathGround { get; private set; } = "";
        public bool LastDeathRipple { get; private set; }
        public bool LastDeathOnGrass { get; private set; }

        public static Color DeathDustFor(LookProfile L, StepSurface s)
            => s == StepSurface.Stone ? L.DeathStoneDustColor : s == StepSurface.Wood ? L.DeathWoodDustColor : L.DeathDustColor;

        // Reacts to the ground at `at`. Returns true when it landed in water (the caller then raises no dust).
        bool DeathGround(Vector3 at, out Color dust)
        {
            var L = Morion.UiSkin.Look;
            dust = L.DeathDustColor;
            LastDeathRipple = false; LastDeathOnGrass = false;
            if (!L.DeathGroundEnabled) { LastDeathGround = "off"; return false; }
            if (Wading.InWater(at) && Wading.Instance != null)
            {
                LastDeathGround = "water";
                Wading.Instance.Splash(at, Mathf.Max(0, L.DeathWaterDroplets), Mathf.Max(0.1f, L.DeathWaterScale));
                Sfx.PlayWade(0.9f, Random.Range(0.9f, 1.05f));
                return true;
            }
            var s = StepSurfaces.At(at, transform);
            LastDeathGround = s.ToString();
            dust = DeathDustFor(L, s);
            LastDeathOnGrass = GrassField.OverGrass(at, transform, out _);
            if (LastDeathOnGrass) LastDeathRipple = GrassField.Stomp(at, L.DeathGrassBend, transform);
            return false;
        }
    }
}
