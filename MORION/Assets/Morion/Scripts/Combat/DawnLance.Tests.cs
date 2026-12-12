using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public static class DawnLanceTests
    {
        // COMBAT_DAWNLANCE: rules (the lance falls quickly, flashes wider as it lands and thins to nothing; the
        // flower opens only after it lands, fully by the end of the bloom, then fades out). Live under the map: a
        // lance lands, its flower opens near fully and it is gone after its time. With the ultimate: a foe it strikes
        // gets a lance at its feet.
        [AddonSelfTest]
        static IEnumerator DawnLanceTest(List<string> results)
        {
            var D = ScriptableObject.CreateInstance<HitFeelData>();
            float s = D.LanceStrike, lg = D.LanceLinger, b = D.LanceBloom, bf = D.LanceBloomFade;
            bool fall = DawnLance.FallAt(0f, D) == 0f && DawnLance.FallAt(s * 0.5f, D) > 0f && DawnLance.FallAt(s, D) >= 1f;
            bool width = DawnLance.WidthAt(s * 0.5f, D) == 1f && DawnLance.WidthAt(s + 0.001f, D) > 1.2f
                         && DawnLance.WidthAt(s + lg * 0.6f, D) < 1f && DawnLance.WidthAt(s + lg, D) < 1e-3f;
            bool open = DawnLance.OpenAt(s * 0.5f, D) == 0f && DawnLance.OpenAt(s + b * 0.5f, D) > 0.5f && DawnLance.OpenAt(s + b, D) >= 0.999f
                        && DawnLance.FlowerFadeAt(s + b, D) == 1f && DawnLance.FlowerFadeAt(s + b + bf, D) < 1e-4f
                        && DawnLance.Life(D) >= s + b + bf - 1e-4f;
            Object.Destroy(D);
            bool rules = fall && width && open;
            string ruleText = $"fall={fall} width={width} open={open}";

            var hf = HitFeedback.Instance;
            if (hf == null || hf.Data == null || !hf.Data.LanceEnabled)
            {
                results.Add($"COMBAT_DAWNLANCE {ruleText} (live skipped: off or no feel data) {(rules ? "PASS" : "FAIL")}");
                yield break;
            }
            var F = hf.Data;
            DawnLance l = null;
            bool made = false, landed = false, gone = false;
            float peak = 0f;
            try
            {
                int n0 = DawnLance.Spawned;
                l = DawnLance.Spawn(new Vector3(748f, -470f, 752f), F.UltColor, F.UltCoreColor);
                made = l != null && DawnLance.Spawned == n0 + 1 && l.Petals == Mathf.Clamp(F.LancePetals, 0, 16);
                float t0 = Time.time;
                while (l != null && Time.time - t0 < 2f)
                {
                    if (l.Landed) landed = true;
                    peak = Mathf.Max(peak, l.OpenShown);
                    yield return null;
                }
                gone = l == null;
            }
            finally
            {
                if (l != null) Object.Destroy(l.gameObject);
            }
            bool live = made && landed && peak > 0.9f && gone;

            string onUlt = "skipped";
            bool ultOk = true;
            var u = Morion.Player.UltimateStrike.Instance;
            if (u != null)
            {
                var foe = new GameObject("DawnLanceTestFoe");
                foe.transform.position = new Vector3(750f, -470f, 756f);
                var c = foe.AddComponent<Combatant>();
                try
                {
                    int k0 = u.Lances;
                    u.FoeStruckForTest(c, F);
                    bool one = u.Lances == k0 + 1 && DawnLance.Last != null
                               && (DawnLance.Last.transform.position - foe.transform.position).sqrMagnitude < 1e-4f;
                    ultOk = one;
                    onUlt = $"lanceAtFoe={one}";
                }
                finally
                {
                    if (DawnLance.Last != null) Object.Destroy(DawnLance.Last.gameObject);
                    Object.Destroy(foe);
                }
            }
            bool ok = rules && live && ultOk;
            results.Add($"COMBAT_DAWNLANCE {ruleText} made={made} landed={landed} open={peak:0.00} gone={gone} ult[{onUlt}] {(ok ? "PASS" : "FAIL")}");
        }
    }
}
