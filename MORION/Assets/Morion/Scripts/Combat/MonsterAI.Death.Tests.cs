using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Combat
{
    public static class MonsterDeathTests
    {
        // LOOK_DEATH: a defeated monster is knocked away along the final blow (by DeathLaunch, or less if a wall
        // is close), ends where it landed, vanishes within a second or so, and leaves a dust ring and rising
        // motes. Brought back with Respawn() afterwards so later tests still have it.
        [AddonSelfTest]
        static IEnumerator DeathTest(List<string> results)
        {
            var L = Morion.UiSkin.Look;
            MonsterAI pick = null;
            foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsSortMode.None))
            {
                var c = ai.GetComponent<Combatant>();
                if (ai.isActiveAndEnabled && !ai.Vanished && c != null && !c.IsDead && ai.Data != null && ai.Data.XPReward < 100) { pick = ai; break; }
            }
            if (pick == null || HitFeedback.Instance == null) { results.Add("LOOK_DEATH no monster/feedback (skipped) PASS"); yield break; }
            var body = pick.GetComponent<Combatant>();
            Vector3 start = pick.transform.position;
            var hero = Object.FindAnyObjectByType<Morion.Player.PlayerController>();
            Vector3 dir = hero != null ? start - hero.transform.position : Vector3.forward;
            dir.y = 0f; if (dir.sqrMagnitude < 0.01f) dir = Vector3.forward;
            dir.Normalize();

            body.TakeDamage(99999f, dir, 0f);
            float t0 = Time.realtimeSinceStartup;
            while (!pick.Vanished && Time.realtimeSinceStartup - t0 < 3f) yield return null;
            float took = Time.realtimeSinceStartup - t0;
            bool vanished = pick.Vanished;
            Vector3 flat = pick.transform.position - start; flat.y = 0f;
            float travel = pick.LastDeathTravel;
            bool launched = travel > 0.05f || L.DeathLaunch <= 0f;
            bool along = flat.magnitude < 0.05f || Vector3.Dot(flat.normalized, dir) > 0.9f;
            bool landed = Mathf.Abs(flat.magnitude - travel) < 0.12f;
            bool quick = took < L.DeathPopSeconds + L.DeathSquashSeconds + 0.6f;
            bool fx = pick.LastDeathDust == (pick.LastDeathGround == "water" ? 0 : Mathf.Max(0, L.DeathDust)) && pick.LastDeathMotes == Mathf.Max(0, L.DeathMotes);

            pick.Respawn();
            yield return null;
            bool back = !body.IsDead && !pick.Vanished;

            bool ok = vanished && launched && along && landed && quick && fx && back;
            results.Add($"LOOK_DEATH {pick.name} vanished={vanished} in {took:0.00}s travel={travel:0.00} moved={flat.magnitude:0.00} along={along} dust={pick.LastDeathDust} motes={pick.LastDeathMotes} back={back} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
