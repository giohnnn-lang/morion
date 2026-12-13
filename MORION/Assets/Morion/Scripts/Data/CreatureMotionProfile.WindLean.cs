using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Wind lean (MonsterBounce.WindLean): in strong gusts creatures lean with the wind, hunker down and flutter")]
        public bool WindLeanEnabled = true;
        [Tooltip("Gusts above this (WindDirector.Gust01, 0..1, 0.5 average) start to push; full push at 1.")]
        [Range(0f, 0.99f)] public float WindLeanFrom = 0.6f;
        [Tooltip("How far the top tips over with the wind at full push (deg), and how quickly the lean follows the gust (per s).")]
        public float WindLeanDeg = 7f;
        public float WindLeanFollow = 3f;
        [Tooltip("A small flutter on top of the lean at full push: its rate (Hz) and size (deg).")]
        public float WindLeanFlutterHz = 2.6f;
        public float WindLeanFlutterDeg = 1.6f;
        [Tooltip("It hunkers down against the wind: height lost at full push (share), width gained to match.")]
        public float WindLeanHunker = 0.05f;
    }
}
