using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Camera framing A/B (higher, wider quarter view; off = the scene camera's own values)")]
        [Tooltip("When on, the follow camera starts at FramingDistance and widens its FOV by FramingFovOffset. The wheel still zooms 5..15 m.")]
        public bool FramingEnabled = false;
        public float FramingDistance = 10.5f;
        [Tooltip("Degrees added to the scene camera's field of view.")]
        public float FramingFovOffset = 5f;
    }
}
