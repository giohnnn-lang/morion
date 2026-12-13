using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public static class MonsterSquishTests
    {
        // MMOTION_SQUISH: rules (slimes squish fully, others by a share, none when off; a neighbour presses harder the
        // closer it is and not at all past its reach; the squish flattens along the contact, bulges across it, rises a
        // little and leans away). Live on a creature: a poke from one side squishes it away from the poke, and once the
        // poke ends it springs back to shape. Interference from real neighbours is not judged.
        [AddonSelfTest]
        static IEnumerator MonsterSquishTest(List<string> results)
        {
            var P = ScriptableObject.CreateInstance<CreatureMotionProfile>();
            bool species = MonsterBounce.SquishFull(P, "slime") && !MonsterBounce.SquishFull(P, "fox") && !MonsterBounce.SquishFull(P, null);
            float full = MonsterBounce.SquishShare(P, true), part = MonsterBounce.SquishShare(P, false);
            P.SquishEnabled = false;
            bool off = MonsterBounce.SquishShare(P, true) == 0f;
            P.SquishEnabled = true;
            bool share = Mathf.Abs(full - P.SquishStrength) < 1e-5f && part > 0f && part < full && off;
            bool overlap = MonsterBounce.SquishOverlap(P.SquishReach, P.SquishReach) == 0f && MonsterBounce.SquishOverlap(P.SquishReach * 2f, P.SquishReach) == 0f
                           && Mathf.Abs(MonsterBounce.SquishOverlap(0f, P.SquishReach) - 1f) < 1e-5f
                           && Mathf.Abs(MonsterBounce.SquishOverlap(P.SquishReach * 0.5f, P.SquishReach) - 0.5f) < 1e-4f;
            MonsterBounce.SquishShape(P, new Vector2(0.2f, 0f), out var sx, out var px, out var rx);
            MonsterBounce.SquishShape(P, new Vector2(0f, 0.2f), out var sz, out var pz, out var rz);
            MonsterBounce.SquishShape(P, Vector2.zero, out var s0, out var p0, out var r0);
            bool shape = Mathf.Abs(sx.x - 0.8f) < 1e-4f && sx.z > 1f && sx.y > 1f && rx < 0f && Mathf.Abs(px) < 1e-4f
                         && Mathf.Abs(sz.z - 0.8f) < 1e-4f && sz.x > 1f && pz > 0f && Mathf.Abs(rz) < 1e-4f
                         && (s0 - Vector3.one).magnitude < 1e-5f && p0 == 0f && r0 == 0f;
            bool rules = species && share && overlap && shape;
            string ruleText = $"species={species} share={share} overlap={overlap} shape={shape}";

            string live = "no creature (not judged)"; bool liveOk = true;
            MonsterBounce pick = null;
            if (Time.timeScale >= 0.05f)
                foreach (var b in Object.FindObjectsByType<MonsterBounce>(FindObjectsInactive.Exclude))
                {
                    var ai = b.GetComponent<MonsterAI>();
                    var body = b.GetComponent<Combatant>();
                    if (b.Visual == null || b.Profile == null || ai == null || ai.Heavy || ai.Vanished || ai.FrozenNow || body == null || body.IsDead) continue;
                    if (pick == null || MonsterBounce.SquishFull(b.Profile, b.SpeciesId)) pick = b;
                    if (MonsterBounce.SquishFull(b.Profile, b.SpeciesId) && b.SquishContacts == 0) break;
                }
            if (pick != null)
            {
                var BP = pick.Profile;
                float want = MonsterBounce.SquishShare(BP, MonsterBounce.SquishFull(BP, pick.SpeciesId));
                try
                {
                    Vector3 from = pick.transform.position + pick.transform.right * (BP.SquishReach * 0.3f);
                    pick.SquishPokeForTest(from, 2f);
                    float peak = 0f; Vector2 atPeak = Vector2.zero;
                    float g0 = Time.time, r00 = Time.realtimeSinceStartup;
                    while (Time.time - g0 < 0.5f && Time.realtimeSinceStartup - r00 < 3f)
                    {
                        if (pick.SquishNow.magnitude > peak) { peak = pick.SquishNow.magnitude; atPeak = pick.SquishNow; }
                        yield return null;
                    }
                    pick.SquishClearForTest();
                    float g1 = Time.time, r1 = Time.realtimeSinceStartup;
                    while (Time.time - g1 < 1.5f && Time.realtimeSinceStartup - r1 < 4f) yield return null;
                    var ai = pick.GetComponent<MonsterAI>();
                    bool interrupted = want <= 0f || ai.Vanished || ai.FrozenNow || pick.GetComponent<Combatant>().IsDead;
                    bool squished = peak > want * 0.4f;
                    Vector3 l = pick.Visual.parent != null ? pick.Visual.parent.InverseTransformDirection(-pick.transform.right) : -pick.transform.right;
                    bool away = Vector2.Dot(atPeak, new Vector2(l.x, l.z)) > 0f;   // the poke stood on its right, so it is pushed toward its left
                    bool crowded = pick.SquishContacts > 0;
                    bool back = crowded || pick.SquishNow.magnitude < want * 0.15f;
                    liveOk = interrupted || (squished && (crowded || away) && back);
                    live = interrupted ? "interrupted (not judged)" : $"squished={squished} away={away} back={back}{(crowded ? " (crowded, direction not judged)" : "")}";
                }
                finally { pick.SquishClearForTest(); }
            }
            Object.Destroy(P);
            bool ok = rules && liveOk;
            results.Add($"MMOTION_SQUISH {ruleText} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
