using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Data;
using Morion.Systems;

namespace Morion
{
    public static class DamageTallyTests
    {
        // UI_DMGTALLY: a hit continues the total only on the same creature, soon enough and not after it fell; the
        // number rolls up to the total and never past it; the colour warms with the total and turns gold on a kill.
        // Live on stand-ins far above the map: three real hits add up exactly, the shown number catches up, a kill
        // marks it, another creature or a pause starts a new total.
        [AddonSelfTest]
        static IEnumerator DamageTallyTest(List<string> results)
        {
            var L = ScriptableObject.CreateInstance<LookProfile>();
            bool cont = DamageTally.Continues(true, false, 1f, 2f, 2f) && !DamageTally.Continues(false, false, 1f, 1.5f, 2f)
                && !DamageTally.Continues(true, true, 1f, 1.5f, 2f) && !DamageTally.Continues(true, false, 1f, 3.5f, 2f);
            float r1 = DamageTally.RollTo(0f, 100f, 0.01f, 12f, 40f), r2 = DamageTally.RollTo(99.9f, 100f, 1f, 12f, 40f);
            bool roll = r1 > 0f && r1 < 100f && Mathf.Approximately(r2, 100f) && Mathf.Approximately(DamageTally.RollTo(120f, 100f, 0.1f, 12f, 40f), 100f);
            Color lo = DamageTally.ColorFor(L, 0f, false), hi = DamageTally.ColorFor(L, L.DmgTallyHotAt * 2f, false);
            bool color = lo == L.DmgTallyColorLow && hi == L.DmgTallyColorHigh && DamageTally.ColorFor(L, 10f, true) == L.DmgTallyKillColor;
            bool fade = DamageTally.AlphaAt(0.5f, 1f, 0.5f) == 1f && DamageTally.AlphaAt(1.25f, 1f, 0.5f) > 0.4f && DamageTally.AlphaAt(2f, 1f, 0.5f) == 0f
                && DamageTally.ScaleAt(0f, 1.35f) > 1.3f && Mathf.Approximately(DamageTally.ScaleAt(1f, 1.35f), 1f);
            bool enabled = L.DmgTallyEnabled;
            Object.Destroy(L);
            bool rule = cont && roll && color && fade;

            var dt = DamageTally.EnsureForTest();
            if (!enabled || !UiSkin.Look.DmgTallyEnabled)
            {
                results.Add($"UI_DMGTALLY tally off (live not judged) cont={cont} roll={roll} color={color} fade={fade} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            var made = new List<GameObject>();
            string live = ""; bool liveOk = false;
            try
            {
                Combatant Make(string n, Vector3 p) { var g = new GameObject(n); g.transform.position = p; made.Add(g); var c = g.AddComponent<Combatant>(); c.Init(1000f, 0f); return c; }
                var a = Make("TallyA", new Vector3(340f, 64f, -340f));
                var b = Make("TallyB", new Vector3(344f, 64f, -340f));
                yield return null;
                dt.ResetForTest();
                float s = a.TakeDamage(12f, Vector3.forward, 0f) + a.TakeDamage(20f, Vector3.forward, 0f) + a.TakeDamage(7f, Vector3.forward, 0f);
                bool adds = dt.Target == a && dt.Hits == 3 && Mathf.Abs(dt.Sum - s) < 0.01f;
                float rr = Time.realtimeSinceStartup;
                while (dt.Shown < dt.Sum - 0.01f && Time.realtimeSinceStartup - rr < 3f) yield return null;
                bool caught = dt.Target == a ? Mathf.Abs(dt.Shown - s) < 0.01f : true;   // something else hit meanwhile: not judged
                a.SetHealth(5f, 1000f);
                a.TakeDamage(50f, Vector3.forward, 0f);
                bool kill = dt.Target == a && dt.Killed && a.IsDead;
                float bd = b.TakeDamage(9f, Vector3.forward, 0f);
                bool fresh = dt.Target == b && dt.Hits == 1 && Mathf.Abs(dt.Sum - bd) < 0.01f;
                dt.HitForTest(b, 4f, false, Time.unscaledTime + 30f);
                bool pause = dt.Target == b && dt.Hits == 1 && Mathf.Approximately(dt.Sum, 4f);
                liveOk = adds && caught && kill && fresh && pause;
                live = $"sum={dt.Sum:0} adds={adds} caught={caught} kill={kill} fresh={fresh} pause={pause}";
            }
            finally
            {
                foreach (var g in made) if (g != null) Object.Destroy(g);
                dt.ResetForTest();
            }
            bool ok = rule && liveOk;
            results.Add($"UI_DMGTALLY {live} cont={cont} roll={roll} color={color} fade={fade} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
