using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Watch a butterfly (MonsterAI.WatchFly): resting between wander walks, it turns to follow a butterfly fluttering close by")]
        public bool WatchFlyEnabled = true;
        [Tooltip("Butterflies within this many metres of its eyes are watched.")]
        public float WatchFlyRange = 4f;
        [Tooltip("It follows one for at most this long (s), then goes back to looking around for the cooldown (s).")]
        public float WatchFlyMaxSeconds = 3f;
        public float WatchFlyCooldown = 6f;
        [Tooltip("Height of its eyes above its root (m), for how far up it has to look.")]
        public float WatchFlyEyeHeight = 0.4f;
        [Tooltip("Share of the butterfly's height angle it tilts back to look up, and the most it tilts (deg).")]
        [Range(0f, 1f)] public float WatchFlyLookUpShare = 0.5f;
        public float WatchFlyLookUpMaxDeg = 12f;
        [Tooltip("Perks up: stretch (share of height) while watching.")]
        [Range(0f, 0.15f)] public float WatchFlyPerk = 0.05f;
        [Tooltip("Time (s) to ease into the watching pose.")]
        public float WatchFlyEaseSeconds = 0.25f;
    }
}
