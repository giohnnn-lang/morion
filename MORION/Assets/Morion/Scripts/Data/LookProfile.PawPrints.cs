using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Paw prints (Systems/Footprints.Paws): creatures with paws leave a pair of small prints at each touchdown")]
        public bool PawPrintsEnabled = true;
        [Tooltip("Species ids that leave paw prints, comma separated (slimes and mushrooms have no paws).")]
        public string PawPrintSpecies = "fox";
        [Tooltip("One paw print: width and length (m), and the gap between the pair's centres, across (m).")]
        public Vector2 PawPrintSize = new Vector2(0.075f, 0.085f);
        public float PawPrintGap = 0.09f;
        [Tooltip("Strength next to her prints (a light creature presses in less), and the most paw prints at once.")]
        [Range(0f, 2f)] public float PawPrintStrength = 0.8f;
        public int PawPrintMax = 48;
        [Tooltip("Only on soft ground (soil and grass), not on stone or wood.")]
        public bool PawPrintsSoftOnly = true;
    }
}
