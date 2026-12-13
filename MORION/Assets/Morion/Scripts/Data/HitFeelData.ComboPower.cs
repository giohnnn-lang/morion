using UnityEngine;

namespace Morion.Data
{
    public partial class HitFeelData
    {
        [Header("Combo power (Combatant.ComboPower): a long hit chain makes her hits land harder, shown under the counter")]
        public bool ComboPowerEnabled = true;
        [Tooltip("Every this many hits in the chain adds Step to her damage, up to Max (share).")]
        public int ComboPowerEvery = 5;
        public float ComboPowerStep = 0.03f;
        public float ComboPowerMax = 0.15f;
        [Tooltip("Line under the hit counter while the bonus is on; {0} is the bonus in percent.")]
        public string ComboPowerLabel = "피해 +{0}%";
    }
}
