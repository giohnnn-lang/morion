using UnityEngine;
using Morion.Combat;
using Morion.Data;

namespace Morion.Player
{
    // ULT_AFTERGLOW (her swing): while the dawn light lingers on her blade (UltimateStrike.Afterglow), each swing bites
    // with a spray of golden sparks and, live, lands harder by UltAfterglowDamage x the share of the light left.
    public partial class PlayerController
    {
        internal static bool AfterglowLiveForTest;
        internal static bool AfterglowLive => MonsterAI.AutoRuns || AfterglowLiveForTest;
        public int AfterglowSwings { get; private set; }

        partial void AfterglowRaw(ref float raw)
        {
            var u = UltimateStrike.Instance;
            var D = UltimateStrike.Feel;
            if (u == null || D == null || !D.UltAfterglowEnabled) return;
            float share = u.AfterglowShare;
            if (share <= 0f) return;
            AfterglowSwings++;
            var hf = HitFeedback.Instance;
            if (hf != null && D.UltAfterglowSparks > 0) hf.Burst(transform.position + transform.forward * 1.2f + Vector3.up * 0.9f, D.UltAfterglowSparks, D.UltAfterglowColor);
            if (!AfterglowLive) return;
            raw *= UltimateStrike.AfterglowMul(share, D.UltAfterglowDamage);
        }

        internal float AfterglowRawForTest(float raw) { AfterglowRaw(ref raw); return raw; }
    }
}
