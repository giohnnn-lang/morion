using UnityEngine;

namespace Morion.Data
{
    public partial class SfxProfile
    {
        [Header("Footsteps by ground (Systems/StepSurfaces)")]
        [Tooltip("Steps on stone and wood get their own sound; everything else (grass, soil, dirt paths) keeps the soft step.")]
        public bool StepSurfacesEnabled = true;
        [Tooltip("Comma-separated words: a ground whose object or material name contains one of them is stone.")]
        public string StepStoneKeys = "stone,rock,cobble,brick,pave,floor,pedestal,stair,tile,marble";
        [Tooltip("Comma-separated words for wood (checked before stone).")]
        public string StepWoodKeys = "wood,plank,bridge,deck,dock,board,crate,barrel,log";
        [Tooltip("Level of the stone and wood steps relative to Step / StepRun.")]
        [Range(0f, 2f)] public float StepStoneVolume = 0.9f;
        [Range(0f, 2f)] public float StepWoodVolume = 1f;
    }
}
