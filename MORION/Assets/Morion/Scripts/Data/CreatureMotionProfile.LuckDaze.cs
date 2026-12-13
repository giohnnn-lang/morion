using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Luck daze (MonsterBounce.LuckDaze): the wooden sword's lucky blow leaves it seeing stars, its head drawing dizzy circles")]
        public bool LuckDazeEnabled = true;
        [Tooltip("How long the daze lasts (s).")]
        public float LuckDazeDuration = 1.4f;
        [Tooltip("How far its head tips side to side at the start (deg); the forward-back tip is this times LuckDazePitchShare.")]
        public float LuckDazeDeg = 14f;
        [Range(0f, 1f)] public float LuckDazePitchShare = 0.6f;
        [Tooltip("Dizzy circles per second.")]
        public float LuckDazeTurns = 1.6f;
        [Tooltip("How much it sags (share of its height) at the start of the daze.")]
        public float LuckDazeSag = 0.05f;
    }
}
