using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Morion.Systems
{
    public static class AmbientMotesWindTests
    {
        // LOOK_LEAFWIND: the leaf drift and tumble scale with the shared wind (double wind = double drift at
        // full follow, follow 0 = the fixed value, no wind director = the fixed value), and at runtime the leaf
        // system's noise strength is the one worked out from the current wind.
        [AddonSelfTest]
        static IEnumerator LeafWindTest(List<string> results)
        {
            var D = ScriptableObject.CreateInstance<Data.LookProfile>();
            D.LeafWind = 0.4f; D.LeafSway = 0.6f; D.LeafWindFollow = 1f; D.LeafSwayFollow = 0.5f;
            bool ok = true; var why = new List<string>();
            float a = AmbientMotes.LeafWindFor(D, 2f), b = AmbientMotes.LeafWindFor(D, 1f), c = AmbientMotes.LeafSwayFor(D, 2f);
            if (Mathf.Abs(a - 0.8f) > 1e-4f) { ok = false; why.Add("wind2 " + a.ToString("0.000")); }
            if (Mathf.Abs(b - 0.4f) > 1e-4f) { ok = false; why.Add("wind1 " + b.ToString("0.000")); }
            if (Mathf.Abs(c - 0.9f) > 1e-4f) { ok = false; why.Add("sway " + c.ToString("0.000")); }
            D.LeafWindFollow = 0f;
            if (Mathf.Abs(AmbientMotes.LeafWindFor(D, 2.5f) - 0.4f) > 1e-4f) { ok = false; why.Add("follow0"); }
            Object.Destroy(D);

            var m = AmbientMotes.Instance;
            string live = "no motes";
            if (m != null)
            {
                float t0 = Time.realtimeSinceStartup;
                while (m.Player == null && Time.realtimeSinceStartup - t0 < 2f) yield return null;
                if (m.Player != null)
                {
                    yield return null; yield return null;
                    var L = LookDirector.Instance != null ? LookDirector.Instance.Data : Data.LookProfile.LoadOrDefault();
                    float want = AmbientMotes.LeafWindFor(L, WindDirector.Current);
                    // the wind moves a little between frames; allow a small drift
                    if (Mathf.Abs(m.LastLeafWind - want) > 0.05f * Mathf.Max(0.1f, want)) { ok = false; why.Add("live " + m.LastLeafWind.ToString("0.000") + " vs " + want.ToString("0.000")); }
                    live = "drift=" + m.LastLeafWind.ToString("0.000") + " sway=" + m.LastLeafSway.ToString("0.000") + " wind=" + WindDirector.Current.ToString("0.00");
                }
                else live = "no heroine";
            }
            results.Add("LOOK_LEAFWIND " + live + (ok ? " PASS" : " " + string.Join(",", why) + " FAIL"));
        }
    }
}
