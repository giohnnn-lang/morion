using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Nuzzle (MonsterBounce.Nuzzle): calm creatures standing near each other now and then lean over and rub against one another")]
        public bool NuzzleEnabled = true;
        [Tooltip("Standing still this long (s) before the first nuzzle, then roughly every this many s (each creature keeps its own uneven rhythm).")]
        public float NuzzleAfter = 5f;
        public float NuzzleEvery = 14f;
        [Tooltip("How near a calm neighbour must be (m); a nuzzle ends if they drift further than this times 1.5.")]
        public float NuzzleRadius = 2.2f;
        [Tooltip("How long one nuzzle lasts (s).")]
        public float NuzzleSeconds = 1.6f;
        [Tooltip("How far it leans toward the neighbour (deg) and turns its face to it (deg at most).")]
        public float NuzzleLeanDeg = 14f;
        public float NuzzleTurnDeg = 35f;
        [Tooltip("The rubbing: side-to-side sway (deg) at this rate (per s), with a little squash (share) on each rub.")]
        public float NuzzleRubDeg = 6f;
        public float NuzzleRubHz = 2.6f;
        public float NuzzleSquish = 0.05f;
        [Tooltip("How much the neighbour leans back in answer (share of the lean, 0 = not at all).")]
        [Range(0f, 1f)] public float NuzzleAnswerShare = 0.7f;
    }
}
