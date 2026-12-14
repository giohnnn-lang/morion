using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Cold shiver (HeroineMotion.ColdShiver): standing about on a cold night, more so in the rain, she now and then shivers and shakes it off")]
        public bool ColdShiverEnabled = true;
        [Tooltip("How cold it must be (0..1, the night chill of the breath mist, raised by rain) and how long she must stand still (s) before she shivers.")]
        [Range(0f, 1f)] public float ColdShiverFrom = 0.35f;
        public float ColdShiverDelay = 4f;
        [Tooltip("How much rain adds to the cold (share of the chill added at full wetness).")]
        public float ColdShiverWetAdd = 0.6f;
        [Tooltip("Not while she is on guard above this share.")]
        [Range(0f, 1f)] public float ColdShiverMaxGuard = 0.3f;
        [Tooltip("Time between bouts (s): this long when just chilly, down to 60% of it at the coldest (with some spread).")]
        public float ColdShiverEvery = 10f;
        [Tooltip("How long one bout lasts (s); the last part of it is a quick 'brr' head shake.")]
        public float ColdShiverSeconds = 1.8f;
        [Range(0f, 0.8f)] public float ColdShiverShakeShare = 0.3f;
        [Tooltip("The shiver: quick chest tremble (deg) at this rate (per s), shoulders pulled up (deg) and head tucked (deg).")]
        public float ColdShiverTrembleDeg = 2.2f;
        public float ColdShiverHz = 13f;
        public float ColdShiverShoulderDeg = 9f;
        public float ColdShiverHeadDeg = 6f;
        [Tooltip("The 'brr' at the end: head shaken side to side (deg) at this rate (per s).")]
        public float ColdShiverShakeDeg = 9f;
        public float ColdShiverShakeHz = 6f;
    }
}
