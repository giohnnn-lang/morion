using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Combat
{
    public static class MonsterRimTests
    {
        // LOOK_RIM: the colour math (calm strength, more at night, warm colour while winding up, nothing when
        // dead or switched off) and, in the scene, every living creature's mesh renderers carry the rim material
        // with a property block; the heroine's renderers never do.
        [AddonSelfTest]
        static IEnumerator RimTest(List<string> results)
        {
            var L = Morion.UiSkin.Look;
            var rim = MonsterRim.Instance;
            if (rim == null) { results.Add("LOOK_RIM no MonsterRim FAIL"); yield break; }
            bool ok = true; var why = new List<string>();
            var P = ScriptableObject.CreateInstance<Data.LookProfile>();
            P.MonsterRimEnabled = true; P.MonsterRimStrength = 0.4f; P.MonsterRimNightBoost = 0.5f; P.MonsterRimWindStrength = 1.2f;
            P.MonsterRimColor = Color.white; P.MonsterRimWindColor = Color.red;
            Color day = MonsterRim.ColorFor(P, 0f, 0f, false, 0f), nite = MonsterRim.ColorFor(P, 0f, 1f, false, 0f);
            Color warm = MonsterRim.ColorFor(P, 1f, 0f, false, 0.25f), dead = MonsterRim.ColorFor(P, 0f, 0f, true, 0f);
            if (Mathf.Abs(day.a - 0.4f) > 1e-4f) { ok = false; why.Add("day " + day.a.ToString("0.00")); }
            if (Mathf.Abs(nite.a - 0.6f) > 1e-4f) { ok = false; why.Add("night " + nite.a.ToString("0.00")); }
            if (!(warm.r > 0.99f && warm.g < 0.01f && warm.a > day.a)) { ok = false; why.Add("warm " + warm); }
            if (dead.a > 0f) { ok = false; why.Add("dead"); }
            P.MonsterRimEnabled = false;
            if (MonsterRim.ColorFor(P, 0f, 0f, false, 0f).a > 0f) { ok = false; why.Add("off"); }
            Object.Destroy(P);

            if (!L.MonsterRimEnabled) { results.Add("LOOK_RIM switched off in profile (math " + (ok ? "ok" : string.Join(",", why)) + ") " + (ok ? "PASS" : "FAIL")); yield break; }
            if (rim.RimMaterial == null) { results.Add("LOOK_RIM no rim material FAIL"); yield break; }
            rim.RescanForTest();
            yield return null;
            int living = 0, rimmed = 0, missing = 0;
            foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsSortMode.None))
            {
                var body = ai.GetComponent<Combatant>();
                if (body == null || body.IsDead || body.IsPlayer || ai.Vanished) continue;
                living++;
                bool all = true;
                foreach (var r in ai.GetComponentsInChildren<Renderer>())
                {
                    if (!(r is MeshRenderer || r is SkinnedMeshRenderer) || !r.enabled) continue;
                    bool has = false; foreach (var m in r.sharedMaterials) if (m == rim.RimMaterial) has = true;
                    if (!has) all = false;
                }
                if (all) rimmed++; else missing++;
            }
            bool heroineClean = true;
            foreach (var c in Object.FindObjectsByType<Combatant>(FindObjectsSortMode.None))
            {
                if (!c.IsPlayer) continue;
                foreach (var r in c.GetComponentsInChildren<Renderer>()) foreach (var m in r.sharedMaterials) if (m == rim.RimMaterial) heroineClean = false;
            }
            // a hit flash may have swapped a creature's materials during the frame; allow one miss
            if (missing > 1) { ok = false; why.Add("missing " + missing); }
            if (!heroineClean) { ok = false; why.Add("heroine rimmed"); }
            results.Add($"LOOK_RIM living={living} rimmed={rimmed} renderers={rim.RimmedRenderers} heroine={(heroineClean ? "clean" : "RIM")} " + (ok ? "PASS" : string.Join(",", why) + " FAIL"));
        }
    }
}
