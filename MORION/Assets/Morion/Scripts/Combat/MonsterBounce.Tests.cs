using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Combat
{
    public partial class MonsterBounce
    {
        // MMOTION_PROFILE: every procedural monster has a motion profile for its own species with a sane stride.
        [AddonSelfTest]
        static IEnumerator ProfileTest(List<string> results)
        {
            yield return null;
            int n = 0, bad = 0, fromAsset = 0;
            foreach (var b in Object.FindObjectsByType<MonsterBounce>(FindObjectsSortMode.None))
            {
                if (b.Profile == null) { bad++; continue; }
                n++;
                if (b.Profile.name.StartsWith("Creature_")) fromAsset++;
                if (b.Profile.CycleDist <= 0.05f || (b._id != "" && b.Profile.SpeciesId != b._id)) bad++;
            }
            bool ok = n > 0 && bad == 0;
            results.Add($"MMOTION_PROFILE monsters={n} fromAsset={fromAsset} bad={bad} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
