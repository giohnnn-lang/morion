using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("New codex entry (UI CodexNew): the first kill of a kind slides a card in from the right")]
        public bool CodexNewEnabled = true;
        [Tooltip("How long one card stays in all (s), its fade/slide in (s), its fade/slide out (s) and how far it slides (px).")]
        public float CodexNewSeconds = 3.6f;
        public float CodexNewFadeIn = 0.3f;
        public float CodexNewSlideIn = 0.45f;
        public float CodexNewFadeOut = 0.5f;
        public float CodexNewSlidePx = 90f;
        [Tooltip("Card size (px), its gap from the right edge (px) and its height on screen (px from the middle, + up).")]
        public float CodexNewWidth = 360f;
        public float CodexNewHeight = 104f;
        public float CodexNewMargin = 28f;
        public float CodexNewY = 150f;
        [Tooltip("The words on the card: the heading over the name, and the hint under it.")]
        public string CodexNewLabel = "도감 등록!";
        public string CodexNewHint = "C 키로 도감 보기";
        public int CodexNewLabelSize = 17;
        public int CodexNewNameSize = 28;
        public int CodexNewHintSize = 15;
        [Tooltip("Colours: card, heading, name, hint, text shadow, the gold diamond.")]
        public Color CodexNewPanel = new Color(0.12f, 0.1f, 0.18f, 0.92f);
        public Color CodexNewLabelColor = new Color(1f, 0.85f, 0.4f, 1f);
        public Color CodexNewNameColor = new Color(1f, 0.97f, 0.9f, 1f);
        public Color CodexNewHintColor = new Color(0.78f, 0.76f, 0.88f, 1f);
        public Color CodexNewShadow = new Color(0f, 0f, 0f, 0.6f);
        public Color CodexNewDiamond = new Color(1f, 0.8f, 0.3f, 1f);
        [Tooltip("The gleam that sweeps across once: when it starts (s), how long it takes (s), its width (px) and colour (alpha = strength).")]
        public float CodexNewGleamAt = 0.35f;
        public float CodexNewGleamSeconds = 0.55f;
        public float CodexNewGleamWidth = 26f;
        public Color CodexNewGleamColor = new Color(1f, 0.96f, 0.8f, 0.35f);
    }
}
