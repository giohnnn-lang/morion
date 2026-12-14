using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Graze (MonsterBounce.Graze): left standing idle on the meadow, it lowers its face for a few nibbles of grass")]
        public bool GrazeEnabled = true;
        [Tooltip("Seconds of standing idle before the first nibble can come, and the usual gap between bouts after that (s; each gap varies 0.6-1.4x).")]
        public float GrazeAfter = 6f;
        public float GrazeEvery = 12f;
        [Tooltip("How long a bout lasts (s), how far the face dips (deg), how many bites, how quick each bite is (Hz) and how much further a bite dips (deg).")]
        public float GrazeSeconds = 2.2f;
        public float GrazeDipDeg = 18f;
        public int GrazeBites = 3;
        public float GrazeBiteHz = 3.5f;
        public float GrazeBiteDeg = 7f;
        [Tooltip("How much it squishes on each bite (share of its height).")]
        public float GrazeSquish = 0.05f;
        [Tooltip("Where it may graze: metres clear of the dirt path, and of a pond's shore.")]
        public float GrazePathMargin = 0.3f;
        public float GrazeWaterMargin = 0.5f;
        [Tooltip("Grass bits on each bite: how many (min, max), how high and how wide they fly (m/s), how long they last (s), their size (m) and colours (base to tip).")]
        public Vector2Int GrazeBitCount = new Vector2Int(1, 3);
        public float GrazeBitUp = 1.3f;
        public float GrazeBitSpread = 0.5f;
        public float GrazeBitLife = 0.55f;
        public float GrazeBitSize = 0.05f;
        public Color GrazeBitColor = new Color(0.36f, 0.62f, 0.22f, 1f);
        public Color GrazeBitTip = new Color(0.72f, 0.88f, 0.4f, 1f);
    }
}
