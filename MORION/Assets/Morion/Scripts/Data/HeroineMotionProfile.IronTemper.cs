using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Iron temper (PlayerController.IronTemper): blow after blow heats an iron blade, and a hot blade bites harder")]
        public bool IronTemperEnabled = true;
        [Tooltip("ItemData.Id of the twice-tempered iron blades.")]
        public string[] IronTemperItems = { "iron_longsword" };
        [Tooltip("Heat steps it can hold, extra damage per step (share), and how long (s) without a landed swing before it cools right down.")]
        public int IronTemperMax = 3;
        public float IronTemperPerStep = 0.06f;
        public float IronTemperHold = 2f;
        [Tooltip("Embers where a hot swing bites (per step), embers shed along the blade (every s at full heat, how many), the steam as it cools, and their colours.")]
        public int IronTemperSparks = 3;
        public float IronTemperMoteEvery = 0.18f;
        public int IronTemperMotes = 1;
        public int IronTemperSteam = 8;
        public Color IronTemperColor = new Color(1f, 0.46f, 0.18f, 1f);
        public Color IronTemperSteamColor = new Color(0.86f, 0.88f, 0.92f, 1f);
    }
}
