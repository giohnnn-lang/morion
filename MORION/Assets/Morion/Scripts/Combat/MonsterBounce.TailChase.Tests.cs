using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    // MMOTION_TAILCHASE self-test: rules (only the listed species; the spin eases off and eases to a stop at whole
    // turns; the hops bounce; the dizzy wobble dies away and is 0 at both ends). Live on a free creature made to chase:
    // it spins close to the set turns, wobbles dizzily after, and ends upright and facing as before. No creature /
    // time paused: reported, not judged.
    public static class TailChaseTests
    {
        [AddonSelfTest]
        static IEnumerator MonsterTailChaseTest(List<string> results)
        {
            const float eps = 1e-3f;
            var probe = ScriptableObject.CreateInstance<CreatureMotionProfile>();
            bool species;
            try
            {
                probe.TailChaseSpecies = "fox, wolf";
                species = MonsterBounce.TailChaseSpeciesOf(probe, "wolf") && MonsterBounce.TailChaseSpeciesOf(probe, "fox")
                          && !MonsterBounce.TailChaseSpeciesOf(probe, "slime") && !MonsterBounce.TailChaseSpeciesOf(probe, "");
            }
            finally { Object.Destroy(probe); }
            bool rule = species
                        && Mathf.Abs(MonsterBounce.TailChaseSpin(0f, 2f)) < eps && Mathf.Abs(MonsterBounce.TailChaseSpin(1f, 2f) - 720f) < eps
                        && Mathf.Abs(MonsterBounce.TailChaseSpin(0.5f, 2f) - 360f) < eps && MonsterBounce.TailChaseSpin(0.1f, 2f) < 72f
                        && Mathf.Abs(MonsterBounce.TailChaseHops(0.125f, 4f) - 1f) < eps && Mathf.Abs(MonsterBounce.TailChaseHops(0f, 4f)) < eps
                        && Mathf.Abs(MonsterBounce.TailChaseDizzy(0f, 1.1f, 9f, 2.2f)) < eps && Mathf.Abs(MonsterBounce.TailChaseDizzy(1.1f, 1.1f, 9f, 2.2f)) < eps
                        && Mathf.Abs(MonsterBounce.TailChaseDizzy(1f / 8.8f, 1.1f, 9f, 2.2f)) > 7f;

            MonsterBounce mb = null;
            if (Time.timeScale >= 0.05f)
                foreach (var a in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
                {
                    var b = a.GetComponent<MonsterBounce>();
                    if (b == null || !b.isActiveAndEnabled || b.Profile == null || !b.Profile.TailChaseEnabled) continue;
                    if (b.Profile.TailChaseTurns < 1f || b.Profile.TailChaseSeconds < 0.4f) continue;
                    mb = b; break;
                }
            if (mb == null)
            {
                results.Add($"MMOTION_TAILCHASE rule={rule} live=(not judged: no free creature or time paused) {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            var P = mb.Profile;
            bool started = false, over = false;
            float spun = 0f, dizzy = 0f;
            try
            {
                mb.TailChaseClearForTest();
                mb.TailChaseFreeForTest = true;
                int n0 = mb.TailChases;
                mb.TailChaseStartForTest();
                started = mb.TailChasing && mb.TailChases == n0 + 1;
                float len = Mathf.Max(0.2f, P.TailChaseSeconds) + Mathf.Max(0f, P.TailChaseDizzySeconds);
                float g = Time.time, r = Time.realtimeSinceStartup;
                while (mb != null && mb.TailChasing && Time.time - g < len + 0.5f && Time.realtimeSinceStartup - r < len + 6f)
                {
                    yield return null;
                    if (mb == null) break;
                    spun = Mathf.Max(spun, Mathf.Abs(mb.TailChaseSpinNow));
                    dizzy = Mathf.Max(dizzy, Mathf.Abs(mb.TailChaseDizzyNow));
                }
                if (mb == null) { results.Add($"MMOTION_TAILCHASE rule={rule} live=(not judged: creature gone mid-test) {(rule ? "PASS" : "FAIL")}"); yield break; }
                over = !mb.TailChasing && Mathf.Abs(mb.TailChaseSpinNow) < eps && Mathf.Abs(mb.TailChaseDizzyNow) < eps;
            }
            finally { if (mb != null) mb.TailChaseClearForTest(); }
            float full = Mathf.Round(P.TailChaseTurns) * 360f;
            bool live = started && over && spun > full * 0.9f && spun <= full + eps
                        && (P.TailChaseDizzyDeg <= 0.5f || P.TailChaseDizzySeconds <= 0.1f || dizzy > P.TailChaseDizzyDeg * 0.3f);
            bool ok = rule && live;
            results.Add($"MMOTION_TAILCHASE rule={rule} started={started} spun={spun:0}/{full:0} dizzy={dizzy:0.#} over={over} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
