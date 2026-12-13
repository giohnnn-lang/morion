using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public static class ShockwaveTests
    {
        // BOSS_SHOCKWAVE: rules (the ring grows at its speed from the slam edge; the band is as wide as set; rings
        // follow each other by the gap; only once enraged unless set otherwise). Live, far above the map with a
        // stand-in: a ring reaching it on the ground hurts it once; a ring passing while it is in the air is
        // jumped and does no harm; both rings finish and are gone.
        [AddonSelfTest]
        static IEnumerator ShockwaveTest(List<string> results)
        {
            var M = ScriptableObject.CreateInstance<CreatureMotionProfile>();
            bool grow = Mathf.Abs(Shockwave.RadiusAt(3f, 7f, 1f) - 10f) < 1e-4f && Shockwave.RadiusAt(3f, 7f, -1f) == 3f;
            bool band = Shockwave.InBand(5.3f, 5f, 0.9f) && !Shockwave.InBand(5.6f, 5f, 0.9f)
                     && Shockwave.Crossed(5f, 3f, 7f, 0.9f) && !Shockwave.Crossed(8f, 3f, 7f, 0.9f);
            bool gaps = Shockwave.WaveDelay(0, 0.5f) == 0f && Mathf.Abs(Shockwave.WaveDelay(2, 0.5f) - 1f) < 1e-4f;
            M.ShockOnlyEnraged = true;
            bool due = !MonsterAI.ShockDue(M, false) && MonsterAI.ShockDue(M, true);
            M.ShockOnlyEnraged = false;
            due = due && MonsterAI.ShockDue(M, false);
            bool rules = grow && band && gaps && due;

            float w0 = Time.realtimeSinceStartup;
            while (Time.timeScale < 0.05f && Time.realtimeSinceStartup - w0 < 3f) yield return null;
            if (Time.timeScale < 0.05f) { Object.Destroy(M); results.Add($"BOSS_SHOCKWAVE grow={grow} band={band} gaps={gaps} due={due} paused (live not judged) {(rules ? "PASS" : "FAIL")}"); yield break; }

            M.ShockSpeed = 12f; M.ShockMaxRadius = 5f; M.ShockBand = 1f;
            var center = new Vector3(0f, 52f, 0f);
            var go = new GameObject("ShockTestStandIn");
            go.SetActive(false);   // inactive: no Awake, and nothing searching for creatures finds it
            go.transform.position = center + Vector3.right * 3f;
            var c = go.AddComponent<Combatant>();
            c.SetHealth(100f, 100f);
            Shockwave g = null, a = null;
            bool hurt = false, once = false, jumped = false, safe = false, gone = false;
            float hp0 = c.HP, hp1 = 0f, hp2 = 0f;
            try
            {
                // A finished ring destroys itself, so by the time the wait ends `g` already reads as null:
                // judge by the ring's own counters, not by the destroyed object.
                int hits0 = Shockwave.Hits, jumps0 = Shockwave.Jumps;
                g = Shockwave.Spawn(center, M, 1f, 5f, c, 0f);
                g.GroundedForTest = () => true;
                float t0 = Time.realtimeSinceStartup;
                while (g != null && !g.Done && Time.realtimeSinceStartup - t0 < 2f) yield return null;
                hp1 = c.HP;
                int hitsG = Shockwave.Hits - hits0;
                hurt = (g != null ? g.Hit : hitsG >= 1) && hp1 < hp0;
                once = Mathf.Abs((hp0 - hp1) - c.LastDamage) < 1e-3f;

                a = Shockwave.Spawn(center, M, 1f, 5f, c, 0f);
                a.GroundedForTest = () => false;
                t0 = Time.realtimeSinceStartup;
                while (a != null && !a.Done && Time.realtimeSinceStartup - t0 < 2f) yield return null;
                hp2 = c.HP;
                jumped = a != null ? (a.Jumped && !a.Hit)
                                   : (Shockwave.Jumps - jumps0 >= 1 && Shockwave.Hits - hits0 == hitsG);
                safe = Mathf.Abs(hp2 - hp1) < 1e-4f;
                yield return null;
                gone = g == null && a == null;   // destroyed when done
            }
            finally
            {
                if (g != null) Object.Destroy(g.gameObject);
                if (a != null) Object.Destroy(a.gameObject);
                Object.Destroy(go);
                Object.Destroy(M);
            }
            bool ok = rules && hurt && once && jumped && safe && gone;
            results.Add($"BOSS_SHOCKWAVE grow={grow} band={band} gaps={gaps} due={due} hurt={hurt}({hp0:0}->{hp1:0}) once={once} jumped={jumped} safe={safe} gone={gone} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
