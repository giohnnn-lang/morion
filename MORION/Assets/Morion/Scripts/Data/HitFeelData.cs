using UnityEngine;

namespace Morion.Data
{
    // Tunables for combat "game feel". Lives in Resources/MorionFeel/HitFeel.asset (FeelSetup creates it).
    // Partial: each feel feature adds its own fields in HitFeelData.<Feature>.cs (missing fields take the code default).
    [CreateAssetMenu(menuName = "Morion/Hit Feel", fileName = "HitFeel")]
    public partial class HitFeelData : ScriptableObject
    {
        [Header("Hit stop (real seconds at reduced time scale)")]
        public float HitStopTimeScale = 0.05f;
        public float HitStopNormal = 0.04f;
        public float HitStopCrit = 0.08f;
        public float HitStopKill = 0.13f;

        [Header("Camera shake (meters)")]
        public float ShakeNormal = 0.06f;
        public float ShakeCrit = 0.14f;
        public float ShakeKill = 0.22f;
        public float ShakePlayerHit = 0.18f;
        public float ShakeDuration = 0.2f;

        [Header("Hit flash")]
        public float FlashDuration = 0.1f;
        public Material FlashMaterial;        // additive white overlay for monsters
        public Material PlayerFlashMaterial;  // additive red overlay for the heroine

        [Header("Squash punch on the monster visual")]
        public float PunchScale = 0.16f;
        public float PunchDuration = 0.16f;

        [Header("Spark burst")]
        public Material SparkMaterial;
        public int SparksNormal = 10;
        public int SparksCrit = 18;
        public int SparksKill = 30;
        public float SparkSpeed = 4.5f;
        public float SparkLifetime = 0.35f;
        public float SparkSize = 0.12f;
        public Color SparkColor = new Color(1f, 0.8f, 0.42f);
        public Color CritColor = new Color(1f, 0.7f, 0.2f);
        public Color KillColor = new Color(0.6f, 1f, 0.6f);
    }
}
