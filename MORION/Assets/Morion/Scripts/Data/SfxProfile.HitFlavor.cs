using UnityEngine;

namespace Morion.Data
{
    public partial class SfxProfile
    {
        [Header("Hit flavour by creature (Sfx.PlayHit)")]
        [Tooltip("Comma-separated species ids whose hits get a soft wet squish layered under the usual hit sound.")]
        public string HitSquishSpecies = "slime,slime_king,shroom";
        [Tooltip("Level of the squish layer relative to Hit / Crit / Kill. 0 = off.")]
        [Range(0f, 1.5f)] public float HitSquishMix = 0.8f;
    }
}
