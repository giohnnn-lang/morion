using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public static class ShroomSporeTests
    {
        // MMOTION_SPORES: only a mushroom (ShroomDetails) puffs spores, more on a crit and most on the kill; live: a
        // puff emits that many from above the creature's feet, and a second later drag has slowed them to a drift.
        [AddonSelfTest]
        static IEnumerator SporesTest(List<string> results)
        {
            var P = ScriptableObject.CreateInstance<CreatureMotionProfile>();
            P.ShroomDetails = false;
            bool rule = MonsterBounce.SporeCountFor(P, true, true) == 0;
            P.ShroomDetails = true;
            int plain = MonsterBounce.SporeCountFor(P, false, false), crit = MonsterBounce.SporeCountFor(P, true, false), kill = MonsterBounce.SporeCountFor(P, false, true);
            rule &= plain == P.SporeCount && crit == Mathf.RoundToInt(P.SporeCount * P.SporeCritMul)
                && kill == Mathf.RoundToInt(P.SporeCount * P.SporeKillMul) && kill > crit && crit > plain;
            P.SporesEnabled = false;
            rule &= MonsterBounce.SporeCountFor(P, false, false) == 0;
            Object.DestroyImmediate(P);

            MonsterBounce shroom = null;
            foreach (var b in Object.FindObjectsByType<MonsterBounce>(FindObjectsSortMode.None))
            {
                // a dead one sinks into the ground and one still spawning is tiny: neither puffs from its cap
                var body = b.GetComponent<Combatant>(); var ai = b.GetComponent<MonsterAI>();
                if (body != null && body.IsDead || ai != null && ai.Vanished) continue;
                if (b.isActiveAndEnabled && b.Profile != null && b.Profile.ShroomDetails && b.Profile.SporesEnabled && b.Visual != null) { shroom = b; break; }
            }
            if (shroom == null || Time.timeScale < 0.05f)
            {
                results.Add($"MMOTION_SPORES no mushroom or time paused (live skipped) rule={rule} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            var Q = shroom.Profile;
            if (MonsterBounce.SporeSystem != null) MonsterBounce.SporeSystem.Clear();
            int e0 = MonsterBounce.SporesEmitted;
            int n = shroom.SporePuff(false, false);
            var ps = MonsterBounce.SporeSystem;
            var buf = new ParticleSystem.Particle[256];
            int got = ps != null ? ps.GetParticles(buf) : 0;
            float feet = shroom.transform.position.y, lowest = float.MaxValue, speed0 = 0f;
            for (int i = 0; i < got; i++) { lowest = Mathf.Min(lowest, buf[i].position.y); speed0 += new Vector2(buf[i].totalVelocity.x, buf[i].totalVelocity.z).magnitude; }
            speed0 = got > 0 ? speed0 / got : 0f;
            bool emitted = n == Q.SporeCount && MonsterBounce.SporesEmitted == e0 + n && got == n;
            bool above = got > 0 && lowest > feet + 0.05f;
            string why = above ? "" : $" lowest={lowest - feet:0.00}m over its feet, scale={shroom.transform.lossyScale.y:0.00}";

            float t0 = Time.time, r0 = Time.realtimeSinceStartup;
            while (Time.time - t0 < 1f && Time.realtimeSinceStartup - r0 < 3f) yield return null;
            if (MonsterBounce.SporesEmitted != e0 + n || ps == null)
            {
                results.Add($"MMOTION_SPORES another hit puffed spores meanwhile (live not judged) rule={rule} emitted={emitted} {(rule && emitted ? "PASS" : "FAIL")}");
                yield break;
            }
            int left = ps.GetParticles(buf);
            float speed1 = 0f;
            for (int i = 0; i < left; i++) speed1 += new Vector2(buf[i].totalVelocity.x, buf[i].totalVelocity.z).magnitude;
            speed1 = left > 0 ? speed1 / left : 0f;
            bool drifting = left > 0 && speed1 < speed0 * 0.8f;

            bool all = rule && emitted && above && drifting;
            results.Add($"MMOTION_SPORES rule={rule} puff={n}/{Q.SporeCount} live={got} above={above}{why} speed {speed0:0.00}->{speed1:0.00} left={left} {(all ? "PASS" : "FAIL")}");
        }
    }
}
