using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Combat
{
    public static class MonsterProvokeTests
    {
        // MMOTION_PROVOKE: chase range is the sight range, stretched by ProvokeRangeMul only while provoked.
        // Live: a slime stood on open ground just past its sight from her and hit once is provoked and walks
        // toward her within about a second (before the change it would wander on). It is sent home after.
        [AddonSelfTest]
        static IEnumerator ProvokeTest(List<string> results)
        {
            var why = new List<string>();
            if (Mathf.Abs(MonsterAI.ChaseRange(10f, false, 2.5f) - 10f) > 1e-4f) why.Add("calm range");
            if (Mathf.Abs(MonsterAI.ChaseRange(10f, true, 2.5f) - 25f) > 1e-4f) why.Add("provoked range");
            if (Mathf.Abs(MonsterAI.ChaseRange(10f, true, 0.5f) - 10f) > 1e-4f) why.Add("mul below 1");

            string live = "no heroine/slime (skipped)";
            var ctl = Object.FindAnyObjectByType<Morion.Player.PlayerController>();
            MonsterAI slime = null;
            foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
                if (ai.Data != null && ai.Data.Id == "slime" && ai.HasTarget && !ai.Vanished && !ai.GetComponent<Combatant>().IsDead) { slime = ai; break; }
            if (ctl != null && slime != null && slime.Motion.ProvokeSeconds > 0f && !Morion.MenuState.AnyOpen)
            {
                float sight = slime.Data.SightRange;
                float want = sight + 1.5f;
                Vector3 me = ctl.transform.position;
                // the most open of 8 directions from her, so the walk back to her is a straight, clear line
                Vector3 dir = Vector3.forward; float free = -1f;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 d = Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward;
                    float f = want;
                    foreach (var h in Physics.SphereCastAll(me + Vector3.up * 0.6f, 0.45f, d, want, ~0, QueryTriggerInteraction.Ignore))
                    {
                        if (h.collider == null || h.distance <= 0f || h.normal.y > 0.7f) continue;
                        if (h.collider.transform.IsChildOf(ctl.transform) || h.collider.transform.IsChildOf(slime.transform)) continue;
                        f = Mathf.Min(f, h.distance);
                    }
                    if (f > free) { free = f; dir = d; }
                    if (free >= want) break;
                }
                if (free < want) live = $"no open line of {want:0}m around her (best {free:0.0}m, not judged)";
                else
                {
                    Vector3 spot = me + dir * want;
                    float groundY = spot.y; bool found = false;
                    foreach (var h in Physics.RaycastAll(spot + Vector3.up * 6f, Vector3.down, 12f, ~0, QueryTriggerInteraction.Ignore))
                        if (h.normal.y > 0.7f && !h.collider.transform.IsChildOf(slime.transform) && (!found || h.point.y > groundY)) { groundY = h.point.y; found = true; }
                    var cc = slime.GetComponent<CharacterController>();
                    if (cc != null) cc.enabled = false;
                    slime.transform.position = new Vector3(spot.x, groundY + 0.05f, spot.z);
                    if (cc != null) cc.enabled = true;
                    slime.EndProvokeForTest();
                    yield return null;
                    float Gap() { Vector3 g = ctl.transform.position - slime.transform.position; g.y = 0f; return g.magnitude; }
                    float g0 = Gap();
                    Vector3 from = slime.transform.position;
                    int p0 = slime.Provokes;
                    var body = slime.GetComponent<Combatant>();
                    body.TakeDamage(1f, -dir, 0f);
                    if (body.IsDead) live = "slime died from 1 damage (not judged)";
                    else
                    {
                        bool provoked = slime.Provoked && slime.Provokes == p0 + 1;
                        float t0 = Time.time, r0 = Time.realtimeSinceStartup;
                        while (Time.time - t0 < 1.2f && Time.realtimeSinceStartup - r0 < 4f) yield return null;
                        // she may walk on meanwhile: also count how far the slime itself came along the line to her
                        Vector3 moved = slime.transform.position - from; moved.y = 0f;
                        float walked = Vector3.Dot(moved, -dir);
                        float closed = Mathf.Max(g0 - Gap(), walked);
                        if (!provoked) why.Add("not provoked by the hit");
                        if (closed < 0.6f) why.Add($"closed only {closed:0.00}m");
                        live = $"start {g0:0.0}m (sight {sight:0.0}) closed {closed:0.00}m (walked {walked:0.00}m) in 1.2s provoked={provoked} givingUp={slime.GivingUp}";
                    }
                    slime.EndProvokeForTest();
                    slime.Respawn();
                }
            }
            bool ok = why.Count == 0;
            results.Add($"MMOTION_PROVOKE {live} {(ok ? "PASS" : string.Join(",", why) + " FAIL")}");
        }
    }
}
