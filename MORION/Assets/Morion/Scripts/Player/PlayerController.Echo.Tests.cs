using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    public static class WeaponEchoTests
    {
        // WEAPON_ECHO: rules (the practice sword has no echo; the longsword, moonlit blade and star staff echo their
        // set share, each wider than the last; an unknown weapon or the switch off gives none). Live, far from the
        // map with stand-ins: the echo hurts a creature inside its radius by its share of the hit, once, and leaves
        // one outside untouched.
        [AddonSelfTest]
        static IEnumerator WeaponEchoTest(List<string> results)
        {
            var T = ScriptableObject.CreateInstance<LookProfile>();
            float none = PlayerController.EchoShare(T, "novice_sword", out _);
            float sl = PlayerController.EchoShare(T, "iron_longsword", out float rl);
            float sm = PlayerController.EchoShare(T, "moonlit_blade", out float rm);
            float ss = PlayerController.EchoShare(T, "star_staff", out float rs);
            var lsStyle = WeaponSlash.Find(T, "iron_longsword");
            bool rules = none == 0f && sl > 0f && sm > 0f && ss > 0f && rl < rm && rm < rs
                      && lsStyle != null && Mathf.Abs(sl - lsStyle.FinisherEcho) < 1e-4f
                      && Mathf.Abs(rl - T.EchoRadius * lsStyle.FinisherEchoSize) < 1e-3f
                      && PlayerController.EchoShare(T, "no_such_weapon", out _) == 0f && PlayerController.EchoShare(null, "star_staff", out _) == 0f;
            T.EchoEnabled = false;
            rules &= PlayerController.EchoShare(T, "star_staff", out _) == 0f;
            Object.Destroy(T);

            var pc = Object.FindFirstObjectByType<PlayerController>();
            if (pc == null) { results.Add($"WEAPON_ECHO rules={rules} no player (live not judged) {(rules ? "PASS" : "FAIL")}"); yield break; }

            const float R = 1.5f;
            var center = new Vector3(240f, 50f, 240f);
            GameObject MakeStandIn(string name, Vector3 at)
            {
                var go = new GameObject(name);
                go.transform.position = at;
                var cap = go.AddComponent<CapsuleCollider>();
                cap.radius = 0.4f; cap.height = 1f; cap.center = Vector3.up * 0.5f; cap.isTrigger = true;
                go.AddComponent<Combatant>().Init(1000f, 0f);
                return go;
            }
            var inGo = MakeStandIn("EchoTestIn", center + Vector3.right * 0.5f);
            var outGo = MakeStandIn("EchoTestOut", center + Vector3.right * (R + 2.5f));
            bool hurt = false, spared = false, counted = false;
            float dealt = 0f, want = 0f;
            try
            {
                Physics.SyncTransforms();
                int e0 = pc.EchoesDone;
                var cin = inGo.GetComponent<Combatant>();
                var cout = outGo.GetComponent<Combatant>();
                int hits = pc.EchoForTest(center, 100f, 0.45f, R);
                dealt = 1000f - cin.HP;
                want = 45f * Combatant.LastComboMul;   // a live hit chain of hers makes any hit on a creature land harder
                hurt = hits == 1 && Mathf.Abs(dealt - want) < 0.05f;
                spared = Mathf.Abs(cout.HP - 1000f) < 1e-4f;
                counted = pc.EchoesDone == e0 + 1 && Mathf.Abs(pc.LastEchoShare - 0.45f) < 1e-4f && Mathf.Abs(pc.LastEchoRadius - R) < 1e-4f;
            }
            finally { Object.Destroy(inGo); Object.Destroy(outGo); }
            yield return null;
            bool ok = rules && hurt && spared && counted;
            results.Add($"WEAPON_ECHO rules={rules} hurt={hurt}({dealt:0.0}/{want:0.0}) spared={spared} counted={counted} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
