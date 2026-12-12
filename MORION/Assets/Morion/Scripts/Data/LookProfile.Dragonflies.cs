using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Dragonflies over the ponds by day (Dragonflies)")]
        [Tooltip("A few dragonflies patrol the pond nearest the heroine: hover, dart, hover; now and then one dips to touch the water.")]
        public bool DragonfliesEnabled = true;
        [Tooltip("How many patrol the nearest pond at full day (none at night).")]
        [Range(0, 8)] public int DragonflyCount = 3;
        [Tooltip("They come out when the heroine is within this distance (m) of a pond's shore.")]
        public float DragonflyRange = 18f;
        [Tooltip("Height (m) above the water (or the bank, past the shore), min and max.")]
        public Vector2 DragonflyHeight = new Vector2(0.25f, 0.85f);
        [Tooltip("How far (m) past the shoreline they may go.")]
        public float DragonflyShoreReach = 0.8f;
        [Tooltip("Seconds they hover still between darts, min and max.")]
        public Vector2 DragonflyHover = new Vector2(0.6f, 2.4f);
        [Tooltip("Dart speed (m/s, average over the dash; it peaks at 1.5x), shortest dash time (s) and shortest dash (m).")]
        public float DragonflyDartSpeed = 4.5f;
        public float DragonflyDartMin = 0.15f;
        public float DragonflyDartMinDistance = 0.8f;
        [Tooltip("How fast (degrees/s) they swing round to face the next dash.")]
        public float DragonflyTurnDeg = 900f;
        [Tooltip("Body tip (degrees): nose down as it speeds off, nose up as it brakes.")]
        public float DragonflyPitchDeg = 14f;
        [Tooltip("Hover wobble (m): how far the body drifts about its spot while hovering.")]
        public float DragonflyJitter = 0.015f;
        [Tooltip("Chance (0..1) that a dash ending over the water turns into a dip that touches it, how long the dip takes (s) and its ring's size.")]
        [Range(0f, 1f)] public float DragonflyDipChance = 0.25f;
        public float DragonflyDipTime = 0.35f;
        public float DragonflyRingScale = 0.35f;
        [Tooltip("When the heroine comes this close (m) they dart off to the far side.")]
        public float DragonflyFleeRadius = 1.6f;
        [Tooltip("Body length and wing span (m).")]
        public float DragonflyLength = 0.16f;
        public float DragonflySpan = 0.2f;
        [Tooltip("Wing beats per second, beat angle (degrees) and wing opacity (a blur).")]
        public float DragonflyWingHz = 22f;
        public float DragonflyWingDeg = 22f;
        [Range(0f, 1f)] public float DragonflyWingAlpha = 0.35f;
        [Tooltip("Body colours (one per dragonfly, cycling) and the wing tint.")]
        public Color[] DragonflyColors =
        {
            new Color(0.15f, 0.58f, 0.62f), new Color(0.86f, 0.32f, 0.16f), new Color(0.22f, 0.38f, 0.84f),
        };
        public Color DragonflyWingColor = new Color(0.86f, 0.95f, 1f);
    }
}
