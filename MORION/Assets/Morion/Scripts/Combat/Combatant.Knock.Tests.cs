using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Combat
{
    public static class CombatantKnockTests
    {
        // COMBAT_KNOCK: the slide eases out the same at 30, 60 and 144 fps (frame-rate independent); live: a hard
        // hit on a slime slides it back along the hit, the slide stops, and on the ground it leaves skid dust.
        // The slime is put back and healed after.
        [AddonSelfTest]
        static IEnumerator KnockTest(List<string> results)
        {
            bool ok = true; var why = new List<string>();
            var F = ScriptableObject.CreateInstance<Data.HitFeelData>();
            float Run(float fps) { float v = 10f; int n = Mathf.RoundToInt(fps * 0.5f); for (int i = 0; i < n; i++) v = Combatant.KnockSpeedAfter(F, v, 1f / fps); return v; }
            float a = Run(30f), b = Run(60f), c = Run(144f);
            if (Mathf.Abs(a - b) > 0.02f || Mathf.Abs(b - c) > 0.02f) { ok = false; why.Add($"fps {a:0.00}/{b:0.00}/{c:0.00}"); }
            float dustMin = F.KnockDustMinSpeed;
            Object.Destroy(F);

            MonsterAI slime = null;
            foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
                if (ai.Data != null && ai.Data.Id == "slime" && !ai.GetComponent<Combatant>().IsDead) { slime = ai; break; }
            string live = "no live slime";
            if (slime != null)
            {
                var body = slime.GetComponent<Combatant>();
                var cc = slime.GetComponent<CharacterController>();
                Vector3 home = slime.transform.position;
                float hp = body.HP;
                int puffs0 = body.KnockDustPuffs;
                bool grounded = cc != null && body.OnGround();
                body.TakeDamage(1f, Vector3.right, 11f);
                if (body.IsDead) { live = "slime died from 1 damage (not judged)"; }
                else
                {
                    // the slide covers ~1.1 m in its first 0.2 s; the slime's own steps can't undo that in the same time
                    float t0 = Time.realtimeSinceStartup; bool stopped = false; Vector3 moved = Vector3.zero; bool sampled = false;
                    while (Time.realtimeSinceStartup - t0 < 1.5f)
                    {
                        if (!sampled && Time.realtimeSinceStartup - t0 >= 0.2f) { moved = slime.transform.position - home; moved.y = 0f; sampled = true; }
                        if (sampled && body.KnockVelocity.sqrMagnitude < 1e-6f) { stopped = true; break; }
                        yield return null;
                    }
                    bool slid = moved.x > 0.3f || cc == null;
                    bool dust = !grounded || 11f <= dustMin || body.KnockDustPuffs > puffs0;
                    if (!slid) { ok = false; why.Add($"slide {moved.x:0.00}m"); }
                    if (!stopped) { ok = false; why.Add("never stopped"); }
                    if (!dust) { ok = false; why.Add("no dust"); }
                    live = $"slid {moved.magnitude:0.00}m stopped={stopped} puffs={body.KnockDustPuffs - puffs0}{(grounded ? "" : " (not grounded: dust not judged)")}";
                    if (cc != null) cc.enabled = false;
                    slime.transform.position = home;
                    if (cc != null) cc.enabled = true;
                    body.SetHealth(hp, body.MaxHP);
                }
            }
            results.Add($"COMBAT_KNOCK speedAfter0.5s={b:0.00} {live} " + (ok ? "PASS" : string.Join(",", why) + " FAIL"));
        }
    }
}
