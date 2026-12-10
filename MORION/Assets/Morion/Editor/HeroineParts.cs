using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Morion.Data;
using Morion.Player;
using Morion.Systems;

namespace MorionEditor
{
    // Splits the decimated heroine mesh into submeshes from per-face labels
    // (ArtSource/HeroineParts/Heroine_lod.groups.txt, made by Tools/label_parts.py from the Tripo part
    // segmentation; face order = triangle order of the game mesh), builds a grayscale tintable copy of the
    // base color texture, and wires EquipPartTint on the Player. Rerunning LODBuilder.Import rebuilds the
    // mesh as one submesh; run this again afterwards.
    public static class HeroineParts
    {
        const string ScenePath = "Assets/Morion/Scenes/MorionPrototype.unity";
        const string MeshPath = "Assets/Morion/Art/Decimated/tripo_node_01a25e04_lod80k.asset";
        const string TintTexPath = "Assets/Morion/Art/Heroine/Heroine_tintable.png";
        const string TintMatPath = "Assets/Morion/Art/Heroine/Heroine_Tintable.mat";
        static string GroupsFile => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "ArtSource", "HeroineParts", "Heroine_lod.groups.txt"));

        // submesh index -> (name, slot). Index 0 is the body (never tinted).
        static readonly (string name, ItemSlot slot)[] PartDefs =
        {
            ("Body", ItemSlot.Torso), ("Cape", ItemSlot.Torso), ("HairClip", ItemSlot.Head), ("Pouch", ItemSlot.Accessory)
        };

        public static void Run()
        {
            URPSetup.ConvertMaterials();
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
            var groups = File.ReadAllLines(GroupsFile).Where(l => l.Length > 0).Select(int.Parse).ToArray();

            // 1) Submeshes
            // Face order comes from the decimated OBJ the asset was built from (same vertex indexing), so
            // the split can be redone after relabeling; a one-submesh asset is its own source.
            int[] tris = null;
            if (mesh.subMeshCount == 1) tris = mesh.GetTriangles(0);
            else
            {
                var obj = Path.Combine(LODBuilder.WorkDir, "Heroine_lod.obj");
                if (File.Exists(obj))
                {
                    var objMesh = LODBuilder.ReadObj(obj);
                    var cur = Enumerable.Range(0, mesh.subMeshCount).SelectMany(i => mesh.GetTriangles(i)).ToArray();
                    var cand = objMesh.triangles;
                    // same faces, different order: compare per-face sorted index triples as a set
                    System.Func<int[], HashSet<long>> key = t => new HashSet<long>(Enumerable.Range(0, t.Length / 3)
                        .Select(f => { var a = new[] { t[f * 3], t[f * 3 + 1], t[f * 3 + 2] }; System.Array.Sort(a); return ((long)a[0] << 40) ^ ((long)a[1] << 20) ^ a[2]; }));
                    if (objMesh.vertexCount == mesh.vertexCount && cand.Length == cur.Length && key(cand).SetEquals(key(cur))) tris = cand;
                    else Debug.LogWarning($"[PARTS] OBJ does not match the asset (verts {objMesh.vertexCount}/{mesh.vertexCount})");
                    Object.DestroyImmediate(objMesh);
                }
                if (tris == null) Debug.LogWarning("[PARTS] mesh already split and source OBJ unavailable; keeping current split");
            }
            if (tris != null)
            {
                if (tris.Length / 3 != groups.Length) throw new System.Exception($"[PARTS] faces {tris.Length / 3} != labels {groups.Length}");
                var lists = Enumerable.Range(0, PartDefs.Length).Select(_ => new List<int>()).ToArray();
                for (int f = 0; f < groups.Length; f++)
                    lists[groups[f]].AddRange(new[] { tris[f * 3], tris[f * 3 + 1], tris[f * 3 + 2] });
                mesh.subMeshCount = PartDefs.Length;
                for (int g = 0; g < lists.Length; g++) mesh.SetTriangles(lists[g], g, false);
                EditorUtility.SetDirty(mesh);
                AssetDatabase.SaveAssets();
            }
            Debug.Log($"[PARTS] submeshes={mesh.subMeshCount} " + string.Join(" ", Enumerable.Range(0, mesh.subMeshCount).Select(i => $"{PartDefs[i].name}={mesh.GetTriangles(i).Length / 3}")));

            // 2) Scene renderer + original material
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var player = GameObject.Find("Player");
            var smr = player.transform.Find("Visual/HeroineHD").GetComponentInChildren<SkinnedMeshRenderer>(true);
            if (smr.sharedMesh != mesh) throw new System.Exception($"[PARTS] heroine uses {smr.sharedMesh.name}");
            var existingTint = player.GetComponent<EquipPartTint>();
            var original = existingTint != null && existingTint.Original != null ? existingTint.Original : smr.sharedMaterials[0];
            var baseTex = original.GetTexture("_BaseMap") as Texture2D ?? original.mainTexture as Texture2D;
            if (baseTex == null) throw new System.Exception("[PARTS] original material has no base texture");

            // 3) Grayscale tintable texture (luminance) + per-part gain from the luminance under the part's UVs
            var src = ReadPixels(baseTex, out int w, out int h);
            var gray = new Color32[src.Length];
            for (int i = 0; i < src.Length; i++)
            {
                var c = src[i];
                byte l = (byte)Mathf.Clamp(Mathf.RoundToInt(0.299f * c.r + 0.587f * c.g + 0.114f * c.b), 0, 255);
                gray[i] = new Color32(l, l, l, c.a);
            }
            var gt = new Texture2D(w, h, TextureFormat.RGBA32, false);
            gt.SetPixels32(gray); gt.Apply();
            File.WriteAllBytes(Path.GetFullPath(Path.Combine(Application.dataPath, "..", TintTexPath)), gt.EncodeToPNG());
            Object.DestroyImmediate(gt);
            AssetDatabase.ImportAsset(TintTexPath);
            var ti = (TextureImporter)AssetImporter.GetAtPath(TintTexPath);
            ti.sRGBTexture = true; ti.maxTextureSize = Mathf.Max(w, h); ti.textureCompression = TextureImporterCompression.CompressedHQ;
            ti.SaveAndReimport();
            var tintTex = AssetDatabase.LoadAssetAtPath<Texture2D>(TintTexPath);

            var mat = AssetDatabase.LoadAssetAtPath<Material>(TintMatPath);
            if (mat == null) { mat = new Material(original); AssetDatabase.CreateAsset(mat, TintMatPath); }
            else mat.CopyPropertiesFromMaterial(original);
            mat.name = "Heroine_Tintable";
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tintTex);
            mat.mainTexture = tintTex;
            mat.SetColor("_BaseColor", Color.white);
            EditorUtility.SetDirty(mat);

            var uvs = mesh.uv;
            var parts = new List<EquipPartTint.Part>();
            for (int g = 1; g < PartDefs.Length; g++)
            {
                double sum = 0; int n = 0;
                foreach (var vi in mesh.GetTriangles(g).Distinct())
                {
                    var uv = uvs[vi];
                    int x = Mathf.Clamp(Mathf.FloorToInt(Mathf.Repeat(uv.x, 1f) * w), 0, w - 1);
                    int y = Mathf.Clamp(Mathf.FloorToInt(Mathf.Repeat(uv.y, 1f) * h), 0, h - 1);
                    // gray is sRGB; the shader multiplies in linear space
                    sum += Mathf.GammaToLinearSpace(gray[y * w + x].r / 255f); n++;
                }
                float mean = n > 0 ? (float)(sum / n) : 0.5f;
                float gain = Mathf.Clamp(0.55f / Mathf.Max(0.05f, mean), 0.6f, 2.2f);
                parts.Add(new EquipPartTint.Part { Name = PartDefs[g].name, Slot = PartDefs[g].slot, SubMesh = g, Gain = gain });
                Debug.Log($"[PARTS] {PartDefs[g].name} slot={PartDefs[g].slot} verts={n} meanLin={mean:F3} gain={gain:F2}");
            }

            // 4) Component + renderer material slots
            var tint = existingTint != null ? existingTint : player.AddComponent<EquipPartTint>();
            tint.Target = smr; tint.Original = original; tint.Tintable = mat; tint.Parts = parts.ToArray();
            smr.sharedMaterials = Enumerable.Repeat(original, PartDefs.Length).ToArray();
            EditorUtility.SetDirty(tint); EditorUtility.SetDirty(smr);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();

            // 5) Captures: plain vs. mantle + circlet + charm (front and back; the default capture view faces her back). Not saved.
            var catalog = new ItemCatalog(AssetDatabase.FindAssets("t:ItemData", new[] { "Assets/Morion/Resources/MorionItems" })
                .Select(gd => AssetDatabase.LoadAssetAtPath<ItemData>(AssetDatabase.GUIDToAssetPath(gd))));
            var cam = GameObject.Find("Main Camera").GetComponent<Camera>();
            var plain = new GameState();
            tint.Apply(plain);
            LODBuilder.Capture(cam, smr, "Preview_parts_plain_back.png");
            LODBuilder.Capture(cam, smr, "Preview_parts_plain.png", new Vector3(-1f, 0.55f, -1f));
            foreach (var (label, ids) in new[] {
                ("royal", new[] { "kings_mantle", "leaf_circlet", "fox_charm" }),
                ("jelly", new[] { "slime_jelly_vest", "mushroom_ring" }) })
            {
                var st = new GameState { Level = 10 };
                foreach (var id in ids) st.Equip(catalog.Create(id, 80), out _);
                tint.Apply(st);
                LODBuilder.Capture(cam, smr, $"Preview_parts_{label}_back.png");
                LODBuilder.Capture(cam, smr, $"Preview_parts_{label}.png", new Vector3(-1f, 0.55f, -1f));
                Debug.Log($"[PARTS] {label}: cape={tint.IsTinted(1)} clip={tint.IsTinted(2)} pouch={tint.IsTinted(3)}");
            }
        }

        static Color32[] ReadPixels(Texture2D tex, out int w, out int h)
        {
            w = tex.width; h = tex.height;
            var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(tex, rt);
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var copy = new Texture2D(w, h, TextureFormat.RGBA32, false);
            copy.ReadPixels(new Rect(0, 0, w, h), 0, 0); copy.Apply();
            RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt);
            var px = copy.GetPixels32();
            Object.DestroyImmediate(copy);
            return px;
        }
    }
}
