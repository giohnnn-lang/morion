using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Combat
{
    public static class HitShudderTests
    {
        // HITFEEL_SHUDDER: the shake starts at 0, swings to both sides, never passes its size, is exactly 0 at its
        // end and off at size 0; its length follows the hit stop within the limits; live: on a live monster the
        // feedback starts a shake along the given direction, it moves only along that line, and it ends at rest.
        [AddonSelfTest]
        static IEnumerator ShudderTest(List<string> results)
        {
            float a = 0.05f, hz = 28f, secs = 0.2f, q = 1f / (4f * hz);
            float s1 = HitPunch.ShudderAt(q, secs, a, hz), s3 = HitPunch.ShudderAt(3f * q, secs, a, hz);
            bool math = HitPunch.ShudderAt(0f, secs, a, hz) == 0f && s1 > 0.9f * a * (1f - q / secs) && s3 < 0f
                && HitPunch.ShudderAt(secs, secs, a, hz) == 0f && HitPunch.ShudderAt(q, secs, 0f, hz) == 0f
                && Mathf.Abs(HitPunch.ShudderAt(0.0123f, secs, a, hz)) <= a + 1e-6f
                && Mathf.Approximately(HitFeedback.ShudderSecondsFor(0.01f, 0.06f, 0.25f), 0.06f)
                && Mathf.Approximately(HitFeedback.ShudderSecondsFor(0.1f, 0.06f, 0.25f), 0.1f)
                && Mathf.Approximately(HitFeedback.ShudderSecondsFor(0.9f, 0.06f, 0.25f), 0.25f);

            var hf = HitFeedback.Instance;
            Combatant pick = null;
            if (hf != null && hf.Data != null && hf.Data.ShudderEnabled)
                foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
                {
                    var c = ai.GetComponent<Combatant>();
                    if (!ai.Vanished && c != null && !c.IsDead) { pick = c; break; }
                }
            if (pick == null)
            {
                results.Add($"HITFEEL_SHUDDER math={math} no feedback, shudder off or no monster (live not judged) {(math ? "PASS" : "FAIL")}");
                yield break;
            }
            var D = hf.Data;
            int n0 = HitPunch.Shudders;
            // A direction is read from LastHitDirection; with none the feedback falls back to the screen's right.
            Vector3 want = pick.LastHitDirection.sqrMagnitude > 1e-4f ? pick.LastHitDirection.normalized : Vector3.zero;
            hf.ShudderVictim(pick, 0.12f, false);
            var p = pick.GetComponent<HitPunch>();
            bool started = p != null && HitPunch.Shudders == n0 + 1 && p.Shuddering
                && Mathf.Approximately(p.ShudderSeconds, HitFeedback.ShudderSecondsFor(0.12f, D.ShudderMinSeconds, D.ShudderMaxSeconds))
                && Mathf.Approximately(p.ShudderAmp, D.ShudderAmp)
                && (want == Vector3.zero || Vector3.Dot(p.ShudderDir, new Vector3(want.x, 0f, want.z).normalized) > 0.999f);
            float peak = 0f, offLine = 0f;
            int frames = 0;
            if (p != null)
            {
                float t0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t0 < p.ShudderSeconds + 0.1f)
                {
                    yield return null;
                    if (p == null) break;
                    Vector3 w = p.ShudderWorld;
                    if (w != Vector3.zero) frames++;
                    peak = Mathf.Max(peak, w.magnitude);
                    offLine = Mathf.Max(offLine, Vector3.Cross(w, p.ShudderDir).magnitude);
                }
            }
            bool rest = p != null && p.ShudderWorld == Vector3.zero && !p.Shuddering;
            bool judgedPeak = frames >= 3;
            bool live = started && rest && offLine < 1e-5f && peak <= D.ShudderAmp + 1e-5f && (!judgedPeak || peak > 0f);
            bool ok = math && live;
            results.Add($"HITFEEL_SHUDDER math={math} started={started} frames={frames}{(judgedPeak ? "" : " (few frames)")} "
                + $"peak={peak:0.000}/{D.ShudderAmp:0.000} offLine={offLine:0.00000} rest={rest} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
