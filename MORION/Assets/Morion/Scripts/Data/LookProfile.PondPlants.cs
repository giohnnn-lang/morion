using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Pond plants (PondPlants): lily pads (some flowering) on each pond and reed clumps along its shore; drawn, no objects")]
        public bool PondPlantsEnabled = true;
        [Tooltip("Lily pads per metre of pond radius, their radius (m, min..max) and where they float (share of the shore radius, inner..outer).")]
        public float LilyPadsPerRadius = 3f;
        public Vector2 LilyPadSize = new Vector2(0.2f, 0.34f);
        public Vector2 LilyPadBand = new Vector2(0.35f, 0.85f);
        [Tooltip("Share of pads that carry a flower, and the flower's size (m).")]
        [Range(0f, 1f)] public float LilyFlowerShare = 0.3f;
        public float LilyFlowerSize = 0.11f;
        public Color LilyPadColor = new Color(0.30f, 0.52f, 0.22f);
        public Color LilyFlowerColor = new Color(1.00f, 0.74f, 0.84f);
        [Tooltip("Pad bob on the water (m) and its rate (Hz); slow drifting turn (deg/s).")]
        public float LilyBob = 0.006f;
        public float LilyBobHz = 0.35f;
        public float LilyTurn = 2.5f;
        [Tooltip("Wading close, she nudges pads aside: reach beyond the pad (m), farthest push (m), how fast they move (1/s).")]
        public float LilyPushReach = 0.35f;
        public float LilyPushMax = 0.3f;
        public float LilyPushRate = 3f;

        [Tooltip("Reed clumps per metre of pond radius; blades per clump, height (m, min..max), clump spread (m).")]
        public float ReedClumpsPerRadius = 2.6f;
        public int ReedBlades = 7;
        public Vector2 ReedHeight = new Vector2(0.7f, 1.15f);
        public float ReedSpread = 0.22f;
        [Tooltip("Where clumps stand across the shoreline (m from it, - into the water, + onto land).")]
        public Vector2 ReedShoreBand = new Vector2(-0.22f, 0.12f);
        [Range(0f, 1f)] public float CattailShare = 0.5f;
        public Color ReedColor = new Color(0.36f, 0.52f, 0.22f);
        public Color CattailColor = new Color(0.42f, 0.27f, 0.15f);
        public bool ReedCastShadows = true;
        [Tooltip("Reed sway in the wind (deg), its rate (Hz) and the extra lean a gust adds (deg); scaled by the shared wind.")]
        public float ReedSwayDeg = 3.5f;
        public float ReedSwayHz = 0.55f;
        public float ReedGustDeg = 5f;
        [Tooltip("Walking through, she bends reeds away: reach (m), most bend (deg), how fast they bend and spring back (1/s).")]
        public float ReedPushReach = 0.7f;
        public float ReedPushDeg = 26f;
        public float ReedPushRate = 6f;
        public int PondPlantsSeed = 0;
    }
}
