using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Blob shadow under a hop (BlobShadows.Lift): creatures hop and pounce with their body, not their root")]
        [Tooltip("Let a creature's hop and pounce lift it off its shadow (fainter, wider) and carry the shadow under it.")]
        public bool BlobFollowVisual = true;
        [Tooltip("Share of the body's lift above its root that counts as height for the shadow.")]
        [Range(0f, 1.5f)] public float BlobLiftShare = 1f;
        [Tooltip("Share of the body's sideways offset (a pounce reaching forward) the shadow follows.")]
        [Range(0f, 1f)] public float BlobFollowXZShare = 1f;
    }
}
