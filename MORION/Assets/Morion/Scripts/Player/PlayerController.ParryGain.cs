using UnityEngine;
using Morion.Data;

namespace Morion.Player
{
    // COMBAT_PARRYGAIN: a parry deals no damage, so on its own it would never fill her ultimate (UltimateStrike),
    // and playing defensively would cost her the bloom. Each caught bite now feeds the gauge a little, a bit more
    // for each link of a parry chain (PlayerController.ParryChain), up to a cap per parry. Nothing while the
    // ultimate is already going. Numbers: HeroineMotionProfile.ParryGain*.
    public partial class PlayerController
    {
        public int ParryFeeds { get; private set; }
        public float LastParryFeed { get; private set; }

        // Rule: what one parry adds: the base, plus perLink for every link past the first, no more than max.
        public static float ParryGainAmount(float baseGain, int chain, float perLink, float max)
        {
            float add = Mathf.Max(0f, baseGain) + Mathf.Max(0f, perLink) * (Mathf.Max(1, chain) - 1);
            return Mathf.Min(add, Mathf.Max(0f, max));
        }

        void ParryGain(HeroineMotionProfile P, int chain)
        {
            LastParryFeed = 0f;
            if (!P.ParryGainEnabled) return;
            var ult = UltimateStrike.Instance;
            float add = ParryGainAmount(P.ParryGainBase, chain, P.ParryGainPerLink, P.ParryGainMax);
            if (ult != null && ult.Feed(add)) { ParryFeeds++; LastParryFeed = add; }
        }
    }
}
