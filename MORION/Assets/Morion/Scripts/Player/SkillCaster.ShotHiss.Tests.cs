using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Data;
using Morion.Systems;

namespace Morion
{
    public static class ShotHissTests
    {
        // FX_SHOTHISS: rules (no gap, so no hiss, when dry or below the minimum; twice the gap in the lightest rain
        // that counts and the gap itself in the heaviest; fire is the fireball or an arrow that caught fire). The step:
        // a fire shot in full rain leaves a puff every gap (half a second leaves about 0.5/gap), a shot that is not
        // fire or a dry one leaves none and resets its timer. Live: the steam puffs are really made when the spark
        // material is there.
        [AddonSelfTest]
        static IEnumerator ShotHissTest(List<string> results)
        {
            bool gap = SkillCaster.ShotHissGap(0.07f, 0.1f, 0.25f) == 0f && SkillCaster.ShotHissGap(0.07f, 0f, 0f) == 0f
                       && Mathf.Abs(SkillCaster.ShotHissGap(0.07f, 0.25f, 0.25f) - 0.14f) < 1e-4f
                       && Mathf.Abs(SkillCaster.ShotHissGap(0.07f, 1f, 0.25f) - 0.07f) < 1e-4f
                       && SkillCaster.ShotHissGap(0.07f, 0.6f, 0.25f) > 0.07f && SkillCaster.ShotHissGap(0.07f, 0.6f, 0.25f) < 0.14f;
            bool fire = SkillCaster.ShotHissFire(true, false) && SkillCaster.ShotHissFire(false, true) && !SkillCaster.ShotHissFire(false, false);

            var D = ScriptableObject.CreateInstance<HitFeelData>();
            D.ShotHissEvery = 0.1f; D.ShotHissMinWet = 0.25f; D.ShotHissPuffs = 2;
            Vector3 at = new Vector3(0f, -50f, 0f), vel = new Vector3(18f, 0f, 0f);
            int steam0 = Steam.PuffsMade, h0 = SkillCaster.ShotHisses;
            float timer = 0f; int made = 0;
            for (int i = 0; i < 10; i++) made += SkillCaster.ShotHissStep(ref timer, at, vel, true, 1f, 0.05f, D);
            bool wetFire = made >= 4 && made <= 6 && SkillCaster.ShotHisses == h0 + made;
            float t2 = 0.05f; int cold = SkillCaster.ShotHissStep(ref t2, at, vel, false, 1f, 0.5f, D);
            float t3 = 0.05f; int dry = SkillCaster.ShotHissStep(ref t3, at, vel, true, 0.1f, 0.5f, D);
            bool quiet = cold == 0 && t2 == 0f && dry == 0 && t3 == 0f;
            D.ShotHissEnabled = false;
            float t4 = 0f; bool off = SkillCaster.ShotHissStep(ref t4, at, vel, true, 1f, 0.5f, D) == 0;
            var hf = HitFeedback.Instance;
            bool canBuild = hf != null && hf.Data != null && hf.Data.SparkMaterial != null;
            bool built = !canBuild || Steam.PuffsMade >= steam0 + made * 2;
            Object.Destroy(D);
            yield return null;
            foreach (var s in Object.FindObjectsByType<Steam>(FindObjectsInactive.Exclude))
                if (s != null && s.transform.position.y < -40f) Object.Destroy(s.gameObject);
            bool ok = gap && fire && wetFire && quiet && off && built;
            results.Add($"FX_SHOTHISS gap={gap} fire={fire} wetFire={wetFire}({made}) quiet={quiet} off={off} built={built}{(canBuild ? "" : " (no spark material: not judged)")} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
