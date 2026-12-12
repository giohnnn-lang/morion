using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Combat
{
    public static class HitChainTests
    {
        // HITFEEL_CHAIN: a hit inside the window carries the chain on, a late one starts over; the multiplier is 1 for
        // the first hit, grows per hit and stops at its cap; live: three hits in one frame make a chain of 3, her
        // being hit breaks it, and the next hit starts at 1.
        [AddonSelfTest]
        static IEnumerator HitChainTest(List<string> results)
        {
            bool rule = HitFeedback.ChainNext(3, 10f, 9f, 1.6f) == 4 && HitFeedback.ChainNext(3, 10f, 8f, 1.6f) == 1
                && HitFeedback.ChainNext(0, 10f, -99f, 1.6f) == 1
                && Mathf.Approximately(HitFeedback.ChainMul(1, 0.05f, 0.35f), 1f) && Mathf.Approximately(HitFeedback.ChainMul(3, 0.05f, 0.35f), 1.1f)
                && Mathf.Approximately(HitFeedback.ChainMul(50, 0.05f, 0.35f), 1.35f) && Mathf.Approximately(HitFeedback.ChainMul(0, 0.05f, 0.35f), 1f);

            var hf = HitFeedback.Instance;
            if (hf == null || hf.Data == null || !hf.Data.ChainEnabled)
            {
                results.Add($"HITFEEL_CHAIN no feedback/chain off (live skipped) rule={rule} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            hf.ChainBreak();
            int a = hf.ChainHit(), b = hf.ChainHit(), c = hf.ChainHit();
            hf.ChainBreak();
            int afterBreak = hf.Chain, d = hf.ChainHit();
            hf.ChainBreak();
            bool live = a == 1 && b == 2 && c == 3 && afterBreak == 0 && d == 1;
            bool ok = rule && live;
            results.Add($"HITFEEL_CHAIN hits={a},{b},{c} broken={afterBreak} restart={d} rule={rule} {(ok ? "PASS" : "FAIL")}");
            yield break;
        }
    }
}
