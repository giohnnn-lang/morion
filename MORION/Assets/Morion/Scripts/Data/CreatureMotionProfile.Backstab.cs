using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Backstab (Combatant.Backstab): her blow from behind a creature lands harder, more so if it never saw her")]
        public bool BackstabEnabled = true;
        [Tooltip("Within this many degrees of straight behind it (her blow travelling the way it faces) counts as behind.")]
        [Range(0f, 90f)] public float BackstabDeg = 55f;
        [Tooltip("Damage from behind (x), and from behind before it has noticed anyone (x, instead).")]
        public float BackstabMul = 1.3f;
        public float BackstabUnawareMul = 1.6f;
        [Tooltip("The words that pop over it (empty = none), how long (s) before one creature shows them again, sparks and their colour.")]
        public string BackstabText = "뒤치기!";
        public string BackstabUnawareText = "기습!";
        public float BackstabTextGap = 0.8f;
        public int BackstabSparks = 8;
        public Color BackstabColor = new Color(1f, 0.78f, 0.35f, 1f);
    }
}
