using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Combat
{
    public static class PunchWobbleTests
    {
        // HITFEEL_WOBBLE: the wobble starts at 0, goes tall first, fades to exactly 0 at its end and is off at share 0;
        // the feedback hands its data to the punch; live: a plain "Visual" goes taller than rest while the squash is
        // over, then sits exactly at rest, and the squash's Active window is not stretched by the wobble.
        [AddonSelfTest]
        static IEnumerator PunchWobbleTest(List<string> results)
        {
            float amt = 0.2f, share = 0.5f, hz = 7f, secs = 0.25f;
            bool math = Mathf.Abs(HitPunch.WobbleAt(0f, amt, share, hz, secs)) < 1e-5f
                && HitPunch.WobbleAt(0.02f, amt, share, hz, secs) > 0f
                && HitPunch.WobbleAt(secs, amt, share, hz, secs) == 0f
                && Mathf.Abs(HitPunch.WobbleAt(secs - 0.001f, amt, share, hz, secs)) < 1e-3f
                && HitPunch.WobbleAt(0.02f, amt, 0f, hz, secs) == 0f
                && Mathf.Abs(HitPunch.WobbleAt(0.03f, amt, share, hz, secs)) <= share * amt + 1e-5f;

            var hf = HitFeedback.Instance;
            bool wired = true;
            string wiredNote = "n/a";
            if (hf != null && hf.Data != null)
            {
                foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
                {
                    var c = ai.GetComponent<Combatant>();
                    if (ai.Vanished || c == null || c.IsDead) continue;
                    hf.PunchVisual(c);
                    var hp = c.GetComponent<HitPunch>();
                    wired = hp != null && Mathf.Approximately(hp.WobbleShare, Mathf.Max(0f, hf.Data.PunchWobbleShare))
                        && Mathf.Approximately(hp.WobbleSeconds, Mathf.Max(0f, hf.Data.PunchWobbleSeconds));
                    wiredNote = $"{hf.Data.PunchWobbleShare:0.00}/{hf.Data.PunchWobbleSeconds:0.00}";
                    break;
                }
            }

            var go = new GameObject("WobbleProbe");
            var vis = new GameObject("Visual").transform;
            vis.SetParent(go.transform, false);
            vis.localScale = Vector3.one;
            float maxY = 1f, endErr = 0f, dur = 0.08f;
            int wobFrames = 0, activeInWobble = 0;
            bool live = true, judged = false;
            try
            {
                var p = go.AddComponent<HitPunch>();
                int w0 = HitPunch.Wobbles;
                p.SetWobble(share, hz, secs);
                p.Kick(dur, amt);
                bool counted = HitPunch.Wobbles == w0 + 1;
                float t0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t0 < dur + secs + 0.15f)
                {
                    yield return null;
                    if (go == null) break;
                    if (p.Wobbling)
                    {
                        wobFrames++;
                        if (p.Active) activeInWobble++;
                        maxY = Mathf.Max(maxY, vis.localScale.y);
                    }
                }
                yield return null; // LateUpdate after the window applies the rest scale
                endErr = (vis.localScale - Vector3.one).magnitude;
                judged = wobFrames >= 3;
                if (judged) live = counted && maxY > 1.0005f && activeInWobble == 0 && endErr < 1e-4f && !p.Wobbling;
                else live = counted && endErr < 1e-4f;
            }
            finally { if (go != null) Object.Destroy(go); }

            bool ok = math && wired && live;
            results.Add($"HITFEEL_WOBBLE math={math} wired={wired}({wiredNote}) frames={wobFrames}{(judged ? "" : " (few frames, tall not judged)")} "
                + $"peakY={maxY:0.0000} activeInWobble={activeInWobble} endErr={endErr:0.00000} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
