using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Trees/houses between camera and heroine (drawn as shadow only while they hide her)")]
        [Tooltip("Off = never hide anything (trees may cover her).")]
        public bool OccluderHideEnabled = true;
        [Tooltip("An object must keep covering her this long (s) before it hides, so walking past a trunk does not blink it out.")]
        public float OccluderHideDelay = 0.18f;
        [Tooltip("Once clear, it comes back after this long (s), so it does not flicker on and off at the edge.")]
        public float OccluderShowDelay = 0.5f;
        [Tooltip("Objects count as a rounded column this wide (fraction of their footprint half-size), not their whole box, so a canopy corner grazing the view line does not hide the tree.")]
        [Range(0.2f, 1f)] public float OccluderRadiusScale = 0.55f;
        [Tooltip("Only the part of the view line ending this far (m) before her head counts, so things right beside or behind her never hide.")]
        public float OccluderHeadClear = 0.8f;
    }
}
