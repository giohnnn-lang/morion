using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Systems;

namespace Morion.Player
{
    public static class EmberEdgeTests
    {
        // WEAPON_EMBEREDGE: rules (the heat is a share of the blow, none for none). Live on her: the fireball's edge
        // starts and thaws a frosted blade; a blade hit on a test target far from the world lights it; the ice nova's
        // frost puts the embers out; with a sword in hand embers are shed along it meanwhile. Her edges and the target go after.
        [AddonSelfTest]
        static IEnumerator EmberEdgeTest(List<string> results)
        {
            bool rule = Mathf.Abs(PlayerController.EmberIgniteHeat(40f, 0.5f) - 20f) < 1e-4f && PlayerController.EmberIgniteHeat(-5f, 0.5f) == 0f
                        && PlayerController.EmberIgniteHeat(40f, -1f) == 0f;

            string live = "(not judged)"; bool liveOk = true;
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var D = MonsterAI.Feel;
            if (ctl == null) live = "(not judged: no heroine)";
            else if (D == null || !D.EmberEdgeEnabled || D.EmberEdgeSeconds < 0.5f || !D.BurnEnabled || D.BurnSeconds <= 0f) live = "(not judged: off in data)";
            else if (Time.timeScale < 0.05f || Morion.PauseMenu.IsOpen) live = "(not judged: paused)";
            else
            {
                var go = new GameObject("EmberEdgeTestTarget"); go.transform.position = new Vector3(-830f, -470f, 812f);
                var c = go.AddComponent<Combatant>(); c.Init(1000f, 0f);
                var look = ctl.GetComponent<EquipLook>();
                try
                {
                    PlayerController.EmberEdgeLiveForTest = true;
                    ctl.BeginFrostEdge();
                    ctl.BeginEmberEdge();
                    bool started = ctl.EmberEdgeLeft > 0f && ctl.FrostEdgeLeft <= 0f;
                    int i0 = ctl.EmberEdgeIgnites;
                    ctl.EmberHitForTest(c, 40f);
                    var burn = c.GetComponent<Burning>();
                    bool lit = ctl.EmberEdgeIgnites == i0 + 1 && burn != null && burn.Lit;
                    int s0 = look != null ? look.EmberEdgeSparkles : 0;
                    float g0 = Time.time, r0 = Time.realtimeSinceStartup;
                    while (Time.time - g0 < 0.35f && Time.realtimeSinceStartup - r0 < 3f) yield return null;
                    bool shed = look == null || !look.isActiveAndEnabled || !look.HasBladeForTest || look.EmberEdgeSparkles > s0;
                    ctl.BeginFrostEdge();
                    bool doused = ctl.EmberEdgeLeft <= 0f || !D.FrostEdgeEnabled;
                    liveOk = started && lit && shed && doused;
                    live = $"started={started} lit={lit} shed={shed} doused={doused}";
                }
                finally
                {
                    PlayerController.EmberEdgeLiveForTest = false;
                    ctl.EmberEdgeClearForTest();
                    ctl.FrostEdgeClearForTest();
                    var b = c != null ? c.GetComponent<Burning>() : null;
                    if (b != null) b.Douse();
                    Object.Destroy(go);
                }
            }
            bool ok = rule && liveOk;
            results.Add($"WEAPON_EMBEREDGE rule={rule} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
