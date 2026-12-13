using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Parry (PlayerController.Parry): L raises her blade briefly; a bite landing inside the window is turned aside")]
        public bool ParryEnabled = true;
        [Tooltip("The key that raises her blade (the HUD's ParryHudKey and help line show it as L by default).")]
        public KeyCode ParryKey = KeyCode.L;
        [Tooltip("How long the blade stays raised (s), and the wait before the next press (s).")]
        public float ParryWindow = 0.24f;
        public float ParryCooldown = 0.9f;
        [Tooltip("Share of the cooldown a good parry gives back (1 = ready again at once).")]
        [Range(0f, 1f)] public float ParryRefund = 1f;
        [Tooltip("Look: colour, sparks on the raise and on the catch, a short freeze (real s), shake, ground ring (m) and the word.")]
        public Color ParryColor = new Color(0.86f, 0.94f, 1f, 1f);
        public int ParryRaiseSparks = 3;
        public int ParrySparks = 20;
        public float ParryStop = 0.08f;
        public float ParryShake = 0.08f;
        public float ParryRing = 1.1f;
        public string ParryText = "팅!";
    }
}
