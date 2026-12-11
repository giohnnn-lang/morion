using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Combat
{
    public partial class MonsterBounce
    {
        // MMOTION_FOX: the fox asset turns details on; turning right at speed leans right (negative roll)
        // within the limit, standing still does not bank, and a hit pitches the body back in the scene.
        [AddonSelfTest]
        static IEnumerator FoxDetailsTest(List<string> results)
        {
            MonsterBounce f = null;
            foreach (var b in Object.FindObjectsByType<MonsterBounce>(FindObjectsSortMode.None))
                if (b.SpeciesId == "fox" && b.Profile != null && (b._body == null || !b._body.IsDead)) { f = b; break; }
            if (f == null) { results.Add("MMOTION_FOX no live fox FAIL"); yield break; }
            var P = f.Profile;
            if (!P.FoxDetails) { results.Add("MMOTION_FOX details off in profile FAIL"); yield break; }
            float bankRight = FoxBankFor(120f, 1f, P), bankStill = FoxBankFor(120f, 0f, P);
            float before = f._foxPitch.Value;
            f.OnHitFox(1f, false);
            float back = 0f, t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 0.25f) { yield return null; back = Mathf.Min(back, f._foxPitch.Value - before); }
            bool ok = bankRight < -2f && bankRight >= -P.FoxBankMax - 1e-3f && Mathf.Abs(bankStill) < 1e-3f && back < -2f;
            results.Add($"MMOTION_FOX bankRight={bankRight:F1}deg still={bankStill:F1} hitPitch={back:F1}deg {(ok ? "PASS" : "FAIL")}");
        }
    }
}
