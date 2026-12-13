using UnityEngine;

namespace Morion.Data
{
    public partial class HitFeelData
    {
        [Header("Rain and water on fire (Burning.Wet): rain cuts a burn short and makes it hiss; water puts it out")]
        public bool RainDouseEnabled = true;
        [Tooltip("Rain below this wetness (0..1) does nothing to a burn.")]
        [Range(0f, 1f)] public float RainDouseMinWet = 0.25f;
        [Tooltip("In full rain a burn lasts this much shorter (0.5 = half as long); lighter rain cuts less.")]
        [Range(0f, 0.95f)] public float RainBurnCut = 0.5f;
        [Tooltip("While it burns in the rain, a small puff of steam hisses off every this many seconds, this many puffs.")]
        public float RainHissEvery = 0.45f;
        public int RainHissPuffs = 4;
        [Tooltip("A burning creature that steps into water is put out at once, with this many steam puffs.")]
        public bool WaterDouseEnabled = true;
        public int WaterDousePuffs = 14;
    }
}
