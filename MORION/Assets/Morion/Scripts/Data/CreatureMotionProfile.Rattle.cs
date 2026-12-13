using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Rattle (MonsterAI.Rattle): parried twice in quick succession, it loses its nerve for a while")]
        public bool RattleEnabled = true;
        [Tooltip("Longest gap between two parries that rattles it (s), and how long it stays rattled (s).")]
        public float RattleWindow = 3f;
        public float RattleSeconds = 2.5f;
        [Tooltip("Extra wait before its next bite, on top of its usual attack cooldown (s).")]
        public float RattleExtraCooldown = 1.2f;
        [Tooltip("Nervous drops off its head: every (s), sparks each, colour, height (m), side to side (m).")]
        public float RattleDropEvery = 0.35f;
        public int RattleDropSparks = 2;
        public Color RattleDropColor = new Color(0.7f, 0.88f, 1f, 1f);
        public float RattleDropHeight = 1f;
        public float RattleDropSide = 0.25f;
    }
}
