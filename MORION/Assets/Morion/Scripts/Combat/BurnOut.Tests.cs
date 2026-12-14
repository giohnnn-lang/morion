using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    // FX_BURNOUT self-test: rules (only a creature still lit, never the boss; the smoke starts at its rate, thins and
    // is gone by its time; late embers are a share of it). Hook: a creature set alight is noted as burning when it
    // falls, the same creature once doused is not (the fire is put out at once, so it never ticks). Live, far off in
    // the world: a burn-out on dry ground kicks up its embers, lets out about the smoke its rate adds up to, then
    // clears itself away; one in water hisses steam and leaves nothing behind. Burn-out off / no light bits / time
    // paused: that part is reported, not judged.
    public static class BurnOutTests
    {
        [AddonSelfTest]
        static IEnumerator BurnOutTest(List<string> results)
        {
            const float eps = 1e-3f;
            bool rule = BurnOut.Due(true, true, false) && !BurnOut.Due(true, false, false) && !BurnOut.Due(true, true, true) && !BurnOut.Due(false, true, false)
                        && Mathf.Abs(BurnOut.SmokeRate(8f, 0f, 2.6f) - 8f) < eps && BurnOut.SmokeRate(8f, 2.6f, 2.6f) < eps && BurnOut.SmokeRate(8f, -0.1f, 2.6f) < eps
                        && Mathf.Abs(BurnOut.SmokeRate(8f, 1.3f, 2.6f) - 2f) < eps
                        && BurnOut.SmokeRate(8f, 0.5f, 2.6f) > BurnOut.SmokeRate(8f, 1.5f, 2.6f)
                        && Mathf.Abs(BurnOut.EmberRate(8f, 0.15f) - 1.2f) < eps && BurnOut.EmberRate(8f, 0f) < eps;

            var D = MonsterAI.Feel;
            if (D == null || !D.BurnOutEnabled || HitMatter.Instance == null || Time.timeScale < 0.05f)
            {
                results.Add($"FX_BURNOUT rule={rule} hook/live=(not judged: burn-out off, no light bits or time paused) {(rule ? "PASS" : "FAIL")}");
                yield break;
            }

            // hook
            string hook = "hook=(not judged: no live creature or burning off)"; bool hookOk = true;
            MonsterAI pick = null; Combatant body = null;
            if (D.BurnEnabled && D.BurnSeconds > 0f)
                foreach (var a in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
                {
                    var c = a.GetComponent<Combatant>();
                    if (c == null || c.IsDead || a.Vanished || a.GetComponent<BossPulse>() != null || a.GetComponent<Burning>() != null) continue;
                    pick = a; body = c; break;
                }
            if (pick != null)
            {
                bool litNoted = false, dousedNoted = true;
                Burning b = null;
                try
                {
                    b = Burning.Ignite(body, 1f);
                    pick.BurnOutNoteForTest();
                    litNoted = pick.BurnOutDueForTest;
                    if (b != null) b.Douse();
                    pick.BurnOutNoteForTest();
                    dousedNoted = pick.BurnOutDueForTest;
                }
                finally
                {
                    if (b != null) { b.Douse(); Object.Destroy(b); }
                    if (pick != null) pick.BurnOutClearForTest();
                }
                hookOk = b == null || (litNoted && !dousedNoted);
                hook = b == null ? "hook=(not judged: it would not light)" : $"lit={litNoted} doused={dousedNoted}";
            }

            var hfx = HitFeedback.Instance;
            bool noMat = hfx == null || hfx.Data == null || hfx.Data.SparkMaterial == null;   // no spark material: smoke and steam cannot draw
            // live: dry ground
            BurnOut bo = null;
            bool made = false, embers = false, smoke = false, cleared = false;
            int wisps = 0; float want = D.BurnOutSmokeRate * Mathf.Max(0.2f, D.BurnOutSeconds) / 3f;
            float lifeAll = Mathf.Max(0.2f, D.BurnOutSeconds) + Mathf.Max(0.1f, D.BurnOutSmokeLife) * 1.3f;
            try
            {
                int e0 = HitMatter.Instance.BurnOutEmberBits;
                bo = BurnOut.At(new Vector3(372f, 64f, 372f), false);
                made = bo != null;
                if (made)
                {
                    embers = D.BurnOutEmbers <= 0 || (bo.Embers >= D.BurnOutEmbers && HitMatter.Instance.BurnOutEmberBits >= e0 + D.BurnOutEmbers);
                    float g = Time.time, r = Time.realtimeSinceStartup;
                    while (bo != null && Time.time - g < lifeAll + 0.5f && Time.realtimeSinceStartup - r < lifeAll + 8f)
                    {
                        wisps = bo.Wisps;
                        yield return null;
                    }
                    cleared = bo == null;
                    smoke = D.BurnOutSmokeRate <= 0.5f || noMat || (wisps >= Mathf.FloorToInt(want * 0.5f) - 1 && wisps <= Mathf.CeilToInt(want * 1.5f) + 2);
                }
            }
            finally { if (bo != null) Object.Destroy(bo.gameObject); }

            // live: water
            int h0 = BurnOut.Hisses, p0 = Steam.PuffsMade, s0 = BurnOut.Spawned;
            var wet = BurnOut.At(new Vector3(372f, 64f, 380f), true);
            bool hiss = wet == null && BurnOut.Hisses == h0 + 1 && BurnOut.Spawned == s0 && (Steam.PuffsMade >= p0 + Mathf.Max(1, D.BurnOutHissPuffs) || noMat);
            if (wet != null) Object.Destroy(wet.gameObject);

            bool ok = rule && hookOk && made && embers && smoke && cleared && hiss;
            results.Add($"FX_BURNOUT rule={rule} {hook} made={made} embers={embers} smoke={smoke}({wisps}/~{want:0.0}) cleared={cleared} hiss={hiss} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
