using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Combat
{
    public static class FlashFadeTests
    {
        // HITFEEL_FLASHFADE: the flash is full while holding, then falls and reaches exactly 0 at its end; with no
        // hold it starts falling at once; live: on a throw-away body under the map the overlay's colour only goes
        // down over the flash, dips below full before the end, and once over the materials are back and the
        // overlay slot keeps nothing faded (its block is dropped, or holds the overlay's own full colour).
        [AddonSelfTest]
        static IEnumerator FlashFadeTest(List<string> results)
        {
            bool rule = Mathf.Approximately(HitFeedback.FlashShareAt(0.1f, 0.1f, 0.3f, 1.5f), 1f)
                && Mathf.Approximately(HitFeedback.FlashShareAt(0.075f, 0.1f, 0.3f, 1.5f), 1f)
                && HitFeedback.FlashShareAt(0.035f, 0.1f, 0.3f, 1.5f) < 1f && HitFeedback.FlashShareAt(0.035f, 0.1f, 0.3f, 1.5f) > 0f
                && HitFeedback.FlashShareAt(0f, 0.1f, 0.3f, 1.5f) == 0f
                && HitFeedback.FlashShareAt(0.09f, 0.1f, 0f, 1f) < 1f
                && Mathf.Approximately(HitFeedback.FlashShareAt(0.01f, 0.1f, 1f, 1.5f), 1f);

            var hf = HitFeedback.Instance;
            if (hf == null || hf.Data == null || hf.Data.FlashMaterial == null || !hf.Data.FlashFadeEnabled)
            {
                results.Add($"HITFEEL_FLASHFADE rule={rule} no feedback, flash material or fade off (live not judged) {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            int id = Shader.PropertyToID("_BaseColor");
            var mat = hf.Data.FlashMaterial;
            bool hasColor = mat.HasProperty(id);   // false without a graphics device (batch mode): no block is set then
            float baseR = hasColor ? mat.GetColor(id).r : 1f;
            var go = new GameObject("FlashFadeSelfTest");
            go.transform.position = new Vector3(-40f, -400f, 0f);
            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.Destroy(body.GetComponent<Collider>());
            body.transform.SetParent(go.transform, false);
            var r = body.GetComponent<Renderer>();
            var c = go.AddComponent<Combatant>();
            c.Init(10f, 0f);
            var mpb = new MaterialPropertyBlock();
            int frames = 0, rises = 0; float minShare = 1f, prev = 1f;
            bool restored = false, clean = false;
            float leftR = -1f;
            try
            {
                hf.FlashRenderers(c, mat);
                bool applied = r.sharedMaterials.Length == 2 && r.sharedMaterials[1] == mat;
                float t0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t0 < hf.Data.FlashDuration + 0.15f)
                {
                    yield return null;
                    if (r == null) break;
                    if (r.sharedMaterials.Length < 2) break;   // over
                    r.GetPropertyBlock(mpb, 1);
                    float share;
                    if (!mpb.isEmpty) share = baseR > 1e-4f ? mpb.GetColor(id).r / baseR : 1f;
                    else if (!hasColor && hf.ActiveFlashes == 1) share = hf.LastFlashShare;   // no _BaseColor here: read the share
                    else continue;
                    frames++;
                    if (share > prev + 1e-3f) rises++;
                    prev = share;
                    minShare = Mathf.Min(minShare, share);
                }
                while (r != null && r.sharedMaterials.Length >= 2 && Time.realtimeSinceStartup - t0 < hf.Data.FlashDuration + 0.5f) yield return null;
                if (r != null)
                {
                    restored = r.sharedMaterials.Length == 1;
                    r.GetPropertyBlock(mpb, 1);
                    // dropped, or (where Unity keeps it) holding the overlay's own full colour: nothing faded left
                    clean = mpb.isEmpty || Mathf.Abs(mpb.GetColor(id).r - baseR) < 1e-3f;
                    leftR = mpb.isEmpty ? -1f : mpb.GetColor(id).r;
                }
                restored &= applied;
            }
            finally { if (go != null) Object.Destroy(go); }
            bool judged = frames >= 3;
            bool live = restored && clean && rises == 0 && (!judged || minShare < 0.99f);
            bool ok = rule && live;
            results.Add($"HITFEEL_FLASHFADE rule={rule} frames={frames}{(judged ? "" : " (few frames, dip not judged)")} minShare={minShare:0.00} "
                + $"rises={rises} restored={restored} clean={clean} colorProp={hasColor} left={(leftR < 0f ? "none" : leftR.ToString("0.00") + "/" + baseR.ToString("0.00"))} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
