using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Quest pointer: where to go next for the quest (UI/QuestPointer)")]
        [Tooltip("When the quest's goal (the villager to talk to / report to, or the nearest monster to hunt) is off-screen, a small arrow sits on the screen edge pointing at it with its name and distance. On screen but far, a small diamond floats over it instead.")]
        public bool QuestPointerEnabled = true;
        [Tooltip("Closer than this (m) and on screen, nothing is shown (the ! / ? badge or the monster itself is enough).")]
        public float QuestPointerNear = 10f;
        [Tooltip("Hunt targets further than this (m) are not pointed at (the field is wide; point at what is reasonably near).")]
        public float QuestPointerHuntRange = 80f;
        [Tooltip("Distance (px at 1080p) from the screen edge, arrow size, diamond size, label size and gap.")]
        public float QuestPointerMargin = 70f;
        public float QuestPointerArrowSize = 34f;
        public float QuestPointerDiamondSize = 18f;
        public int QuestPointerFontSize = 20;
        public float QuestPointerLabelGap = 30f;
        [Tooltip("Colours: talking / reporting to a villager, and hunting.")]
        public Color QuestPointerTalkColor = new Color(1f, 0.84f, 0.38f, 0.95f);
        public Color QuestPointerHuntColor = new Color(0.98f, 0.62f, 0.45f, 0.95f);
        [Tooltip("Fade time (s), how smoothly it follows (s), and the gentle bob of the arrow toward its target (px, per second).")]
        public float QuestPointerFade = 0.2f;
        public float QuestPointerFollow = 0.06f;
        public float QuestPointerBob = 6f;
        public float QuestPointerBobSpeed = 3.2f;
    }
}
