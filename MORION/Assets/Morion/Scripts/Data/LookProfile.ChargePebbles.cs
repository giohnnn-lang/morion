using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Charge pebbles (Player ChargePebbles): stones around her feet lift with a charged slash's wind-up")]
        public bool ChargePebblesEnabled = true;
        [Tooltip("How many stones, the ring they come from (inner and outer distance, m), and their size (m).")]
        public int ChargePebbleCount = 9;
        public float ChargePebbleInner = 0.6f;
        public float ChargePebbleOuter = 1.4f;
        public Vector2 ChargePebbleSize = new Vector2(0.05f, 0.11f);
        [Tooltip("Charge level at which they start to stir (0..1), and the level by which they have fully come up out of the ground.")]
        [Range(0f, 1f)] public float ChargePebbleStart = 0.08f;
        [Range(0.01f, 1f)] public float ChargePebbleEmergeBy = 0.25f;
        [Tooltip("How high they float at a full charge (m), how much higher once it is ready (m), their bob (m) and its pace (Hz), how hard they tremble early on (m), and how fast they circle her once it is ready (deg/s).")]
        public float ChargePebbleLift = 0.45f;
        public float ChargePebbleReadyLift = 0.12f;
        public float ChargePebbleBob = 0.05f;
        public float ChargePebbleBobHz = 1.3f;
        public float ChargePebbleTremble = 0.025f;
        public float ChargePebbleOrbitDeg = 40f;
        [Tooltip("When the slash goes: how fast they fly out (min, max m/s) and up (min, max m/s). After that they fall, bounce, rest and sink like the ground debris (LookProfile.Debris*).")]
        public Vector2 ChargePebbleFlingOut = new Vector2(3f, 5.5f);
        public Vector2 ChargePebbleFlingUp = new Vector2(1.5f, 3f);
    }
}
