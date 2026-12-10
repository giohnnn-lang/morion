using System.Linq;
using UnityEditor;
using UnityEngine;

namespace MorionEditor
{
    public static class HeroinePipeline
    {
        const string FbxPath = "Assets/Morion/Art/Heroine/MorionHeroine_HD_v1.fbx";

        public static void Inspect()
        {
            AssetDatabase.ImportAsset(FbxPath, ImportAssetOptions.ForceUpdate);
            var all = AssetDatabase.LoadAllAssetsAtPath(FbxPath);
            Debug.Log($"[HEROINE] assets={all.Length} types={string.Join(",", all.Select(a => a.GetType().Name).Distinct())}");
            var clips = all.OfType<AnimationClip>().ToArray();
            foreach (var c in clips) Debug.Log($"[HEROINE] clip name={c.name} len={c.length:F2} frames={Mathf.RoundToInt(c.length * c.frameRate)} loop={c.isLooping}");
            var meshes = all.OfType<Mesh>().ToArray();
            foreach (var m in meshes) Debug.Log($"[HEROINE] mesh name={m.name} verts={m.vertexCount} tris={m.triangles.Length / 3} bones={m.bindposes.Length}");
            var roots = all.OfType<GameObject>().ToArray();
            Debug.Log($"[HEROINE] prefabRoots={roots.Length} names={string.Join(",", roots.Select(r => r.name))}");
            if (roots.Length > 0)
            {
                var inst = Object.Instantiate(roots[0]);
                var renderers = inst.GetComponentsInChildren<Renderer>();
                var bounds = new Bounds();
                bool first = true;
                foreach (var r in renderers) { if (first) { bounds = r.bounds; first = false; } else bounds.Encapsulate(r.bounds); }
                Debug.Log($"[HEROINE] bounds size={bounds.size} center={bounds.center} renderers={renderers.Length}");
                var anim = inst.GetComponentInChildren<Animator>();
                Debug.Log($"[HEROINE] animator={(anim != null ? anim.gameObject.name : "NONE")} avatar={(anim != null && anim.avatar != null ? "yes" : "no")}");
                Object.DestroyImmediate(inst);
            }
        }
    }
}
