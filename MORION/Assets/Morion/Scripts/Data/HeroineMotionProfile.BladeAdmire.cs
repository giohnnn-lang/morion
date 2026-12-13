using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Blade admire (HeroineMotion.BladeAdmire): the moment her iron blade reaches full heat she glances down at it, pleased")]
        public bool BladeAdmireEnabled = true;
        [Tooltip("How long the glance lasts (s), how far her head turns toward her sword hand (deg) and how far it tips down (deg).")]
        public float BladeAdmireSeconds = 0.9f;
        public float BladeAdmireYawDeg = 22f;
        public float BladeAdmirePitchDeg = 14f;
        [Tooltip("Her chest turns this far with the glance (deg).")]
        public float BladeAdmireChestDeg = 5f;
        [Tooltip("Heat share (0..1) that counts as full; the glance comes once each time the blade climbs to it.")]
        [Range(0.5f, 1f)] public float BladeAdmireAt = 0.999f;
    }
}
