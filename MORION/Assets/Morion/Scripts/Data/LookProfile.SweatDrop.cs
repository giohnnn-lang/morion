using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Sweat drop (FX SweatDrop): an SD-style bead of sweat beside the head when things go a little wrong")]
        public bool SweatEnabled = true;
        [Tooltip("When it shows: the heroine is short of mana for a skill / reaches for a potion that is all gone / a creature breaks and runs.")]
        public bool SweatOnManaShort = true;
        public bool SweatOnPotionEmpty = true;
        public bool SweatOnFlee = true;
        [Tooltip("Round part's radius (m) on the heroine, and on a creature as a share of its height (clamped between the two sizes).")]
        public float SweatSize = 0.075f;
        [Range(0.02f, 0.2f)] public float SweatCreatureShare = 0.07f;
        public float SweatCreatureMax = 0.14f;
        [Tooltip("How tall the drop is: tip height over the round part's radius (more = longer point).")]
        [Range(1.3f, 3f)] public float SweatTip = 2.1f;
        [Tooltip("Where it sits: height on the head (share of the body's height) and how far out to the side (share of the body's half width, plus metres).")]
        [Range(0.4f, 1.1f)] public float SweatHeight = 0.86f;
        [Range(0f, 1.5f)] public float SweatSide = 0.8f;
        public float SweatSideAdd = 0.06f;
        [Tooltip("Timing (s): whole life, pop-in, how long it clings before it slides, and the fade at the end; slide distance (m) and how much it stretches while it slides.")]
        public float SweatSeconds = 1.15f;
        public float SweatPopIn = 0.16f;
        public float SweatHold = 0.3f;
        public float SweatFadeOut = 0.3f;
        public float SweatSlide = 0.14f;
        [Range(0f, 0.5f)] public float SweatStretch = 0.18f;
        [Tooltip("A creature that runs gets a second smaller drop this much later (s) and this much smaller (share); 0 = one drop.")]
        public float SweatSecondDelay = 0.14f;
        [Range(0f, 1f)] public float SweatSecondSize = 0.7f;
        [Tooltip("The same body shows no new drop sooner than this (s), and at most this many drops are out at once.")]
        public float SweatCooldown = 0.9f;
        public int SweatMax = 12;
        [Tooltip("Colours: the drop's body high up and low down, its outline, and the shine spot.")]
        public Color SweatTop = new Color(0.86f, 0.95f, 1f, 0.95f);
        public Color SweatBottom = new Color(0.55f, 0.8f, 1f, 0.95f);
        public Color SweatRimColor = new Color(0.25f, 0.45f, 0.72f, 0.95f);
        public Color SweatShine = new Color(1f, 1f, 1f, 0.95f);
    }
}
