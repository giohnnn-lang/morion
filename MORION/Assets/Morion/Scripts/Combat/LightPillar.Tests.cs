using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public static class LightPillarTests
    {
        // COMBAT_HOLYLIGHT: rules (its foot races down from the sky and lands at her feet; narrow while dropping,
        // swells to full width once landed, thins while fading; bright until the fade, dark at the end). Live under
        // the map: a pillar follows its owner, lands, swells near full width, throws its motes and is gone after
        // its time. On her: the holy light skill makes one, the whirlwind does not.
        [AddonSelfTest]
        static IEnumerator LightPillarTest(List<string> results)
        {
            var D = ScriptableObject.CreateInstance<HitFeelData>();
            float dr = D.PillarDrop, h = D.PillarHold, f = D.PillarFade;
            bool drop = Mathf.Abs(LightPillar.FootAt(0f, D) - 1f) < 1e-4f && LightPillar.FootAt(dr * 0.5f, D) > 0f
                        && LightPillar.FootAt(dr * 0.5f, D) < 1f && LightPillar.FootAt(dr, D) < 1e-4f && LightPillar.FootAt(dr + h, D) < 1e-4f;
            bool width = LightPillar.WidthAt(dr * 0.5f, D) < 0.5f && LightPillar.WidthAt(dr + h, D) > 0.99f
                         && LightPillar.WidthAt(dr + h + f, D) < 0.5f;
            bool fade = LightPillar.FadeAt(dr + h * 0.5f, D) == 1f && LightPillar.FadeAt(dr + h + f * 0.5f, D) < 1f
                        && LightPillar.FadeAt(dr + h + f, D) < 1e-4f;
            Object.Destroy(D);
            bool rules = drop && width && fade;
            string ruleText = $"drop={drop} width={width} fade={fade}";

            var hf = HitFeedback.Instance;
            if (hf == null || hf.Data == null || !hf.Data.PillarEnabled)
            {
                results.Add($"COMBAT_HOLYLIGHT {ruleText} (live skipped: off or no feel data) {(rules ? "PASS" : "FAIL")}");
                yield break;
            }
            var F = hf.Data;
            var owner = new GameObject("HolyLightTestOwner");
            owner.transform.position = new Vector3(746f, -470f, 744f);
            LightPillar lp = null;
            bool made = false, landed = false, follows = false, gone = false, motes = false;
            float peak = 0f;
            try
            {
                int spawned = LightPillar.Spawned;
                lp = LightPillar.Spawn(owner.transform, new Color(1f, 0.9f, 0.55f));
                made = lp != null && LightPillar.Spawned == spawned + 1 && LightPillar.Last == lp;
                float t0 = Time.time;
                bool moved = false;
                while (lp != null && Time.time - t0 < 3f)
                {
                    peak = Mathf.Max(peak, lp.WidthShown);
                    if (lp.FootShown < 0.01f) landed = true;
                    if (lp.MotesThrown >= F.PillarMotes) motes = true;
                    if (!moved && landed)
                    {
                        owner.transform.position += new Vector3(2f, 0f, 0f);
                        moved = true;
                        yield return null;
                        if (lp != null) follows = (lp.transform.position - owner.transform.position).sqrMagnitude < 1e-4f;
                        continue;
                    }
                    yield return null;
                }
                gone = lp == null;
            }
            finally
            {
                if (lp != null) Object.Destroy(lp.gameObject);
                Object.Destroy(owner);
            }
            bool live = made && landed && follows && peak > 0.9f && motes && gone;

            string onHer = "skipped";
            bool herOk = true;
            var caster = Object.FindAnyObjectByType<SkillCaster>();
            var holy = Resources.Load<SkillData>("MorionSkills/holy_light");
            var whirl = Resources.Load<SkillData>("MorionSkills/whirlwind");
            if (caster != null && holy != null && whirl != null)
            {
                int n0 = caster.Pillars;
                caster.ImpactForTest(whirl);
                bool none = caster.Pillars == n0;
                caster.ImpactForTest(holy);
                bool one = caster.Pillars == n0 + 1 && LightPillar.Last != null;
                herOk = none && one;
                onHer = $"whirlNone={none} holyOne={one}";
                if (LightPillar.Last != null) Object.Destroy(LightPillar.Last.gameObject);
                if (WindVortex.Last != null) Object.Destroy(WindVortex.Last.gameObject);
            }
            bool ok = rules && live && herOk;
            results.Add($"COMBAT_HOLYLIGHT {ruleText} made={made} landed={landed} follows={follows} peak={peak:0.00} motes={motes} gone={gone} her[{onHer}] {(ok ? "PASS" : "FAIL")}");
        }
    }
}
