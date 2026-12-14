using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion
{
    public static class LootFeedTests
    {
        // UI_LOOTFEED: rules (a card fades in, holds and fades out, 0 outside its life; slides in from the right and
        // settles; slots stack downward; the same item and outcome joins the newest card only inside the window; each
        // outcome gets its own line, the sold line with its gold). Live: a handed-out item shows a card with its name
        // and line that comes up to full, the same item again shows ×2 on that card instead of a new one, going past
        // the most cards sends the oldest away early, and everything is gone after its life. A menu open: the
        // visibility part is reported, not judged.
        [AddonSelfTest]
        static IEnumerator LootFeedTest(List<string> results)
        {
            var L = UiSkin.Look;
            const float eps = 1e-3f;
            bool alpha = LootFeed.LootFeedAlpha(-0.1f, 4f, 0.25f, 0.5f) < eps
                && LootFeed.LootFeedAlpha(4.1f, 4f, 0.25f, 0.5f) < eps
                && Mathf.Abs(LootFeed.LootFeedAlpha(2f, 4f, 0.25f, 0.5f) - 1f) < eps
                && LootFeed.LootFeedAlpha(0.12f, 4f, 0.25f, 0.5f) > 0.05f && LootFeed.LootFeedAlpha(0.12f, 4f, 0.25f, 0.5f) < 0.95f;
            bool slide = LootFeed.LootFeedSlide(0f, 0.35f, 70f) > 69f && LootFeed.LootFeedSlide(1f, 0.35f, 70f) < eps
                && LootFeed.LootFeedSlide(0.1f, 0.35f, 70f) > LootFeed.LootFeedSlide(0.25f, 0.35f, 70f);
            bool slots = Mathf.Abs(LootFeed.LootFeedSlotY(0, 64f)) < eps && Mathf.Abs(LootFeed.LootFeedSlotY(2, 64f) + 128f) < eps;
            bool joins = LootFeed.LootFeedJoins("a", 1, 0.5f, "a", 1, 1.5f) && !LootFeed.LootFeedJoins("a", 1, 2f, "a", 1, 1.5f)
                && !LootFeed.LootFeedJoins("a", 1, 0.5f, "b", 1, 1.5f) && !LootFeed.LootFeedJoins("a", 1, 0.5f, "a", 2, 1.5f)
                && !LootFeed.LootFeedJoins("", 1, 0.5f, "", 1, 1.5f);
            bool tags = LootFeed.LootFeedTag(-1, 0, L) == L.LootFeedPotionTag
                && LootFeed.LootFeedTag((int)GameState.PickupResult.Equipped, 0, L) == L.LootFeedEquippedTag
                && LootFeed.LootFeedTag((int)GameState.PickupResult.Better, 0, L) == L.LootFeedBetterTag
                && LootFeed.LootFeedTag((int)GameState.PickupResult.Stored, 0, L) == L.LootFeedStoredTag
                && LootFeed.LootFeedTag((int)GameState.PickupResult.Sold, 37, L).Contains("37");
            bool rule = alpha && slide && slots && joins && tags;

            if (!L.LootFeedEnabled) { results.Add($"UI_LOOTFEED off in profile rule={rule} {(rule ? "PASS" : "FAIL")}"); yield break; }
            if (LootFeed.Instance == null) new GameObject("LootFeed").AddComponent<LootFeed>();
            yield return null;
            var f = LootFeed.Instance;
            if (f == null) { results.Add("UI_LOOTFEED no loot feed FAIL"); yield break; }

            var made = new List<ItemData>();
            ItemInstance Make(string id, string name)
            {
                var d = ScriptableObject.CreateInstance<ItemData>();
                d.Id = id; d.DisplayName = name; d.Rarity = Rarity.Rare; d.SellPrice = 20;
                made.Add(d);
                return new ItemInstance(d, 50);
            }
            bool card = true, merged = true, crowd = true, gone = true; float peak = 0f; string note = "";
            try
            {
                f.ResetForTest();
                int s0 = f.Shown, m0 = f.Merged;
                var a = Make("lootfeed_test_a", "시험 검");
                LootFeed.HookForTest(a, (int)GameState.PickupResult.Better);
                card = f.Shown == s0 + 1 && f.Live == 1 && f.TopName == "시험 검" && f.TopTag == L.LootFeedBetterTag;
                LootFeed.HookForTest(a, (int)GameState.PickupResult.Better);
                merged = f.Live == 1 && f.Merged == m0 + 1 && f.TopName.Contains("×2");
                float t0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t0 < 0.6f) { peak = Mathf.Max(peak, f.TopAlpha); yield return null; }
                bool menu = MenuState.AnyOpen;
                if (menu) note = " visible=(not judged: a menu is open)";
                else card &= peak > 0.8f;

                int max = Mathf.Max(1, L.LootFeedMax);
                for (int i = 0; i < max; i++) LootFeed.HookForTest(Make("lootfeed_test_" + i, "시험 물건 " + i), (int)GameState.PickupResult.Stored);
                crowd = f.Live == max + 1 && f.LeavingForTest(max) && !f.LeavingForTest(0) && f.TopTag == L.LootFeedStoredTag;
                t0 = Time.realtimeSinceStartup;
                float wait = L.LootFeedSeconds + 0.6f;
                while (Time.realtimeSinceStartup - t0 < wait + 2f && f.Live > 0 && (menu || Time.realtimeSinceStartup - t0 < wait)) yield return null;
                gone = menu || f.Live == 0;
            }
            finally
            {
                f.ResetForTest();
                foreach (var d in made) if (d != null) Object.Destroy(d);
            }
            bool ok = rule && card && merged && crowd && gone;
            results.Add($"UI_LOOTFEED rule={rule}(a{alpha} s{slide} y{slots} j{joins} t{tags}) card={card} peak={peak:0.00} merged={merged} crowd={crowd} gone={gone}{note} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
