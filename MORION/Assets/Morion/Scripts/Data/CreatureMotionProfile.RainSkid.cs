using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Rain skid (MonsterBounce.RainSkid): on rain-soaked ground a creature that stops short from a run skids and wobbles")]
        public bool RainSkidEnabled = true;
        [Tooltip("Only when the rain has made things at least this wet (0..1).")]
        [Range(0f, 1f)] public float RainSkidWetFrom = 0.5f;
        [Tooltip("It skids when its pace (0..1) falls to StopEnergy while it was at RunEnergy or more a moment ago; that memory fades at PeakFall per second.")]
        public float RainSkidRunEnergy = 0.6f;
        public float RainSkidStopEnergy = 0.15f;
        public float RainSkidPeakFall = 1f;
        [Tooltip("How long the skid lasts (s), and the least time between two (s).")]
        public float RainSkidSeconds = 0.55f;
        public float RainSkidCooldown = 2.5f;
        [Tooltip("Leaning back as it digs in (deg), flattening low and wide (share), its sideways wobble (deg) and how many swings, and a twist (deg).")]
        public float RainSkidLeanDeg = 12f;
        public float RainSkidFlatten = 0.12f;
        public float RainSkidWobbleDeg = 10f;
        public float RainSkidWobbles = 2f;
        public float RainSkidTwistDeg = 8f;
        [Tooltip("Droplets thrown up at its feet as it skids, and their colour.")]
        public int RainSkidDrops = 8;
        public Color RainSkidDropColor = new Color(0.72f, 0.86f, 1f, 0.8f);
    }
}
