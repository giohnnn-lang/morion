using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Skill book: a window listing the skills, what each does and whether it can be used now (UI/SkillBookUI)")]
        public bool SkillBookEnabled = true;
        [Tooltip("Key that opens and closes the skill book.")]
        public KeyCode SkillBookKey = KeyCode.P;
        [Tooltip("Window size (px), list row height (px) and list icon size (px); the detail icon on the right.")]
        public Vector2 SkillBookSize = new Vector2(760f, 500f);
        public float SkillBookRowHeight = 50f;
        public float SkillBookRowIcon = 40f;
        public float SkillBookDetailIcon = 96f;
        [Tooltip("Row colours: selected row, usable / locked / other-job tag text.")]
        public Color SkillBookSelected = new Color(1f, 0.86f, 0.55f, 0.28f);
        public Color SkillBookReady = new Color(0.55f, 0.92f, 0.55f);
        public Color SkillBookLocked = new Color(0.95f, 0.55f, 0.50f);
        public Color SkillBookOtherJob = new Color(0.80f, 0.74f, 0.66f);
    }
}
