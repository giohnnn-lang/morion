using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Falling leaves follow the shared wind (Systems/AmbientMotes.Wind)")]
        [Tooltip("How much of the wind's gusts the leaves' sideways drift takes (0 = fixed LeafWind, 1 = full).")]
        [Range(0f, 1f)] public float LeafWindFollow = 1f;
        [Tooltip("How much of the wind's gusts the leaves' tumbling takes (0 = fixed LeafSway, 1 = full).")]
        [Range(0f, 1f)] public float LeafSwayFollow = 0.6f;
    }
}
