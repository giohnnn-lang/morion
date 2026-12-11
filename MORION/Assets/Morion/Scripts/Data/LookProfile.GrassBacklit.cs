using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Grass: sun through the blades")]
        [Tooltip("When the camera looks toward the sun, thin blade tips glow as light passes through them.")]
        public bool GrassBacklitEnabled = true;
        [Tooltip("How bright the glow gets at the tip when looking straight into the sun (share of the blade colour).")]
        [Range(0f, 2f)] public float GrassBacklitStrength = 0.45f;
        [Tooltip("How tightly the glow gathers around the sun direction: higher = only when looking almost into the sun.")]
        [Range(0.5f, 16f)] public float GrassBacklitPower = 3f;
        [Tooltip("Colour of the light coming through the blades (multiplied with the blade colour and the sun).")]
        public Color GrassBacklitTint = new Color(1f, 0.95f, 0.6f, 1f);
        [Tooltip("1 = judge it across the ground (blades stand upright, so the glow shows from the high quarter view " +
                 "whenever the sun is on the far side); 0 = only when the camera looks straight into the sun.")]
        [Range(0f, 1f)] public float GrassBacklitFlat = 1f;
        [Tooltip("How much a high sun dims the across-the-ground glow (0 = not at all, 1 = gone at noon overhead).")]
        [Range(0f, 1f)] public float GrassBacklitHighSunFade = 0.6f;
    }
}
