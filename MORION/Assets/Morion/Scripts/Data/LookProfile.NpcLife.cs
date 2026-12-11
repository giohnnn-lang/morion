using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("NPC life: villagers turn to face her when she comes near, breathe, and bounce to greet or celebrate")]
        public bool NpcLifeEnabled = true;
        [Tooltip("She is noticed inside this distance (m); they look back to where they stood after she leaves.")]
        public float NpcFaceRange = 4.5f;
        public float NpcReturnDelay = 1.5f;
        [Tooltip("Most they turn away from their own facing (deg), and how quickly (1/s).")]
        public float NpcMaxTurn = 70f;
        public float NpcTurnRate = 5f;
        [Tooltip("Breathing: chest rise (scale) and breaths per second.")]
        public float NpcBreathAmp = 0.012f;
        public float NpcBreathHz = 0.32f;
        [Tooltip("Greeting bounce when she arrives (not again within NpcGreetGap s); a bigger double bounce when a quest is handed in.")]
        public float NpcGreetBounce = 0.07f;
        public float NpcGreetGap = 25f;
        public float NpcCheerBounce = 0.12f;
        [Tooltip("Bounce spring (stiffness, damping).")]
        public float NpcBounceSpring = 120f;
        public float NpcBounceDamping = 7f;
    }
}
