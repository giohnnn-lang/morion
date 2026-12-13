using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Victory (HeroineMotion.Victory): when the boss falls she stands proud for a moment")]
        [Tooltip("A beat after the boss (or, smaller, an elite) falls near her, she puffs her chest out, lifts her chin and shoulders, gives two small satisfied nods, and settles. Golden motes rise around her for the boss.")]
        public bool VictoryEnabled = true;
        [Tooltip("Metres from her within which the fall counts, seconds before she reacts, and how long the whole moment lasts.")]
        public float VictoryRange = 30f;
        public float VictoryDelay = 0.6f;
        public float VictorySeconds = 2.4f;
        [Tooltip("Share of the pose for an elite (0 = elites get none).")]
        [Range(0f, 1f)] public float VictoryEliteShare = 0.5f;
        [Tooltip("Degrees at full: chest out, chin up, shoulders up, and each nod.")]
        public float VictoryChestDeg = 9f;
        public float VictoryChinDeg = 7f;
        public float VictoryShoulderDeg = 5f;
        public float VictoryNodDeg = 6f;
        [Tooltip("She breaks the pose when she runs faster than this (m/s), rolls, leaves the ground for longer than SighAirCut, or is hurt.")]
        public float VictoryMaxSpeed = 2.6f;
        [Tooltip("Golden motes that rise around her for the boss: bursts, sparks per burst, ring radius and colour.")]
        public int VictoryMoteBursts = 6;
        public int VictoryMoteSparks = 4;
        public float VictoryMoteRadius = 0.8f;
        [ColorUsage(true, true)] public Color VictoryMoteColor = new Color(1.7f, 1.4f, 0.7f, 1f);
    }
}
