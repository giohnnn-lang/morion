using UnityEngine;

namespace Morion.Data
{
    [System.Serializable]
    public struct PondFishLook { public Color Back, Belly; }

    public partial class LookProfile
    {
        [Header("Pond fish (PondFish): now and then a small fish leaps out of the pond near the heroine and drops back")]
        public bool PondFishEnabled = true;
        [Tooltip("Seconds between leaps, min and max (doubled at night).")]
        public Vector2 PondFishInterval = new Vector2(6f, 16f);
        [Tooltip("Leaps only at a pond whose shore is within this distance (m) of the heroine, never closer to her than PondFishKeepAway (m).")]
        public float PondFishRange = 16f;
        public float PondFishKeepAway = 1.2f;
        [Tooltip("Leaps start and end at least this far (m) inside the shore.")]
        public float PondFishInset = 0.45f;
        [Tooltip("Leap: height (m), distance (m) and time (s), each min and max.")]
        public Vector2 PondFishHeight = new Vector2(0.25f, 0.5f);
        public Vector2 PondFishDistance = new Vector2(0.45f, 0.9f);
        public Vector2 PondFishTime = new Vector2(0.45f, 0.65f);
        [Tooltip("Fish length (m), min and max, and how hard its tail flicks (degrees) and how often (flicks per leap).")]
        public Vector2 PondFishLength = new Vector2(0.18f, 0.28f);
        public float PondFishFlickDeg = 16f;
        public float PondFishFlicks = 3f;
        [Tooltip("Droplets thrown and ring size where it leaves and where it falls back in.")]
        public int PondFishDropletsOut = 5;
        public int PondFishDropletsIn = 9;
        public float PondFishRingOut = 0.35f;
        public float PondFishRingIn = 0.55f;
        [Tooltip("Back and belly colours (one look per leap, picked at random).")]
        public PondFishLook[] PondFishLooks =
        {
            new PondFishLook { Back = new Color(0.26f, 0.36f, 0.42f), Belly = new Color(0.86f, 0.9f, 0.88f) },
            new PondFishLook { Back = new Color(0.72f, 0.36f, 0.16f), Belly = new Color(0.98f, 0.86f, 0.62f) },
        };
    }
}
