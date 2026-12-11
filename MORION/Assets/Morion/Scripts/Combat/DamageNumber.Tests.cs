using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Combat
{
    public static class DamageNumberTests
    {
        // LOOK_DMGNUM: a crit drops the CRIT word, ends with the crit mark and pops bigger than a normal hit;
        // three hits on one spot stack upward instead of overlapping; the heroine's own hurt shows in the hurt
        // colour; every number is gone after its life and the objects are reused (no new ones on the next hit).
        [AddonSelfTest]
        static IEnumerator DamageNumberTest(List<string> results)
        {
            var L = Morion.UiSkin.Look;
            if (!L.DmgSkinEnabled) { results.Add("LOOK_DMGNUM skin off in profile PASS"); yield break; }
            var spot = new Vector3(0f, 40f, 0f);   // high above the map so nothing else is in the way

            var mine = new List<(DamageNumber n, Vector3 start)>();
            DamageNumber.Spawn(spot, "12");
            var normal = DamageNumber.Last;
            mine.Add((normal, normal.StartPosition));
            DamageNumber.Spawn(spot + Vector3.right * 6f, "CRIT 42");
            var crit = DamageNumber.Last;
            mine.Add((crit, crit.StartPosition));
            bool critText = crit != null && !crit.ShownText.Contains("CRIT") && crit.ShownText.StartsWith("42") && crit.ShownText.EndsWith(L.DmgCritSuffix);
            bool critBig = normal != null && crit != null && crit.Kind == DamageNumber.NumberKind.Crit && crit.PeakScale > normal.PeakScale * 1.2f;

            var stackAt = spot + Vector3.forward * 6f;
            var levels = new List<int>();
            for (int i = 0; i < 3; i++) { DamageNumber.Spawn(stackAt, "7"); levels.Add(DamageNumber.Last.StackLevel); mine.Add((DamageNumber.Last, DamageNumber.Last.StartPosition)); }
            bool stacked = levels[0] == 0 && levels[1] == 1 && levels[2] == 2;

            bool hurt = true;
            if (L.DmgShowHurt)
            {
                var go = new GameObject("DmgTestHeroine");
                go.SetActive(false);   // inactive: no Awake, and nothing searching for the heroine can find it
                go.transform.position = spot + Vector3.back * 6f;
                var c = go.AddComponent<Combatant>();
                c.IsPlayer = true;
                var before = DamageNumber.Last;
                DamageNumber.OnAnyDamaged(c, 9f, false, false);
                var h = DamageNumber.Last;
                hurt = h != before && h.Kind == DamageNumber.NumberKind.Hurt && h.ShownText == "-9";
                mine.Add((h, h.StartPosition));
                Object.Destroy(go);
            }

            float t0 = Time.realtimeSinceStartup;
            float wait = Mathf.Max(L.DmgLife, L.DmgCritLife) + 0.8f;
            // Only this test's numbers are judged: real fights in the background may spawn their own.
            bool Gone() { foreach (var m in mine) if (m.n != null && m.n.gameObject.activeSelf && m.n.StartPosition == m.start) return false; return true; }
            while (!Gone() && Time.realtimeSinceStartup - t0 < wait) yield return null;
            bool cleared = Gone();

            int created = DamageNumber.Created;
            DamageNumber.Spawn(spot, "3");
            bool reused = DamageNumber.Created == created;

            bool ok = critText && critBig && stacked && hurt && cleared && reused;
            results.Add($"LOOK_DMGNUM critText={critText} critBig={critBig} stacked={stacked} hurt={hurt} cleared={cleared} reused={reused} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
