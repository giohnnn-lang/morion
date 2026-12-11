using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Combat
{
    public partial class MonsterBounce
    {
        // MMOTION_HURTGAIT: the hurt curve (0 above the line, 1 at no HP); the limp lowers every other hop only;
        // a live creature held at 5% HP settles into the hurt look (list to one side of HurtListDeg x weight) and
        // eases out of it back at full HP.
        [AddonSelfTest]
        static IEnumerator HurtGaitTest(List<string> results)
        {
            bool curve = HurtWeightFor(0.5f, 0.35f) == 0f && HurtWeightFor(0f, 0.35f) == 1f && HurtWeightFor(0.1f, 0f) == 0f;
            bool limp = LimpScale(0.5f, 0.4f, 1f) == 1f && Mathf.Abs(LimpScale(Mathf.PI + 0.5f, 0.4f, 1f) - 0.6f) < 1e-4f
                && LimpScale(2f * Mathf.PI + 0.5f, 0.4f, 1f) == 1f && Mathf.Abs(LimpScale(Mathf.PI + 0.5f, 0.4f, 0.5f) - 0.8f) < 1e-4f;
            bool math = curve && limp;

            MonsterBounce mb = null;
            foreach (var b in Object.FindObjectsByType<MonsterBounce>(FindObjectsSortMode.None))
            {
                var c = b.GetComponent<Combatant>();
                if (b.isActiveAndEnabled && b.Visual != null && b.Profile != null && c != null && !c.IsDead) { mb = b; break; }
            }
            if (mb == null || !mb.Profile.HurtGaitEnabled)
            {
                results.Add($"MMOTION_HURTGAIT no live creature to drive (skipped) math={math} {(math ? "PASS" : "FAIL")}");
                yield break;
            }
            if (Time.timeScale < 0.05f) { results.Add($"MMOTION_HURTGAIT time paused, not judged math={math} {(math ? "PASS" : "FAIL")}"); yield break; }

            var P = mb.Profile;
            float want = HurtWeightFor(0.05f, P.HurtGaitHpFraction);
            mb.HurtHpOverride = 0.05f;
            float t0 = Time.realtimeSinceStartup;
            while (mb != null && mb.HurtWeight < want - 0.02f && Time.realtimeSinceStartup - t0 < 4f) yield return null;
            yield return null;
            if (mb == null) { results.Add($"MMOTION_HURTGAIT creature went away (not judged) math={math} {(math ? "PASS" : "FAIL")}"); yield break; }
            var body = mb.GetComponent<Combatant>();
            if (body == null || body.IsDead || !mb.isActiveAndEnabled)
            {
                mb.HurtHpOverride = null;
                results.Add($"MMOTION_HURTGAIT creature died during the test (not judged) math={math} {(math ? "PASS" : "FAIL")}");
                yield break;
            }
            float hurt = mb.HurtWeight, list = mb.HurtListNow;

            mb.HurtHpOverride = 1f;
            t0 = Time.realtimeSinceStartup;
            while (mb != null && mb.HurtWeight > 0f && Time.realtimeSinceStartup - t0 < 4f) yield return null;
            yield return null;
            float after = mb != null ? mb.HurtWeight : -1f, listAfter = mb != null ? mb.HurtListNow : -1f;
            if (mb != null) mb.HurtHpOverride = null;

            bool settled = hurt >= want - 0.03f;
            bool lists = P.HurtListDeg <= 0f || Mathf.Abs(Mathf.Abs(list) - P.HurtListDeg * hurt) < 0.05f;
            bool eased = after <= 1e-3f && after >= 0f && listAfter == 0f;
            bool ok = math && settled && lists && eased;
            results.Add($"MMOTION_HURTGAIT math={math} species={mb?.SpeciesId} hurt={hurt:F2}/{want:F2} list={list:F1}deg -> {after:F2}/{listAfter:F1} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
