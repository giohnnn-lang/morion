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
    }
}
