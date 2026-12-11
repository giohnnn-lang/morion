using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;

namespace Morion.Systems
{
    public static class AmbienceTests
    {
        // LOOK_AMBIENCE: each of the three beds is a 12 s loop that is neither silent nor clipped and has no click
        // where it wraps; walking into the cave swaps to the cave bed and fades it up while the old bed fades
        // out; the village gets birds; an area not in the list gets the default bed.
        [AddonSelfTest]
        static IEnumerator AmbienceTest(List<string> results)
        {
            var p = Sfx.Profile;
            if (!p.AmbienceEnabled) { results.Add("LOOK_AMBIENCE off in profile PASS"); yield break; }
            if (Ambience.Instance == null) new GameObject("Ambience").AddComponent<Ambience>();
            yield return null;
            var amb = Ambience.Instance;
            if (amb == null) { results.Add("LOOK_AMBIENCE no ambience system FAIL"); yield break; }

            bool clipsOk = true; string clipInfo = "";
            foreach (var bed in new[] { AmbienceBed.Birds, AmbienceBed.Breeze, AmbienceBed.Cave })
            {
                var c = Ambience.Clip(bed);
                if (c == null) { clipsOk = false; clipInfo += bed + ":null "; continue; }
                var d = new float[c.samples];
                c.GetData(d, 0);
                double sum = 0; float peak = 0f, jump = 0f;
                for (int i = 0; i < d.Length; i++)
                {
                    sum += d[i] * d[i]; peak = Mathf.Max(peak, Mathf.Abs(d[i]));
                    if (i > 0) jump = Mathf.Max(jump, Mathf.Abs(d[i] - d[i - 1]));
                }
                float rms = Mathf.Sqrt((float)(sum / Mathf.Max(1, d.Length)));
                float wrap = Mathf.Abs(d[0] - d[d.Length - 1]);
                float secs = (float)c.samples / c.frequency;
                // the wrap may be no bigger a step than the loudest step inside the loop
                bool ok = rms > 0.004f && peak <= 0.95f && wrap <= jump + 1e-4f && Mathf.Abs(secs - 12f) < 0.05f;
                clipsOk &= ok;
                clipInfo += $"{bed}:rms={rms:0.000},peak={peak:0.00},wrap={wrap:0.000}/{jump:0.000} ";
            }

            // regions -> beds
            var villageBed = Ambience.BedFor("모리온 마을", out _);
            var nowhereBed = Ambience.BedFor("어디에도 없는 곳", out _);
            bool mapping = nowhereBed == p.AmbienceDefaultBed;
            string village = null, cave = null;
            if (p.AmbienceZones != null)
                foreach (var z in p.AmbienceZones)
                {
                    if (z == null) continue;
                    if (village == null && z.Bed == AmbienceBed.Birds) village = z.Region;
                    if (cave == null && z.Bed == AmbienceBed.Cave) cave = z.Region;
                }

            // cross-fade: force the cave, then the field
            int ch0 = amb.Changes;
            amb.ForcedRegionForTest = cave ?? "이끼 동굴";
            yield return null;
            var bedNow = amb.CurrentBed;
            float t0 = Time.realtimeSinceStartup, up = 0f;
            while (Time.realtimeSinceStartup - t0 < Mathf.Min(1.5f, p.AmbienceFade)) { up = Mathf.Max(up, amb.CurrentVolume); yield return null; }
            bool swapped = (cave == null || bedNow == AmbienceBed.Cave) && amb.Changes > ch0 && (up > 0f || p.AmbienceVolume * p.Master <= 0f);
            amb.ForcedRegionForTest = "어디에도 없는 곳";
            yield return null;
            bool outgoing = amb.CurrentBed == p.AmbienceDefaultBed && (amb.OutgoingVolume > 0f || up <= 0f);
            amb.ForcedRegionForTest = null;
            yield return null;

            bool ok2 = clipsOk && mapping && swapped && outgoing && (village == null || villageBed == AmbienceBed.Birds);
            results.Add($"LOOK_AMBIENCE {clipInfo}map={mapping} swap={swapped} up={up:0.000} crossfade={outgoing} {(ok2 ? "PASS" : "FAIL")}");
        }
    }
}
