using UnityEngine;

namespace Morion.Data
{
    public partial class HitFeelData
    {
        [Header("Finishing blow (Combatant.Execute, ExecuteFx): her combo finisher on a nearly beaten creature")]
        [Tooltip("Her third swing (the finisher) on a creature already at or below ExecuteHpShare of its health lands harder; a kill with it bursts gold.")]
        public bool ExecuteEnabled = true;
        [Tooltip("Health share (0..1) at or below which a creature can be finished off.")]
        [Range(0.05f, 0.5f)] public float ExecuteHpShare = 0.2f;
        [Tooltip("Extra damage of the finishing blow (0.5 = +50%).")]
        public float ExecuteBonus = 0.5f;
        [Tooltip("Whether a boss can be finished off this way (off: the boss fight keeps its own pacing).")]
        public bool ExecuteBossAllowed = false;
        [Tooltip("Word shown over a creature felled by the finishing blow.")]
        public string ExecuteText = "마무리!";
        [Tooltip("The kill: gold ring on the ground (radius m), a flash of light and sparks.")]
        [ColorUsage(true, true)] public Color ExecuteColor = new Color(2.4f, 1.7f, 0.6f, 1f);
        public float ExecuteRingRadius = 1.8f;
        public float ExecuteLight = 6f;
        public int ExecuteSparks = 18;
        [Tooltip("Sparks when the finishing blow lands but the creature still stands.")]
        public int ExecuteNoKillSparks = 6;
        [Header("Finishing blow cue")]
        [Tooltip("A creature that can be finished off shows a faint pulsing ring at its feet while she is near.")]
        public bool ExecuteCueEnabled = true;
        [Tooltip("Seconds between pulses, how near she must be (m), and the pulse ring's radius (m).")]
        public float ExecuteCuePeriod = 0.9f;
        public float ExecuteCueRange = 9f;
        public float ExecuteCueRadius = 0.9f;
        [ColorUsage(true, true)] public Color ExecuteCueColor = new Color(1.4f, 0.9f, 0.3f, 1f);
        [Tooltip("At most this many creatures pulse at once (the nearest first).")]
        public int ExecuteCueMax = 4;
    }
}
