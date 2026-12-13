using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Riposte window (MonsterBars.Riposte)")]
        [Tooltip("While a parried creature is open to her counter (MonsterAI.Riposte), a thin gold strip under its HP bar runs down with the window, so she can see how long she has to strike back.")]
        public bool RiposteBarEnabled = true;
        [Tooltip("Bring its HP bar up when a parry leaves it open, even if it had not been hit yet.")]
        public bool RiposteBarShowsBar = true;
        [Tooltip("Height and gap under the HP bar, or under the elite break gauge when that shows (reference pixels).")]
        public float RiposteBarHeight = 3f;
        public float RiposteBarGap = 2f;
        public Color RiposteBarBack = new Color(0.08f, 0.06f, 0.04f, 0.7f);
        public Color RiposteBarFill = new Color(1f, 0.86f, 0.42f, 1f);
        [Tooltip("The fill brightens toward this and back at this rate (Hz), faster as the window runs out.")]
        public Color RiposteBarGlow = new Color(1f, 0.98f, 0.86f, 1f);
        public float RiposteBarPulseHz = 4f;
        public float RiposteBarPulseHzEnd = 10f;
        [Tooltip("How much the HP bar pops when the window opens (1 = none).")]
        public float RiposteBarPop = 1.2f;
    }
}
