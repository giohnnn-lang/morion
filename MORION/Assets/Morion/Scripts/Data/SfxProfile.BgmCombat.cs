using UnityEngine;

namespace Morion.Data
{
    public partial class SfxProfile
    {
        [Header("Music: combat layer (BgmLayers)")]
        [Tooltip("Level of the calm music loop (Bgm), as it was before the combat layer.")]
        [Range(0f, 1f)] public float BgmCalmVolume = 0.32f;
        [Tooltip("A light drum and bass-pulse layer over the same chords fades in while creatures are aware of her or blows land. Off = calm loop only (old rule).")]
        public bool BgmCombatEnabled = true;
        [Range(0f, 1f)] public float BgmCombatVolume = 0.24f;
        [Tooltip("Seconds to fade the combat layer in, and out once things calm down.")]
        public float BgmCombatFadeIn = 0.8f;
        public float BgmCombatFadeOut = 2.5f;
        [Tooltip("The layer stays up this long (s) after the last aware creature or the last blow, so it doesn't flicker.")]
        public float BgmCombatHold = 3f;
        [Tooltip("The calm loop's level during combat, as a share of BgmCalmVolume (it steps back under the drums).")]
        [Range(0f, 1f)] public float BgmCalmInCombat = 0.7f;
        [Tooltip("When a fight in which she felled at least one creature winds down (the combat layer starts to fade), a soft two-chord 'all clear' plays.")]
        public bool BgmClearEnabled = true;
        [Tooltip("While the boss bar is up, a boss layer (low ostinato, string swell, timpani) joins over the same loop.")]
        public bool BgmBossEnabled = true;
        [Range(0f, 1f)] public float BgmBossVolume = 0.22f;
        public float BgmBossFadeIn = 1.2f;
        [Tooltip("The calm loop's level while the boss layer is up, as a share (on top of BgmCalmInCombat).")]
        [Range(0f, 1f)] public float BgmCalmInBoss = 0.6f;
        [Range(0f, 1f)] public float BgmClear = 0.3f;
    }
}
