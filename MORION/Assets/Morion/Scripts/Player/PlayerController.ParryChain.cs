using UnityEngine;
using Morion.Data;

namespace Morion.Player
{
    // COMBAT_PARRYCHAIN: parries caught one after another (each within ParryChainGap of the last) build a chain.
    // From the second link on, the word counts it ("팅! x3"), and each link makes the sparks and the ground ring a
    // little bigger, up to a cap, so turning bite after bite feels like it is building to something. A pause longer
    // than the gap starts over. Numbers: HeroineMotionProfile.ParryChain*.
    public partial class PlayerController
    {
        float _parryLastAt = -99f;
        public int ParryChain { get; private set; }
        public int ParryChainBest { get; private set; }
        public string LastParryWord { get; private set; }

        // Rules: the next link (or a fresh start), how much bigger the look gets, and the word.
        public static int ParryChainNext(int prev, float sinceLast, float gap) => sinceLast <= Mathf.Max(0f, gap) ? Mathf.Max(0, prev) + 1 : 1;
        public static float ParryChainScale(int chain, float grow, float max) => Mathf.Clamp(1f + Mathf.Max(0f, grow) * (Mathf.Max(1, chain) - 1), 1f, Mathf.Max(1f, max));
        public static string ParryChainText(string word, int chain, int from, string format)
        {
            if (string.IsNullOrEmpty(word) || string.IsNullOrEmpty(format) || chain < Mathf.Max(2, from)) return word;
            try { return string.Format(format, word, chain); } catch (System.FormatException) { return word; }
        }

        int ParryChainStep(HeroineMotionProfile P)
        {
            int next = P.ParryChainEnabled ? ParryChainNext(ParryChain, Time.time - _parryLastAt, P.ParryChainGap) : 1;
            ParryChain = next;
            if (next > ParryChainBest) ParryChainBest = next;
            _parryLastAt = Time.time;
            return next;
        }

        internal void ParryChainAgeForTest(float seconds) => _parryLastAt = Time.time - seconds;
        internal void ParryChainResetForTest() { ParryChain = 0; _parryLastAt = -99f; }
    }
}
