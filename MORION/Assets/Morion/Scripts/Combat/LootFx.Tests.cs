using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public static class LootFxTests
    {
        // LOOK_LOOT: a dropped blade pops out, lands and rests on the ground as the item itself (cut-out icon,
        // no card) a little above the ground, and waits while the heroine is far; when she comes close it flies
        // into her and is gone; a drop she never comes near still comes to her after LootMaxWait.
        [AddonSelfTest]
        static IEnumerator LootWorldTest(List<string> results)
        {
            var L = LookDirector.Instance != null && LookDirector.Instance.Data != null ? LookDirector.Instance.Data : LookProfile.LoadOrDefault();
            var cat = ItemCatalog.Load();
            var item = cat != null ? cat.Create("moonlit_blade", 80) : null;
            if (item == null) { results.Add("LOOK_LOOT no catalog item FAIL"); yield break; }
            var hero = new GameObject("LootTestHero").transform;
            Vector3 drop = new Vector3(0f, 200f, 0f); // high above the map, no ground: lands at the drop height
            hero.position = drop + new Vector3(12f, 0f, 0f);
            var fx = LootFx.Spawn(drop, item, hero);
            if (fx == null) { Object.Destroy(hero.gameObject); results.Add("LOOK_LOOT spawn failed FAIL"); yield break; }
            var tex = fx.Icon.GetComponent<MeshRenderer>().sharedMaterial.GetTexture("_BaseMap");
            bool itemArt = tex != null && (!L.CutoutItemIcons || tex == Resources.Load<Texture2D>("MorionIcons/ItemsCut/moonlit_blade"));

            for (float t = 0f; t < L.LootArcTime + 0.05f; t += 0.02f) fx.Step(0.02f);
            bool landed = fx.State == LootFx.Phase.Rest;
            for (float t = 0f; t < 1.5f; t += 0.02f) fx.Step(0.02f);
            float above = fx.Icon.position.y - fx.LandPoint.y;
            bool resting = fx.State == LootFx.Phase.Rest && above > 0.15f && above < L.LootRestHeight + L.LootBobHeight + 0.2f;
            bool waits = !fx.Finished;

            hero.position = fx.LandPoint + new Vector3(1f, 0f, 0f);
            for (int i = 0; i < 100 && !fx.Finished; i++) fx.Step(0.02f);
            bool collected = fx.Finished;

            hero.position = drop + new Vector3(30f, 0f, 0f);
            var fx2 = LootFx.Spawn(drop, item, hero);
            for (int i = 0; i < 1000 && fx2 != null && !fx2.Finished; i++) fx2.Step(0.02f);
            bool timeout = fx2 != null && fx2.Finished;
            yield return null;
            Object.Destroy(hero.gameObject);

            bool ok = itemArt && landed && resting && waits && collected && timeout;
            results.Add($"LOOK_LOOT itemArt={itemArt} landed={landed} restHeight={above:0.00}m waits={waits} collected={collected} timeout={timeout} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
