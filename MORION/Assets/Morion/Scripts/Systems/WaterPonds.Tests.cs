using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Data;

namespace Morion.Systems
{
    public static class WaterPondsTests
    {
        // LOOK_WATER: the water shader loads and is supported; a throwaway pond 12 m from the heroine builds a
        // disc whose normals face up (visible from the quarter-view camera), sits on the ground there, and
        // Covers() says yes on the water and no 3 m past its shore (so grass is kept out only where it should).
        [AddonSelfTest]
        static IEnumerator WaterTest(List<string> results)
        {
            var w = WaterPonds.Instance;
            if (w == null) { results.Add("LOOK_WATER no WaterPonds FAIL"); yield break; }
            var D = LookDirector.Instance != null && LookDirector.Instance.Data != null ? LookDirector.Instance.Data : LookProfile.LoadOrDefault();
            // isSupported is judged against shaders known to draw on this machine (shafts, motes, ground grass):
            // on a GPU-less or software device every custom shader can report unsupported, which is not a water bug.
            string refs = ""; bool refSupported = false;
            foreach (var name in new[] { "MorionFeel/Shaft", "MorionFeel/MoteGlow", "MorionFeel/Grass" })
            {
                var rm = Resources.Load<Material>(name);
                if (rm == null || rm.shader == null) continue;
                refs += (refs.Length > 0 ? "," : "") + (rm.shader.isSupported ? "y" : "n");
                refSupported |= rm.shader.isSupported;
            }
            bool named = w.Material != null && w.Material.shader != null && w.Material.shader.name == "Morion/Water";
            bool shaderOk = named && (w.Material.shader.isSupported || !refSupported);

            Transform hero = null;
            foreach (var c in Object.FindObjectsByType<Combatant>(FindObjectsSortMode.None)) if (c.IsPlayer) { hero = c.transform; break; }
            Vector3 at = hero != null ? hero.position + hero.forward * 12f : Vector3.zero;
            var spec = new PondSpec { Center = new Vector2(at.x, at.z), Radius = 3f, Wobble = 0.2f, Seed = 7 };

            var mesh = WaterPonds.BuildMesh(spec, 48, 5);
            bool up = true;
            foreach (var n in mesh.normals) if (n.y < 0.99f) { up = false; break; }
            Object.Destroy(mesh);

            var go = w.Build(spec, D);
            bool built = go != null;
            float gap = float.NaN;
            if (built && WaterPonds.GroundHeight(spec.Center.x, spec.Center.y, out float gy)) gap = go.transform.position.y - gy;
            bool onGround = built && !float.IsNaN(gap) && Mathf.Abs(gap - D.WaterLift) < 0.05f;
            if (go != null) { Object.Destroy(go.GetComponent<MeshFilter>().sharedMesh); Object.Destroy(go); }

            D.Ponds.Add(spec);
            bool inside = WaterPonds.Covers(spec.Center.x + 1f, spec.Center.y, 0f);
            bool outside = !WaterPonds.Covers(spec.Center.x + spec.Radius * 1.3f + 3f, spec.Center.y, D.WaterGrassMargin);
            D.Ponds.Remove(spec);
            yield return null;

            bool ok = shaderOk && up && built && onGround && inside && outside;
            string sh = w.Material == null ? "noMaterial" : w.Material.shader == null ? "noShader" : $"{w.Material.shader.name}/{(w.Material.shader.isSupported ? "supported" : "unsupported")}";
            results.Add($"LOOK_WATER shader={(shaderOk ? "ok" : "BAD")} {sh} refs={refs} up={up} built={built} lift={gap:F2} covers in={inside} out={!outside} live={w.PondCount}{(D.Ponds.Count == 0 ? "(list empty)" : "")} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
