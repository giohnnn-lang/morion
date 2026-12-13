using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Overkill (MonsterAI.Overkill): a killing blow far bigger than what was left blasts the creature off")]
        [Tooltip("A final blow that deals more than what was left by at least OverkillShare of its full health starts to blast it further, higher and spinning harder, up to full strength at OverkillFull.")]
        public bool OverkillEnabled = true;
        [Range(0f, 3f)] public float OverkillShare = 0.6f;
        public float OverkillFull = 2f;
        [Tooltip("At full strength: how much further it flies, how much higher it hops, and extra spin (degrees).")]
        public float OverkillTravelMul = 2.2f;
        public float OverkillHopMul = 1.9f;
        public float OverkillSpin = 540f;
        [Tooltip("At the moment of the blow: sparks, a ring, a flash of light, and the word over it (from about half strength).")]
        public int OverkillSparks = 18;
        public float OverkillRing = 1.6f;
        public float OverkillLight = 3f;
        [ColorUsage(true, true)] public Color OverkillColor = new Color(1.6f, 1.25f, 0.7f, 1f);
        public string OverkillText = "박살!";
    }
}
