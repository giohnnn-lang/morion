using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Temper arc (Combat/WeaponSlash.TemperArc): the heated iron blade's sweep turns ember orange")]
        public bool TemperArcEnabled = true;
        [Tooltip("At full heat the arc's colour moves this share of the way to TemperArcColor (scaled by heat 0..1).")]
        [Range(0f, 1f)] public float TemperArcTint = 0.65f;
        [Tooltip("At full heat the arc is this share brighter (scaled by heat).")]
        public float TemperArcBright = 0.3f;
        [Tooltip("At full heat the arc lingers this share longer, like a glowing streak (scaled by heat).")]
        public float TemperArcLife = 0.2f;
        public Color TemperArcColor = new Color(1f, 0.5f, 0.16f, 1f);
    }
}
