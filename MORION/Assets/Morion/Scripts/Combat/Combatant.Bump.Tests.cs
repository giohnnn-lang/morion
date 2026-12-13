using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public static class KnockBumpTests
    {
        // KNOCK_BUMP: rules (only fast enough, only in live play, not when off; the bump's damage is its share of
        // the slider's last hit, at least 1; its knockback is its share of the slide speed). Live, far above the
        // map with two creature stand-ins in a line: the first, shoved hard toward the second, bumps it once (the
        // second is hurt and starts sliding the same way, the first slows down) and the second does not bump
        // straight back into the first.
        [AddonSelfTest]
        static IEnumerator KnockBumpTest(List<string> results)
        {
            var F = ScriptableObject.CreateInstance<HitFeelData>();
            bool rules = Combatant.BumpReady(F, F.BumpMinSpeed + 0.5f, true) && !Combatant.BumpReady(F, F.BumpMinSpeed * 0.5f, true)
                      && !Combatant.BumpReady(F, F.BumpMinSpeed + 0.5f, false)
                      && Mathf.Abs(Combatant.BumpDamage(F, 20f) - Mathf.Max(1f, 20f * F.BumpDamageShare)) < 1e-4f && Combatant.BumpDamage(F, 0.1f) == 1f
                      && Mathf.Abs(Combatant.BumpKnock(F, 10f) - 10f * F.BumpKnockShare) < 1e-4f;
            F.BumpEnabled = false;
            rules &= !Combatant.BumpReady(F, 50f, true);
            Object.Destroy(F);

            float w0 = Time.realtimeSinceStartup;
            while (Time.timeScale < 0.05f && Time.realtimeSinceStartup - w0 < 3f) yield return null;
            if (Time.timeScale < 0.05f) { results.Add($"KNOCK_BUMP rules={rules} paused (live not judged) {(rules ? "PASS" : "FAIL")}"); yield break; }

            var center = new Vector3(-60f, 70f, 60f);
            GameObject ga = null, gb = null;
            bool hit = false, pushed = false, slowed = false, once = false, noBack = false;
            float aHp1 = 0f, aHp2 = 0f, speedBefore = 0f, speedAfter = 0f;
            try
            {
                Combatant.BumpLiveForTest = true;
                ga = StandIn("BumpA", center);
                gb = StandIn("BumpB", center + Vector3.right * 1.6f);
                Physics.SyncTransforms();
                var a = ga.GetComponent<Combatant>(); var b = gb.GetComponent<Combatant>();
                float b0 = b.HP;
                int bumps0 = Combatant.Bumps;
                a.TakeDamage(20f, Vector3.right, 12f, false);
                aHp1 = a.HP;
                speedBefore = a.KnockVelocity.magnitude;
                float t0 = Time.realtimeSinceStartup;
                while (a.BumpsMade == 0 && Time.realtimeSinceStartup - t0 < 1.5f) { yield return null; Physics.SyncTransforms(); }
                speedAfter = a.KnockVelocity.magnitude;
                hit = a.BumpsMade == 1 && b.HP < b0;
                pushed = Vector3.Dot(b.KnockVelocity, Vector3.right) > 0.5f;
                slowed = speedAfter < speedBefore * 0.7f;
                t0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t0 < 0.4f) { yield return null; Physics.SyncTransforms(); }
                aHp2 = a.HP;
                once = a.BumpsMade == 1 && Combatant.Bumps - bumps0 >= 1;
                noBack = Mathf.Abs(aHp2 - aHp1) < 1e-4f;
            }
            finally
            {
                Combatant.BumpLiveForTest = false;
                if (ga != null) Object.Destroy(ga);
                if (gb != null) Object.Destroy(gb);
            }
            bool ok = rules && hit && pushed && slowed && once && noBack;
            results.Add($"KNOCK_BUMP rules={rules} hit={hit} pushed={pushed} slowed={slowed}({speedBefore:0.0}->{speedAfter:0.0}) once={once} noBack={noBack} {(ok ? "PASS" : "FAIL")}");
        }

        static GameObject StandIn(string name, Vector3 at)
        {
            var go = new GameObject(name);
            go.transform.position = at;
            var cc = go.AddComponent<CharacterController>(); cc.radius = 0.35f; cc.height = 1.2f; cc.center = Vector3.up * 0.6f;
            var c = go.AddComponent<Combatant>();
            c.SetHealth(500f, 500f);
            return go;
        }
    }
}
