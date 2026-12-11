using System.Collections.Generic;
using UnityEngine;

namespace Morion.Systems
{
    // Runtime wind-sway values for Morion/WindLit materials.
    // Why runtime: the other Lit passes (shadow/depth/meta) use the package LitInput CBUFFER without
    // _SwayAmp/_SwayHeight, so built players drop these float values from material serialization
    // (editor YAML keeps them; player GetFloat returned 0). Setting them at load is deterministic.
    public static class WindMaterials
    {
        public static int AppliedCount { get; private set; }

        static readonly Dictionary<string, (float amp, float height)> Table = new()
        {
            { "Wind_grass_", (0.05f, 0.55f) },
            { "Wind_bush_", (0.04f, 1.2f) },
            { "Wind_tree_", (0.12f, 5.2f) },
        };

        public static void Apply()
        {
            var done = new HashSet<Material>();
            AppliedCount = 0;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
            {
                var m = r.sharedMaterial;
                if (m == null || m.shader == null || m.shader.name != "Morion/WindLit" || !done.Add(m)) continue;
                foreach (var kv in Table)
                {
                    if (!m.name.StartsWith(kv.Key)) continue;
                    m.SetFloat("_SwayAmp", kv.Value.amp);
                    m.SetFloat("_SwayHeight", kv.Value.height);
                    AppliedCount++;
                    Debug.Log($"[WIND] runtime sway {m.name}: amp={kv.Value.amp} h={kv.Value.height}");
                    break;
                }
            }
        }
    }
}
