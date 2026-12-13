using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Knock tumble (MonsterBounce.Tumble)")]
        [Tooltip("A creature knocked hard tumbles with the blow: past the full speed it rolls head over heels once (front, back or side, whichever is nearest the blow) and lands with a puff of dust; a weaker knock past the least speed only rocks it back along the slide. Never the boss, nor while it is knocked down or launched.")]
        public bool TumbleEnabled = true;
        [Tooltip("Knock speed (m/s) for a rocking lean, and for a full roll.")]
        public float TumbleMinSpeed = 4.5f;
        public float TumbleFullSpeed = 8.5f;
        [Tooltip("How long a full roll takes and how long a lean lasts (s); the lean's peak (degrees, at the full speed).")]
        public float TumbleRollSeconds = 0.42f;
        public float TumbleLeanSeconds = 0.32f;
        public float TumbleLeanDeg = 28f;
        [Tooltip("How high the body lifts mid-roll (m), so it turns about its middle instead of digging into the ground; the squash as it lands (share).")]
        public float TumbleLift = 0.32f;
        [Range(0f, 0.5f)] public float TumbleLandSquash = 0.18f;
    }
}
