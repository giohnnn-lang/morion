using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Combat
{
    public partial class MonsterBounce
    {
        // MMOTION_RECOIL: a hit pushing a live monster to its right tips the top of its body to the right
        // (and a hit from the front tips it back), pops it up a little, and everything settles within 1.5 s.
        [AddonSelfTest]
        static IEnumerator RecoilTest(List<string> results)
        {
            MonsterBounce m = null;
            foreach (var b in Object.FindObjectsByType<MonsterBounce>(FindObjectsSortMode.None))
                if (b.Profile != null && b.Visual != null && (b._body == null || !b._body.IsDead)) { m = b; break; }
            if (m == null) { results.Add("MMOTION_RECOIL no live monster FAIL"); yield break; }
            if (!m.Profile.RecoilEnabled) { results.Add("MMOTION_RECOIL off in profile PASS"); yield break; }

            float TopAlong(Vector3 localDir) => Vector3.Dot(Quaternion.Euler(m.RecoilEuler) * Vector3.up, localDir);

            m._recPitch.Reset(); m._recRoll.Reset(); m._recHop.Reset();
            m.RecoilFrom(m.transform.right, false);
            float side = 0f, hop = 0f, t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 0.4f) { yield return null; side = Mathf.Max(side, TopAlong(Vector3.right)); hop = Mathf.Max(hop, m.RecoilHopValue); }

            m._recPitch.Reset(); m._recRoll.Reset(); m._recHop.Reset();
            m.RecoilFrom(-m.transform.forward, false);   // pushed backwards = hit from the front
            float back = 0f; t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 0.4f) { yield return null; back = Mathf.Max(back, TopAlong(Vector3.back)); }

            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 1.5f) yield return null;
            float rest = m.RecoilEuler.magnitude;

            bool ok = side > 0.05f && back > 0.05f && hop > 0.005f && rest < 0.5f;
            results.Add($"MMOTION_RECOIL species={m.SpeciesId} side={Mathf.Asin(Mathf.Clamp01(side)) * Mathf.Rad2Deg:F1}deg back={Mathf.Asin(Mathf.Clamp01(back)) * Mathf.Rad2Deg:F1}deg hop={hop * 100f:F1}cm rest={rest:F2}deg {(ok ? "PASS" : "FAIL")}");
        }
    }
}
