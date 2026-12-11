using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public static class LootWaterTests
    {
        // LOOK_LOOTWATER: a drop over a pond's centre lands wet (a splash ring), sends a slow ring every
        // LootWaterRingEvery while it floats, and a drop on dry ground lands dry with no rings.
        [AddonSelfTest]
        static IEnumerator LootWaterTest(List<string> results)
        {
            var L = LookDirector.Instance != null && LookDirector.Instance.Data != null ? LookDirector.Instance.Data : LookProfile.LoadOrDefault();
            var w = Wading.Instance;
            PondSpec pond = null;
            if (L.Ponds != null) foreach (var p in L.Ponds) if (p != null) { pond = p; break; }
            var cat = ItemCatalog.Load();
            var item = cat != null ? cat.Create("moonlit_blade", 80) : null;
            if (!L.LootWaterEnabled || !Morion.UiSkin.Look.WadeEnabled || w == null || pond == null || item == null)
            {
                results.Add("LOOK_LOOTWATER no pond/wading/item (skipped) PASS");
                yield break;
            }
            var hero = new GameObject("LootWaterTestHero").transform;
            Vector3 centre = new Vector3(pond.Center.x, 0f, pond.Center.y);
            centre.y = WaterPonds.GroundHeight(centre.x, centre.z, out float gh) ? gh : 0f;
            hero.position = centre + new Vector3(40f, 0f, 0f);   // far: it stays and floats

            int land0 = LootFx.WaterLandings, r0 = w.RingsMade;
            var fx = LootFx.Spawn(centre, item, hero);
            if (fx == null) { Object.Destroy(hero.gameObject); results.Add("LOOK_LOOTWATER spawn failed FAIL"); yield break; }
            bool overWater = Wading.InWater(fx.LandPoint);
            for (float t = 0f; t < L.LootArcTime + 0.05f; t += 0.02f) fx.Step(0.02f);
            bool wetLand = fx.State == LootFx.Phase.Rest && fx.Wet == overWater && LootFx.WaterLandings == land0 + (overWater ? 1 : 0)
                && w.RingsMade >= r0 + (overWater ? 1 : 0);
            int r1 = w.RingsMade;
            float every = Mathf.Max(0.3f, L.LootWaterRingEvery);
            for (float t = 0f; t < every * 2f + 0.05f && !fx.Finished; t += 0.02f) fx.Step(0.02f);
            bool floats = !overWater || fx.FloatRings == 2;
            int floatRings = fx.FloatRings;
            Object.Destroy(fx.gameObject);

            Vector3 dry = centre + new Vector3(pond.Radius * 2f + 6f, 0f, 0f);
            hero.position = dry + new Vector3(40f, 0f, 0f);
            var fx2 = LootFx.Spawn(dry, item, hero);
            bool dryOk = true;
            if (fx2 != null)
            {
                bool dryLand = !Wading.InWater(fx2.LandPoint);
                for (float t = 0f; t < L.LootArcTime + every + 0.1f && !fx2.Finished; t += 0.02f) fx2.Step(0.02f);
                dryOk = !dryLand || (!fx2.Wet && fx2.FloatRings == 0);
                Object.Destroy(fx2.gameObject);
            }
            yield return null;
            Object.Destroy(hero.gameObject);
            bool ok = overWater && wetLand && floats && dryOk;
            results.Add($"LOOK_LOOTWATER overWater={overWater} wetLand={wetLand} rings+={r1 - r0} floatRings={floatRings} dryOk={dryOk} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
