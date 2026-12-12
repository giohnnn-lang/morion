using UnityEngine;

namespace Morion.Data
{
    public partial class HitFeelData
    {
        [Header("Freeze (Combat/Frozen): a second ice nova on a creature still chilled by the first freezes it solid in a shell of ice crystals; a hit on it shatters the shell for a bonus critical hit")]
        public bool FreezeEnabled = true;
        [Tooltip("How long it stays frozen (s); a boss only this share of it. While frozen it neither moves nor attacks.")]
        public float FreezeSeconds = 1.5f;
        public float FreezeBossShare = 0.5f;
        [Tooltip("After it thaws or shatters it cannot be frozen again for this long (s).")]
        public float FreezeCooldown = 4f;
        public string FreezeText = "꽁꽁";
        [Tooltip("Ice shell: crystal count, crystal height and width (m, scaled by the creature's size), how long the crystals take to grow and to melt away when it thaws (s).")]
        public int FreezeCrystals = 11;
        public float FreezeCrystalHeight = 0.55f;
        public float FreezeCrystalWidth = 0.13f;
        public float FreezeGrowSeconds = 0.14f;
        public float FreezeThawSeconds = 0.35f;
        [Tooltip("Ice colour and glow of the shell, the ring on the ground and the light when it freezes.")]
        public Color FreezeColor = new Color(0.62f, 0.86f, 1.00f, 1f);
        public float FreezeBrightness = 1.1f;
        public float FreezeRingRadius = 1.8f;
        public float FreezeLight = 3f;
        [Tooltip("A hit on a frozen creature shatters the shell: the hit is raised by this share and counts as critical; the chill ends.")]
        public float ShatterShare = 0.5f;
        public string ShatterText = "산산조각";
        [Tooltip("Shatter look: ice shards thrown, camera shake, hit stop (real s), ring (m).")]
        public int ShatterShards = 24;
        public float ShatterShake = 0.22f;
        public float ShatterStop = 0.05f;
        public float ShatterRingRadius = 2.2f;
    }
}
