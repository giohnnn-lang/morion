using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Data;
using Morion.Systems;

namespace Morion
{
    public static class WhirlTickTests
    {
        // SKILL_WHIRLTICKS: rules (as many spins as set, none when off or outside live play; each spin is its share of
        // the skill's damage; a creature farther than the near distance is tugged toward her, a close one is not).
        // Live, far above the map: one spin hurts a stand-in inside it by its share, tugs it toward the centre,
        // and leaves one outside it alone.
        [AddonSelfTest]
        static IEnumerator WhirlTickTest(List<string> results)
        {
            var L = UiSkin.Look;
            bool count = SkillCaster.WhirlTickCount(L, true) == Mathf.Clamp(L.WhirlTicks, 0, 8) && SkillCaster.WhirlTickCount(L, false) == 0;
            bool share = Mathf.Abs(SkillCaster.WhirlTickDamage(L, 50f) - 50f * Mathf.Clamp01(L.WhirlTickShare)) < 1e-4f;
            bool pull = SkillCaster.WhirlPullAt(L, L.WhirlPullNear + 1f) > 0f && SkillCaster.WhirlPullAt(L, L.WhirlPullNear * 0.5f) == 0f;
            bool wasOn = L.WhirlTicksEnabled;
            L.WhirlTicksEnabled = false;
            count &= SkillCaster.WhirlTickCount(L, true) == 0;
            L.WhirlTicksEnabled = wasOn;
            bool rules = count && share && pull;

            var sc = Object.FindAnyObjectByType<SkillCaster>();
            if (sc == null) { results.Add($"SKILL_WHIRLTICKS count={count} share={share} pull={pull} no caster (live not judged) {(rules ? "PASS" : "FAIL")}"); yield break; }

            var center = new Vector3(40f, 64f, -40f);
            GameObject inGo = null, outGo = null;
            bool hurt = false, tug = false, spared = false, caught = false;
            float got = 0f, want = 0f;
            try
            {
                inGo = StandIn("WhirlInside", center + Vector3.right * 2.5f);
                outGo = StandIn("WhirlOutside", center + Vector3.right * 9f);
                Physics.SyncTransforms();
                var a = inGo.GetComponent<Combatant>(); var b = outGo.GetComponent<Combatant>();
                float a0 = a.HP, b0 = b.HP;
                int hits = sc.WhirlTickForTest(center, 4f, 30f);
                got = a0 - a.HP;
                want = Mathf.Max(1f, 30f * Combatant.LastComboMul - a.DefenseStat);
                hurt = Mathf.Abs(got - want) < 1e-3f;
                tug = Vector3.Dot(a.LastHitDirection, (center - inGo.transform.position).normalized) > 0.9f;
                spared = Mathf.Abs(b.HP - b0) < 1e-4f;
                caught = hits == 1 && sc.LastWhirlTickHits == 1;
            }
            finally
            {
                if (inGo != null) Object.Destroy(inGo);
                if (outGo != null) Object.Destroy(outGo);
            }
            yield return null;
            bool ok = rules && hurt && tug && spared && caught;
            results.Add($"SKILL_WHIRLTICKS count={count} share={share} pull={pull} hurt={hurt}({got:0.0}/{want:0.0}) tug={tug} spared={spared} caught={caught} {(ok ? "PASS" : "FAIL")}");
        }

        static GameObject StandIn(string name, Vector3 at)
        {
            var go = new GameObject(name);
            go.transform.position = at;
            var cap = go.AddComponent<CapsuleCollider>(); cap.isTrigger = true; cap.radius = 0.4f; cap.height = 1.6f; cap.center = Vector3.up * 0.8f;
            var c = go.AddComponent<Combatant>();
            c.SetHealth(500f, 500f);
            return go;
        }
    }
}
