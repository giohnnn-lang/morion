using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Novice luck (PlayerController.NoviceLuck): the trainee's wooden sword brings beginner's luck every few blows")]
        public bool NoviceLuckEnabled = true;
        [Tooltip("ItemData.Id of the training swords.")]
        public string[] NoviceLuckItems = { "novice_sword" };
        [Tooltip("Every this many landed swings, the next one is lucky, and bites this much harder (multiplier).")]
        public int NoviceLuckEvery = 5;
        public float NoviceLuckMul = 1.6f;
        [Tooltip("The word shown over a creature a lucky swing hits, the sparkles round it, and their colour.")]
        public string NoviceLuckText = "행운!";
        public int NoviceLuckSparks = 10;
        public Color NoviceLuckColor = new Color(0.62f, 1f, 0.5f, 1f);
    }
}
