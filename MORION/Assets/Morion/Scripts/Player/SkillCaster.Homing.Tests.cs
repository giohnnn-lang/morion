using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Data;
using Morion.Systems;

namespace Morion
{
    public static class HomingTests
    {
        // SKILL_HOMING: rules (off when disabled or outside live play; a creature ahead and in range is in the cone,
        // one behind or too far is not; a turn never exceeds its limit and keeps the speed).
        // Live, far above the map: a shot flying past a stand-in a little to its side bends toward it, keeps its
        // speed and turns no more than one frame allows; a shot younger than the straight start does not bend;
        // a stand-in behind the shot is ignored; with homing off nothing bends.
        [AddonSelfTest]
        static IEnumerator HomingTest(List<string> results)
        {
            var L = UiSkin.Look;
            bool gate = SkillCaster.HomingOn(L, true) == (L.HomingEnabled && L.HomingTurnDeg > 0f) && !SkillCaster.HomingOn(L, false);
            float r = Mathf.Max(1f, L.HomingRange);
            bool cone = SkillCaster.InHomingCone(L, Vector3.forward, new Vector3(0.2f, 0f, 1f) * (r * 0.5f))
                     && !SkillCaster.InHomingCone(L, Vector3.forward, Vector3.back * (r * 0.5f))
                     && !SkillCaster.InHomingCone(L, Vector3.forward, Vector3.forward * (r + 2f));
            Vector3 v0 = Vector3.forward * 18f;
            Vector3 v1 = SkillCaster.SteerToward(v0, Vector3.right, 10f);
            bool steer = Mathf.Abs(v1.magnitude - 18f) < 1e-3f && Mathf.Abs(Vector3.Angle(v0, v1) - 10f) < 0.05f
                      && SkillCaster.SteerToward(v0, Vector3.right, 0f) == v0;
            bool rules = gate && cone && steer;

            var sc = Object.FindAnyObjectByType<SkillCaster>();
            if (sc == null || !SkillCaster.HomingOn(L, true)) { results.Add($"SKILL_HOMING gate={gate} cone={cone} steer={steer} (live not judged) {(rules ? "PASS" : "FAIL")}"); yield break; }

            var shot = new Vector3(-40f, 64f, 40f);
            GameObject side = null, back = null;
            bool bends = false, keeps = false, limited = false, waits = false, ignoresBack = false, offStill = false;
            float turned = 0f, maxTurn = 0f;
            bool was = SkillCaster.HomingLiveForTest;
            try
            {
                SkillCaster.HomingLiveForTest = true;
                float dt = 1f / 60f;
                maxTurn = L.HomingTurnDeg * dt;
                // a creature 5 m ahead, 1.5 m to the right (its body centre level with the shot)
                side = StandIn("HomingSide", shot + new Vector3(1.5f, -0.8f, 5f));
                Physics.SyncTransforms();
                float age = L.HomingDelay + 0.05f;
                Vector3 nv = sc.HomingStepForTest(shot, v0, age, dt);
                Vector3 toSide = side.transform.position + Vector3.up * 0.8f - shot;
                turned = Vector3.Angle(v0, nv);
                bends = Vector3.Angle(nv, toSide) < Vector3.Angle(v0, toSide) - 0.01f;
                keeps = Mathf.Abs(nv.magnitude - v0.magnitude) < 1e-3f;
                limited = turned <= maxTurn + 0.01f;
                waits = L.HomingDelay <= 0f || sc.HomingStepForTest(shot, v0, L.HomingDelay * 0.5f, dt) == v0;
                side.SetActive(false);   // hidden creatures are not looked for
                back = StandIn("HomingBack", shot + new Vector3(0.5f, -0.8f, -4f));
                Physics.SyncTransforms();
                ignoresBack = sc.HomingStepForTest(shot, v0, age, dt) == v0;
                back.SetActive(false);
                side.SetActive(true);
                SkillCaster.HomingLiveForTest = false;
                offStill = MonsterAI.AutoRuns || sc.HomingStepForTest(shot, v0, age, dt) == v0;
            }
            finally
            {
                SkillCaster.HomingLiveForTest = was;
                if (side != null) Object.Destroy(side);
                if (back != null) Object.Destroy(back);
            }
            yield return null;
            bool ok = rules && bends && keeps && limited && waits && ignoresBack && offStill;
            results.Add($"SKILL_HOMING gate={gate} cone={cone} steer={steer} bends={bends}({turned:0.00}/{maxTurn:0.00}deg) keeps={keeps} limited={limited} waits={waits} ignoresBack={ignoresBack} offStill={offStill} {(ok ? "PASS" : "FAIL")}");
        }

        static GameObject StandIn(string name, Vector3 at)
        {
            var go = new GameObject(name);
            go.transform.position = at;
            var c = go.AddComponent<Combatant>();
            c.SetHealth(500f, 500f);
            return go;
        }
    }
}
