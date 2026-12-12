using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public static class MonsterChillTests
    {
        // MMOTION_CHILL: rules (no chill unless slowed and still within the slow; full until the last ChillFadeOut,
        // then fading; the rim goes icy with the share and stays as it was at 0; the shiver stays within its amount and
        // the hunch lowers and widens). Live on a creature: the nova's slow set on it for a moment makes it shiver,
        // hunch and shed frost; once the slow is over it is back to normal. Its slow is put back afterwards.
        [AddonSelfTest]
        static IEnumerator MonsterChillTest(List<string> results)
        {
            var D = ScriptableObject.CreateInstance<HitFeelData>();
            float fo = D.ChillFadeOut;
            bool share = MonsterAI.ChillShareAt(1f, 2f, fo) == 0f && MonsterAI.ChillShareAt(0.4f, 0f, fo) == 0f
                         && MonsterAI.ChillShareAt(0.4f, fo * 3f, fo) == 1f
                         && Mathf.Abs(MonsterAI.ChillShareAt(0.4f, fo * 0.5f, fo) - 0.5f) < 1e-3f;
            Color rim = new Color(1f, 0.9f, 0.7f, 0.4f);
            var r0 = MonsterAI.ChillRim(rim, D.ChillRimColor, D.ChillRimStrength, 0f);
            var r1 = MonsterAI.ChillRim(rim, D.ChillRimColor, D.ChillRimStrength, 1f);
            bool rimOk = r0 == rim && Mathf.Abs(r1.b - D.ChillRimColor.b) < 1e-3f && Mathf.Abs(r1.a - D.ChillRimStrength) < 1e-3f;
            bool shiver = true, hunch;
            for (float t = 0f; t < 1f; t += 0.013f)
            {
                Vector3 p = Vector3.zero, e = Vector3.zero, s = Vector3.one;
                MonsterBounce.ChillPose(D, 1f, t, ref p, ref e, ref s, out float side);
                if (Mathf.Abs(side) > D.ChillShiverAmp + 1e-4f || Mathf.Abs(e.z) > D.ChillShiverDeg + 1e-3f) shiver = false;
            }
            {
                Vector3 p = Vector3.zero, e = Vector3.zero, s = Vector3.one, s0 = Vector3.one;
                MonsterBounce.ChillPose(D, 1f, 0.1f, ref p, ref e, ref s, out _);
                Vector3 p2 = Vector3.zero, e2 = Vector3.zero;
                MonsterBounce.ChillPose(D, 0f, 0.1f, ref p2, ref e2, ref s0, out _);
                hunch = s.y < 1f && s.x > 1f && s0 == Vector3.one && p2 == Vector3.zero;
            }
            bool rules = share && rimOk && shiver && hunch && D.ChillEnabled;
            string ruleText = $"share={share} rim={rimOk} shiver={shiver} hunch={hunch}";
            Object.Destroy(D);

            string live = "no creature (not judged)"; bool liveOk = true;
            MonsterAI pick = null;
            if (Time.timeScale >= 0.05f && !Morion.PauseMenu.IsOpen)
                foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
                {
                    var b = ai.GetComponent<Combatant>();
                    if (ai.Vanished || b == null || b.IsDead || ai.GetComponent<MonsterBounce>() == null) continue;
                    if (ai.SlowFactor < 1f && Time.time < ai.SlowUntil) continue;   // already slowed by a real nova
                    pick = ai; break;
                }
            else live = "paused (not judged)";
            if (pick != null)
            {
                var mb = pick.GetComponent<MonsterBounce>();
                float keepF = pick.SlowFactor, keepU = pick.SlowUntil;
                var F = MonsterAI.Feel;
                try
                {
                    int g0 = mb.FrostGlints;
                    pick.SlowFactor = 0.4f; pick.SlowUntil = Time.time + 1.2f;
                    float maxShiver = 0f, minY = 9f, shareSeen = 0f;
                    float t0 = Time.time, rt = Time.realtimeSinceStartup;
                    while (Time.time - t0 < 0.6f && Time.realtimeSinceStartup - rt < 3f)
                    {
                        maxShiver = Mathf.Max(maxShiver, Mathf.Abs(mb.ChillShiverNow));
                        shareSeen = Mathf.Max(shareSeen, mb.ChillShareNow);
                        yield return null;
                    }
                    int glints = mb.FrostGlints - g0;
                    while (Time.time - t0 < 1.4f && Time.realtimeSinceStartup - rt < 6f) yield return null;
                    yield return null;
                    bool over = pick.ChillShare == 0f && mb.ChillShareNow == 0f && mb.ChillShiverNow == 0f;
                    bool dead = pick.GetComponent<Combatant>().IsDead || pick.Vanished;
                    bool slowWorld = Time.time - t0 < 1.4f;
                    liveOk = dead || slowWorld || (shareSeen > 0.9f && maxShiver > 0f && glints > 0 && over);
                    live = dead ? "creature fell (not judged)" : slowWorld ? "world too slow (not judged)"
                        : $"on={pick.Data?.Id} share={shareSeen:0.##} shiver={maxShiver:0.###} frost={glints} over={over}";
                }
                finally { pick.SlowFactor = keepF; pick.SlowUntil = keepU; }
            }
            bool ok = rules && liveOk;
            results.Add($"MMOTION_CHILL {ruleText} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
