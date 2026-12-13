using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    // ULT_CHAINBLOOM self-test: the blow rule (attack x ultimate multiplier x share, never negative). Live, far below
    // the world: a small bloom at a fallen dummy strikes a near dummy once for the blow, leaves a far one and the
    // fallen one alone, does not strike the near one twice, caps at UltChainMax, and with the test flag off it only
    // shows (no blow). The ultimate's gauge is put back after. No ultimate in the scene: the live part is not judged.
    public static class UltimateChainTests
    {
        [AddonSelfTest]
        static IEnumerator UltChainBloomTest(List<string> results)
        {
            bool rule = Mathf.Abs(UltimateStrike.ChainBlow(10f, 4f, 0.5f) - 20f) < 1e-4f && UltimateStrike.ChainBlow(10f, 4f, -1f) == 0f
                        && UltimateStrike.ChainBlow(-5f, 4f, 0.5f) == 0f;

            string live; bool liveOk;
            var u = UltimateStrike.Instance;
            if (u == null) { live = "(not judged: no ultimate)"; liveOk = true; }
            else
            {
                var D = ScriptableObject.CreateInstance<HitFeelData>();
                D.UltChainRadius = 3f; D.UltChainMax = 2; D.UltChainKnock = 0f;
                var made = new List<GameObject>();
                Vector3 at = new Vector3(820f, -480f, 820f);
                Combatant Make(string n, Vector3 off)
                {
                    var go = new GameObject(n); go.transform.position = at + off; made.Add(go);
                    var col = go.AddComponent<SphereCollider>(); col.radius = 0.4f; col.isTrigger = true;
                    var c = go.AddComponent<Combatant>(); c.Init(1000f, 0f); return c;
                }
                float g0 = u.Gauge;
                try
                {
                    var fell = Make("ChainFell", Vector3.zero);
                    var near = Make("ChainNear", new Vector3(1.5f, 0f, 0f));
                    var near2 = Make("ChainNear2", new Vector3(0f, 0f, 1.8f));
                    var near3 = Make("ChainNear3", new Vector3(-1.2f, 0f, 1.2f));
                    var far = Make("ChainFar", new Vector3(8f, 0f, 0f));
                    Physics.SyncTransforms();
                    u.ChainClearForTest();
                    UltimateStrike.ChainLiveForTest = false;
                    int b0 = u.ChainBlooms;
                    int shown = u.ChainFrom(at, 50f, D, fell);
                    bool lookOnly = shown == 0 && u.ChainBlooms == b0 + 1 && near.HP >= 1000f;
                    UltimateStrike.ChainLiveForTest = true;
                    int h0 = u.ChainHits;
                    int struck = u.ChainFrom(at, 50f, D, fell);
                    int nearHit = (near.HP < 1000f ? 1 : 0) + (near2.HP < 1000f ? 1 : 0) + (near3.HP < 1000f ? 1 : 0);
                    bool capped = struck == 2 && nearHit == 2 && u.ChainHits == h0 + 2;
                    bool spared = far.HP >= 1000f && fell.HP >= 1000f;
                    float hp1 = near.HP + near2.HP + near3.HP;
                    int again = u.ChainFrom(at, 50f, D, fell);   // the third near one is still fresh; the first two are not struck again
                    bool once = again == 1 && Mathf.Abs((near.HP + near2.HP + near3.HP) - hp1) > 1e-3f && near.HP < 1000f && near2.HP < 1000f && near3.HP < 1000f;
                    liveOk = lookOnly && capped && spared && once;
                    live = $"lookOnly={lookOnly} capped={capped}({struck}) spared={spared} once={once}({again})";
                }
                finally
                {
                    UltimateStrike.ChainLiveForTest = false;
                    u.ChainClearForTest();
                    u.SetGaugeForTest(g0);
                    foreach (var g in made) if (g != null) Object.Destroy(g);
                    Object.Destroy(D);
                }
            }
            yield return null;
            bool ok = rule && liveOk;
            results.Add($"ULT_CHAINBLOOM rule={rule} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
