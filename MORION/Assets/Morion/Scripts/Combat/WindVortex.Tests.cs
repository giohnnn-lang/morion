using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public static class WindVortexTests
    {
        // COMBAT_WHIRLVORTEX: rules (it starts at its start share of the radius and sweeps out to the full radius;
        // it fades in fast, then out to nothing at its end). Live under the map: a vortex follows its owner, spins,
        // widens, and is gone after its time. On her: the whirlwind's impact makes one, the ice nova's does not.
        [AddonSelfTest]
        static IEnumerator WhirlVortexTest(List<string> results)
        {
            var D = ScriptableObject.CreateInstance<HitFeelData>();
            float L = D.WhirlSeconds;
            bool sweep = Mathf.Abs(WindVortex.RadiusAt(0f, 4f, D) - 4f * D.WhirlStartShare) < 1e-3f
                         && WindVortex.RadiusAt(L * 0.5f, 4f, D) > WindVortex.RadiusAt(L * 0.2f, 4f, D)
                         && Mathf.Abs(WindVortex.RadiusAt(L, 4f, D) - 4f) < 1e-3f;
            bool fade = WindVortex.FadeAt(0f, D) == 0f && WindVortex.FadeAt(L * 0.2f, D) > 0.8f
                        && WindVortex.FadeAt(L * 0.8f, D) < WindVortex.FadeAt(L * 0.3f, D) && WindVortex.FadeAt(L, D) < 1e-4f;
            Object.Destroy(D);
            bool rules = sweep && fade;
            string ruleText = $"sweep={sweep} fade={fade}";

            var hf = HitFeedback.Instance;
            if (hf == null || hf.Data == null || !hf.Data.WhirlEnabled)
            {
                results.Add($"COMBAT_WHIRLVORTEX {ruleText} (live skipped: off or no feel data) {(rules ? "PASS" : "FAIL")}");
                yield break;
            }
            var owner = new GameObject("VortexTestOwner").transform;
            owner.position = new Vector3(752f, -470f, 746f);
            WindVortex wv = null;
            bool made = false, follows = false, spins = false, widens = false, gone = false;
            try
            {
                int spawned = WindVortex.Spawned;
                wv = WindVortex.Spawn(owner, 3.5f, new Color(0.6f, 0.9f, 1f));
                made = wv != null && WindVortex.Spawned == spawned + 1;
                yield return null;
                float spin0 = wv != null ? wv.SpinShown : 0f, r0 = wv != null ? wv.RadiusShown : 0f;
                owner.position += new Vector3(1.5f, 0f, 0f);
                yield return null; yield return null;
                if (wv != null)
                {
                    var p = wv.transform.position;
                    follows = Mathf.Abs(p.x - owner.position.x) < 0.01f && Mathf.Abs(p.z - owner.position.z) < 0.01f;
                    spins = wv.SpinShown > spin0;
                    widens = wv.RadiusShown > r0;
                }
                float t0 = Time.time;
                while (wv != null && Time.time - t0 < 2f) yield return null;
                gone = wv == null;
            }
            finally
            {
                if (wv != null) Object.Destroy(wv.gameObject);
                if (owner != null) Object.Destroy(owner.gameObject);
            }
            bool live = made && follows && spins && widens && gone;

            string onHer = "skipped";
            bool herOk = true;
            var caster = Object.FindAnyObjectByType<SkillCaster>();
            var whirl = Resources.Load<SkillData>("MorionSkills/whirlwind");
            var nova = Resources.Load<SkillData>("MorionSkills/ice_nova");
            if (caster != null && whirl != null && nova != null)
            {
                int n0 = caster.Vortices;
                caster.ImpactForTest(nova);
                bool none = caster.Vortices == n0;
                caster.ImpactForTest(whirl);
                bool one = caster.Vortices == n0 + 1 && WindVortex.Last != null;
                herOk = none && one;
                onHer = $"novaNone={none} whirlOne={one}";
            }
            bool ok = rules && live && herOk;
            results.Add($"COMBAT_WHIRLVORTEX {ruleText} made={made} follows={follows} spins={spins} widens={widens} gone={gone} her[{onHer}] {(ok ? "PASS" : "FAIL")}");
        }
    }
}
