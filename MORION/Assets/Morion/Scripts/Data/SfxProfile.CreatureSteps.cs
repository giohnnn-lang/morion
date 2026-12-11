using UnityEngine;

namespace Morion.Data
{
    public partial class SfxProfile
    {
        [Header("Creature footfalls (MonsterBounce touchdowns -> Sfx.PlayCreatureStep)")]
        [Tooltip("Soft paw pads (a wet blob for the HitSquishSpecies) when a creature's hop lands. Off = silent hops (old rule).")]
        public bool CreatureStepsEnabled = true;
        [Tooltip("Level of a creature touchdown next to her, before the surface level (StepStoneVolume / StepWoodVolume).")]
        [Range(0f, 1f)] public float CreatureStep = 0.08f;
        [Tooltip("Shortest gap between two creature touchdown sounds (s), shared by every creature, so a pack doesn't rattle.")]
        public float CreatureStepMinGap = 0.07f;
        [Tooltip("Full level within Near metres of her, fading smoothly to silent at Far.")]
        public float CreatureStepNear = 3.5f;
        public float CreatureStepFar = 13f;
        [Tooltip("Pitch of the paw on stone and on wood (soil = 1): stone a little brighter, wood a little lower.")]
        public float CreatureStepStonePitch = 1.2f;
        public float CreatureStepWoodPitch = 0.9f;
        [Tooltip("Level of the blob that squishy species make instead of a paw, relative to CreatureStep.")]
        [Range(0f, 1.5f)] public float CreatureStepBlobMix = 0.9f;
    }
}
