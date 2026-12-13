using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public static class CritCutTests
    {
        // HIT_CRITCUT: rules (no line for an ordinary hit, one for a critical or a kill, two for a killing critical,
        // none when off; the length is at least the set length, grows with a tall body and with a kill; the line
        // zips across, holds at full width, then thins to nothing; its slant faces the camera, is a unit vector and
        // leans against the blow). Live, far above the map: an ordinary hit draws nothing, a critical draws a cut,
        // a killing critical two, and all are gone once their time is up (real time).
        [AddonSelfTest]
        static IEnumerator CritCutTest(List<string> results)
        {
            var L = UiSkin.Look;
            bool lines = CritCut.LinesFor(L, false, false) == 0 && CritCut.LinesFor(L, true, false) == (L.CritCutEnabled ? 1 : 0)
                      && CritCut.LinesFor(L, false, true) == (L.CritCutEnabled ? 1 : 0) && CritCut.LinesFor(L, true, true) == (L.CritCutEnabled ? 2 : 0);
            bool was = L.CritCutEnabled;
            L.CritCutEnabled = false; lines &= CritCut.LinesFor(L, true, true) == 0; L.CritCutEnabled = was;
            float l0 = CritCut.LengthFor(L, false, 0f), lTall = CritCut.LengthFor(L, false, 10f), lKill = CritCut.LengthFor(L, true, 0f);
            bool length = l0 >= Mathf.Max(0.1f, L.CritCutLength) - 1e-4f && lTall >= l0 && lKill >= l0;
            float life = CritCut.LifeOf(L);
            bool timing = CritCut.DrawnAt(L, 0f) <= 0.01f && CritCut.DrawnAt(L, L.CritCutDraw + 0.01f) >= 0.999f
                       && Mathf.Abs(CritCut.WidthAt(L, L.CritCutDraw + L.CritCutHold * 0.5f) - 1f) < 1e-4f
                       && CritCut.WidthAt(L, life) <= 1e-3f;
            Vector3 d = CritCut.CutDir(Vector3.right, Vector3.up, Vector3.right, 40f);
            Vector3 dl = CritCut.CutDir(Vector3.right, Vector3.up, Vector3.left, 40f);
            bool slant = Mathf.Abs(d.magnitude - 1f) < 1e-4f && Mathf.Abs(d.z) < 1e-4f && d.y > 0f && d.x < 0f && dl.x > 0f;
            bool rules = lines && length && timing && slant;

            if (!L.CritCutEnabled) { results.Add($"HIT_CRITCUT lines={lines} length={length} timing={timing} slant={slant} off (live not judged) {(rules ? "PASS" : "FAIL")}"); yield break; }

            var cc = CritCut.EnsureForTest();
            if (cc == null) { results.Add($"HIT_CRITCUT lines={lines} length={length} timing={timing} slant={slant} no system (live not judged) {(rules ? "PASS" : "FAIL")}"); yield break; }

            GameObject go = null;
            bool quiet = false, one = false, two = false, gone = false;
            int act0 = cc.ActiveCuts;
            try
            {
                go = new GameObject("CritCutStandIn");
                go.transform.position = new Vector3(-40f, 64f, -40f);
                var c = go.AddComponent<Combatant>();
                c.SetHealth(500f, 500f);
                int s0 = cc.Shown;
                cc.OnAnyDamaged(c, 10f, false, false);
                quiet = cc.Shown == s0;
                cc.OnAnyDamaged(c, 10f, true, false);
                one = cc.Shown == s0 + 1 && cc.LastLines == 1 && cc.ActiveCuts >= Mathf.Min(act0 + 1, Mathf.Clamp(L.CritCutPool, 1, 24)) && cc.LastLength >= l0 - 1e-4f;
                cc.ShowForTest(go.transform.position + Vector3.up, Vector3.right, 2, 2f, true);
                two = cc.LastLines == 2 && cc.ActiveCuts >= Mathf.Min(act0 + 3, Mathf.Clamp(L.CritCutPool, 1, 24));
            }
            finally
            {
                if (go != null) Object.Destroy(go);
            }
            float until = Time.realtimeSinceStartup + life + 0.25f;
            while (Time.realtimeSinceStartup < until) yield return null;
            gone = cc.ActiveCuts == 0;
            bool ok = rules && quiet && one && two && gone;
            results.Add($"HIT_CRITCUT lines={lines} length={length} timing={timing} slant={slant} quiet={quiet} one={one} two={two} gone={gone} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
