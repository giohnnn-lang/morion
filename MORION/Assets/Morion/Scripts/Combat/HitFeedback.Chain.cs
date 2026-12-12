using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // Hits she lands in quick succession build a chain, and each hit of the chain lands a touch harder than the last:
    // a slightly longer hit stop, a bigger shake and more sparks, capped so a long chain never drags. The chain breaks
    // when she pauses longer than ChainWindow or is hit herself. Numbers: HitFeelData.Chain.
    public partial class HitFeedback
    {
        float _chainLast = -99f;

        public int Chain { get; private set; }
        public float LastChainStopMul { get; private set; } = 1f;

        // The chain length after a hit at `now`, given the last hit at `last`.
        public static int ChainNext(int chain, float now, float last, float window)
            => now - last <= window ? chain + 1 : 1;

        // Multiplier for the nth hit of a chain: 1 for the first, then +per a hit up to 1 + max.
        public static float ChainMul(int chain, float per, float max)
            => 1f + Mathf.Clamp(Mathf.Max(0, chain - 1) * per, 0f, Mathf.Max(0f, max));

        // Counts a landed hit; returns the chain length.
        public int ChainHit()
        {
            if (Data == null || !Data.ChainEnabled) { Chain = 0; return 0; }
            float now = Time.time;
            Chain = ChainNext(Chain, now, _chainLast, Data.ChainWindow);
            _chainLast = now;
            return Chain;
        }

        public void ChainBreak() { Chain = 0; _chainLast = -99f; }

        void ApplyChain(ref float stop, ref float shake, ref int sparks)
        {
            int n = ChainHit();
            if (n <= 0) { LastChainStopMul = 1f; return; }
            LastChainStopMul = ChainMul(n, Data.ChainStopPerHit, Data.ChainStopMax);
            stop *= LastChainStopMul;
            shake *= ChainMul(n, Data.ChainShakePerHit, Data.ChainShakeMax);
            sparks = Mathf.RoundToInt(sparks * ChainMul(n, Data.ChainSparkPerHit, Data.ChainSparkMax));
        }
    }
}
