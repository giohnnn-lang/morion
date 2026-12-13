using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public static class BarrierBurstTests
    {
        // COMBAT_BARRIERBURST: rule (full at her side, the edge share at the reach, nothing past it, the boss only a
        // share). Live on stand-ins far from the map: a "her" stand-in whose barrier a blow uses up shoves a creature
        // beside her straight away from her (harder than one near the edge), leaves one out of reach alone, and does
        // no damage; with the burst switched off for play the same break shoves nothing.
        [AddonSelfTest]
        static IEnumerator BarrierBurstTest(List<string> results)
        {
            bool rule = Mathf.Abs(Combatant.BurstSpeed(0f, 3f, 9f, 0.5f, false, 0.25f) - 9f) < 1e-4f
                        && Mathf.Abs(Combatant.BurstSpeed(3f, 3f, 9f, 0.5f, false, 0.25f) - 4.5f) < 1e-4f
                        && Combatant.BurstSpeed(3.1f, 3f, 9f, 0.5f, false, 0.25f) == 0f
                        && Mathf.Abs(Combatant.BurstSpeed(0f, 3f, 8f, 0.5f, true, 0.25f) - 2f) < 1e-4f
                        && Combatant.BurstSpeed(0f, 0f, 9f, 0.5f, false, 0.25f) == 0f;

            string live = "(not judged)"; bool liveOk = true;
            var hf = HitFeedback.Instance;
            if (hf != null && hf.Data != null && hf.Data.BarrierBurstEnabled && Time.timeScale >= 0.05f && !Morion.PauseMenu.IsOpen)
            {
                var F = hf.Data;
                var center = new Vector3(-140f, 70f, 140f);
                float r = Mathf.Max(0.1f, F.BarrierBurstRadius);
                GameObject gh = null, ga = null, gb = null, gf = null;
                try
                {
                    gh = StandIn("BurstHer", center); var h = gh.GetComponent<Combatant>(); h.IsPlayer = true;
                    ga = StandIn("BurstNear", center + Vector3.right * 1f);
                    gb = StandIn("BurstEdge", center + Vector3.forward * (r * 0.85f));
                    gf = StandIn("BurstFar", center + Vector3.left * (r + 3f));
                    var a = ga.GetComponent<Combatant>(); var b = gb.GetComponent<Combatant>(); var f = gf.GetComponent<Combatant>();
                    Physics.SyncTransforms();

                    // off for play: a break shoves nothing
                    Combatant.BarrierBurstLiveForTest = false;
                    bool gatedOff = !MonsterAI.AutoRuns;
                    int n0 = Combatant.BarrierBursts;
                    if (gatedOff)
                    {
                        h.Shield = 4.5f; h.TakeDamage(5f, Vector3.right, 0f, false);   // just past the shield: it breaks, a sliver gets through
                        gatedOff = Combatant.BarrierBursts == n0 && a.KnockVelocity.sqrMagnitude < 1e-4f;
                    }
                    else gatedOff = true;   // in play the burst is meant to run

                    Combatant.BarrierBurstLiveForTest = true;
                    float ha = a.HP, hb = b.HP;
                    h.Shield = 4.5f;
                    h.TakeDamage(5f, Vector3.right, 0f, false);
                    bool burst = Combatant.BarrierBursts == n0 + 1 && Combatant.LastBurstPushed == 2;
                    Vector3 va = a.KnockVelocity, vb = b.KnockVelocity;
                    bool away = va.x > 0.5f && Mathf.Abs(va.z) < 0.2f && vb.z > 0.5f && Mathf.Abs(vb.x) < 0.2f;
                    bool falloff = va.magnitude > vb.magnitude;
                    bool farStill = f.KnockVelocity.sqrMagnitude < 1e-4f;
                    bool noHarm = Mathf.Abs(a.HP - ha) < 1e-3f && Mathf.Abs(b.HP - hb) < 1e-3f;
                    liveOk = gatedOff && burst && away && falloff && farStill && noHarm;
                    live = $"gatedOff={gatedOff} burst={burst} away={away} falloff={falloff}({va.magnitude:0.0}/{vb.magnitude:0.0}) farStill={farStill} noHarm={noHarm}";
                }
                finally
                {
                    Combatant.BarrierBurstLiveForTest = false;
                    if (gh != null) Object.Destroy(gh);
                    if (ga != null) Object.Destroy(ga);
                    if (gb != null) Object.Destroy(gb);
                    if (gf != null) Object.Destroy(gf);
                }
                yield return null;
            }
            bool ok = rule && liveOk;
            results.Add($"COMBAT_BARRIERBURST rule={rule} live[{live}] {(ok ? "PASS" : "FAIL")}");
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
