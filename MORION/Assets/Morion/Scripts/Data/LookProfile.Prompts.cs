using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Interact prompt: a little key chip ([E] 대화 / 상점 / 열기) over what the heroine can use right now")]
        public bool PromptEnabled = true;
        [Tooltip("Gap above the target's top (m), font size, and the start scale of its pop-in.")]
        public float PromptGap = 0.3f;
        public int PromptFontSize = 18;
        public float PromptPop = 0.7f;
        public float PromptFade = 12f;
        public Color PromptBack = new Color(0.27f, 0.17f, 0.11f, 0.88f);
        public Color PromptText = new Color(1f, 0.95f, 0.84f, 1f);
        public Color PromptKeyBack = new Color(1f, 0.93f, 0.74f, 1f);
        public Color PromptKeyText = new Color(0.36f, 0.2f, 0.1f, 1f);

        [Header("Quest markers over villagers: ! when they have a quest to give, ? when one is ready to turn in")]
        public bool QuestMarkerEnabled = true;
        [Tooltip("Badge size (px at 1080p, shrinks with distance down to MarkerMinScale), gap above the head (m), hide past this distance (m).")]
        public float MarkerSize = 46f;
        public float MarkerGap = 0.55f;
        public float MarkerMinScale = 0.6f;
        public float MarkerHideDistance = 30f;
        [Tooltip("Gentle bob (px) and its speed (Hz); a little squash-bounce every MarkerBounceEvery seconds.")]
        public float MarkerBob = 5f;
        public float MarkerBobHz = 0.9f;
        public float MarkerBounceEvery = 2.6f;
        public Color MarkerNew = new Color(1f, 0.78f, 0.25f, 1f);
        public Color MarkerReady = new Color(0.48f, 0.86f, 0.5f, 1f);
        public Color MarkerRim = new Color(0.42f, 0.24f, 0.1f, 1f);
        public Color MarkerGlyph = new Color(0.36f, 0.2f, 0.09f, 1f);
    }
}
