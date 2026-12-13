using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Pinned pip (MonsterBars.Status): a fourth status mark while a creature is pinned by her arrows (MonsterAI.VolleyPin)")]
        public bool StatusPinEnabled = true;
        public Color StatusPinColor = new Color(0.7f, 0.95f, 1f, 1f);
    }
}
