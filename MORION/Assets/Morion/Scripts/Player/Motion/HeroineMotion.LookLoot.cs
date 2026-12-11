using UnityEngine;
using Morion.Combat;

namespace Morion.Player
{
    // With no monster to watch, her head and eyes go to a drop lying on the ground near her (the nearest one in
    // front), before townsfolk. Numbers: HeroineMotionProfile.LookLoot.
    public partial class HeroineMotion
    {
        public static bool LootLookable(LootFx.Phase phase, float dist, float range)
            => phase == LootFx.Phase.Rest && dist <= range;

        void TryLoot(Vector3 eye, ref Transform best, ref Vector3 off, ref float bestScore)
        {
            var P = Profile;
            if (!P.LookLootEnabled) return;
            foreach (var fx in LootFx.Active)
            {
                if (fx == null || fx.Finished || fx.Icon == null) continue;
                Vector3 p = fx.Icon.position;
                float dist = Vector3.Distance(eye, p);
                if (!LootLookable(fx.State, dist, P.LookLootRange) || !Aim(eye, p, out float y, out _)) continue;
                float score = dist * (1f + Mathf.Abs(y) / 90f);
                if (score < bestScore) { bestScore = score; best = fx.Icon; off = Vector3.zero; }
            }
        }
    }
}
