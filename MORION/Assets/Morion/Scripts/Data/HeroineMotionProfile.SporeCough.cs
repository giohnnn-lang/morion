using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Spore cough (HeroineMotion.SporeCough): caught in a mushroom's spore cloud (slowed), she turns her face aside and down, hunches her shoulders and gives a little cough now and then; it eases off once she is out")]
        public bool SporeCoughEnabled = true;
        [Tooltip("Face turned aside, head bowed and shoulders raised at full weight (deg); how fast the weight follows (per second).")]
        public float SporeTurnDeg = 18f;
        public float SporeHeadDownDeg = 8f;
        public float SporeShoulderDeg = 7f;
        public float SporeCoughRate = 4f;
        [Tooltip("Seconds between coughs, how long one lasts (s), how far the chest and head jerk forward on it (deg).")]
        public float SporeCoughEvery = 0.9f;
        public float SporeCoughSeconds = 0.3f;
        public float SporeCoughChestDeg = 7f;
        public float SporeCoughHeadDeg = 10f;
    }
}
