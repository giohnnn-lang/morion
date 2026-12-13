using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Butterfly dart (Butterflies.Dart): a butterfly a creature springs at darts away, fast and up")]
        public bool ButterflyDartEnabled = true;
        [Tooltip("How long it keeps darting (s), how far ahead it aims (m) and how far up (m).")]
        public float ButterflyDartSeconds = 1.2f;
        public float ButterflyDartDistance = 3.5f;
        public float ButterflyDartLift = 1.4f;
    }
}
