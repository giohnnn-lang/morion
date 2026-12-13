using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    // MMOTION_BLOOMLULL self-test: rules (on the patch within its radius plus the margin, off past it, no patch with no
    // radius; the lull eases toward its target by dt/ease, clamped). Hook: her heal's blessed patch tells the creatures
    // once. Live on a creature: a patch under it eases it into a full droop near the set angle with its sway inside the
    // set angle; the patch moved away from it eases it back to nothing. No creature / time paused / patch off: that
    // part is reported, not judged.
    public static class BloomLullTests
    {
        [AddonSelfTest]
        static IEnumerator MonsterBloomLullTest(List<string> results)
        {
            bool rule = MonsterBounce.BloomLullOn(1.9f, 1.8f, 0.3f) && !MonsterBounce.BloomLullOn(2.2f, 1.8f, 0.3f) && !MonsterBounce.BloomLullOn(0f, 0f, 0.3f)
                        && Mathf.Abs(MonsterBounce.BloomLullStep(0f, 1f, 0.1f, 0.5f) - 0.2f) < 1e-4f
                        && Mathf.Abs(MonsterBounce.BloomLullStep(0.9f, 1f, 0.5f, 0.5f) - 1f) < 1e-4f
                        && Mathf.Abs(MonsterBounce.BloomLullStep(0.5f, 0f, 0.1f, 0.5f) - 0.3f) < 1e-4f
                        && MonsterBounce.BloomLullStep(0.1f, 0f, 1f, 0.5f) < 1e-6f;

            string hook = "hook=(not judged: no caster or bloom off)"; bool hookOk = true;
            var sc = Object.FindAnyObjectByType<SkillCaster>();
            var L = Morion.UiSkin.Look;
            if (sc != null && L != null && L.HealBloomEnabled && L.HealBloomSeconds > 0f)
            {
                try
                {
                    int s0 = MonsterAI.BloomSoothes;
                    sc.HealBloomForTest(new Vector3(-910f, -480f, 910f), 10f);
                    hookOk = MonsterAI.BloomSoothes == s0 + 1;
                    hook = $"hook={hookOk}";
                }
                finally
                {
                    if (sc != null) sc.HealBloomClearForTest();
                    foreach (var a in Object.FindObjectsByType<MonsterBounce>(FindObjectsInactive.Exclude)) a.BloomLullClearForTest();
                }
            }

            string live = "live=(not judged: no creature or time paused)"; bool liveOk = true;
            MonsterAI pick = null; MonsterBounce mb = null;
            if (Time.timeScale >= 0.05f)
                foreach (var a in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
                {
                    var c = a.GetComponent<Combatant>(); var b = a.GetComponent<MonsterBounce>();
                    if (c == null || c.IsDead || b == null || b.Profile == null || !b.Profile.BloomLullEnabled || b.Profile.BloomLullDroopDeg <= 1f
                        || a.Vanished || a.FrozenNow) continue;
                    pick = a; mb = b; break;
                }
            if (pick != null)
            {
                bool full = false, back = false; float droop = 0f, roll = 0f;
                float ease = Mathf.Max(0.05f, mb.Profile.BloomLullEase);
                try
                {
                    mb.BloomLullClearForTest();
                    var t = pick.transform;
                    mb.BloomLull(t.position, 2f, ease * 4f + 3f);
                    float g = Time.time, r = Time.realtimeSinceStartup;
                    while (mb != null && Time.time - g < ease + 0.6f && Time.realtimeSinceStartup - r < ease + 6f)
                    {
                        yield return null;
                        if (mb == null) break;
                        droop = Mathf.Max(droop, mb.BloomLullDroopNow); roll = Mathf.Max(roll, Mathf.Abs(mb.BloomLullRollNow));
                        if (mb.BloomLullAmpNow > 0.99f) { full = true; break; }
                    }
                    if (mb != null)
                    {
                        mb.BloomLull(t.position + Vector3.right * 50f, 2f, ease * 4f + 3f);
                        g = Time.time; r = Time.realtimeSinceStartup;
                        while (mb != null && mb.BloomLullAmpNow > 0f && Time.time - g < ease + 0.6f && Time.realtimeSinceStartup - r < ease + 6f) yield return null;
                        back = mb != null && mb.BloomLullAmpNow <= 0f && Mathf.Abs(mb.BloomLullDroopNow) < 1e-4f;
                    }
                }
                finally { if (mb != null) mb.BloomLullClearForTest(); }
                if (mb == null) live = "live=(creature gone mid-test, not judged)";
                else
                {
                    var P = mb.Profile;
                    bool drooped = droop > P.BloomLullDroopDeg * 0.9f && droop <= P.BloomLullDroopDeg + 1e-3f;
                    bool sway = roll <= Mathf.Abs(P.BloomLullSwayDeg) + 1e-3f;
                    liveOk = full && drooped && sway && back;
                    live = $"full={full} droop={drooped}({droop:0.0}) sway={sway}({roll:0.0}) back={back}";
                }
            }
            yield return null;
            bool ok = rule && hookOk && liveOk;
            results.Add($"MMOTION_BLOOMLULL rule={rule} {hook} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
