using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Ground debris (Combat.GroundDebris): chips of earth and stone burst up where the ground splits")]
        public bool DebrisEnabled = true;
        [Tooltip("Chips per metre of the crack's reach, never fewer than Min nor more than Max per blow; the most alive at once.")]
        public float DebrisPerMeter = 3f;
        public int DebrisMin = 4;
        public int DebrisMax = 12;
        public int DebrisCap = 36;
        [Tooltip("Chip size range (m across).")]
        public Vector2 DebrisSize = new Vector2(0.07f, 0.17f);
        [Tooltip("Launch: speed out from the centre (m/s) and up (m/s), each picked in its range; tumble rate (deg/s).")]
        public Vector2 DebrisOutSpeed = new Vector2(1.6f, 3.6f);
        public Vector2 DebrisUpSpeed = new Vector2(3f, 5.5f);
        public float DebrisSpinDeg = 540f;
        [Tooltip("Fall (m/s²); share of speed kept up on a bounce and sideways on landing; below this upward speed (m/s) it stays down.")]
        public float DebrisGravity = 18f;
        [Range(0f, 1f)] public float DebrisBounce = 0.35f;
        [Range(0f, 1f)] public float DebrisFriction = 0.5f;
        public float DebrisRestSpeed = 0.7f;
        [Tooltip("How long a chip stays in all (s) and the last part of it spent sinking into the ground (s).")]
        public float DebrisLife = 2.4f;
        public float DebrisSink = 0.6f;
        [Tooltip("Earth colour, how much each chip's shade varies (share), and the share of chips that are grey stone instead.")]
        public Color DebrisColor = new Color(0.44f, 0.34f, 0.25f, 1f);
        [Range(0f, 0.5f)] public float DebrisColorJitter = 0.18f;
        public Color DebrisStoneColor = new Color(0.55f, 0.53f, 0.5f, 1f);
        [Range(0f, 1f)] public float DebrisStoneShare = 0.35f;
        [Tooltip("How many rock shapes are made, and how far each corner is pushed in or out (share of the size).")]
        public int DebrisShapes = 3;
        [Range(0f, 0.6f)] public float DebrisBump = 0.3f;
    }
}
