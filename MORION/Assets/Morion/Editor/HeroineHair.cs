using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Morion.Player;

namespace MorionEditor
{
    // Paints hair strands and a soft highlight ring onto a COPY of the heroine's base colour. The UV atlas is far
    // too fragmented to paint in 2D, so every texel is classified by where it sits on the 3D body: brown texels
    // on the upper body count as hair, the face area is left untouched. Mesh and rig are not modified.
    public static class HeroineHair
    {
        const string SourceTex = "Assets/Morion/Art/Heroine/tripo_convert_01a25e04-2925-75f4-846d-1382a4278eb2.fbm/MorionHeroine_HD_v1_basecolor.jpg";
        const string OutTex = "Assets/Morion/Art/Heroine/Heroine_hair_basecolor.png";
        const string OutMat = "Assets/Morion/Art/Heroine/Heroine_Hair.mat";

        public static void Run()
        {
            var player = GameObject.Find("Player");
            var tint = player.GetComponent<EquipPartTint>();
            var smr = (SkinnedMeshRenderer)tint.Target;
            var source = AssetDatabase.LoadAssetAtPath<Texture2D>(SourceTex);
            if (source == null) throw new System.Exception("[HAIR] source texture missing");

            int size = 2048;
            var rt = RenderTexture.GetTemporary(size, size, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(source, rt);
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, size, size), 0, 0); tex.Apply();
            RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt);
            var src = tex.GetPixels32();
            var dst = (Color32[])src.Clone();

            // vertex positions in the player's space (y up, z forward)
            var baked = new Mesh();
            smr.BakeMesh(baked, true);
            var toPlayer = player.transform.worldToLocalMatrix * smr.transform.localToWorldMatrix;
            var pos = baked.vertices.Select(v => toPlayer.MultiplyPoint3x4(v)).ToArray();
            Object.DestroyImmediate(baked);
            float minY = pos.Min(p => p.y), height = pos.Max(p => p.y) - minY;
            var head = pos.Where(p => (p.y - minY) / height > 0.8f).ToArray();
            var axis = head.Aggregate(Vector3.zero, (a, b) => a + b) / head.Length;
            float headRadius = head.Max(p => new Vector2(p.x - axis.x, p.z - axis.z).magnitude);

            var uv = smr.sharedMesh.uv;
            var painted = new bool[size * size];
            var covered = new bool[size * size];
            var tris = smr.sharedMesh.GetTriangles(0); // submesh 0 = body, includes the hair
            int count = 0;
            for (int i = 0; i < tris.Length; i += 3)
            {
                int ia = tris[i], ib = tris[i + 1], ic = tris[i + 2];
                Vector2 a = uv[ia] * size, b = uv[ib] * size, c = uv[ic] * size;
                float area = (b.x - a.x) * (c.y - a.y) - (c.x - a.x) * (b.y - a.y);
                if (Mathf.Abs(area) < 1e-5f) continue;
                int x0 = Mathf.Max(0, (int)Mathf.Min(a.x, b.x, c.x) - 1), x1 = Mathf.Min(size - 1, (int)Mathf.Max(a.x, b.x, c.x) + 1);
                int y0 = Mathf.Max(0, (int)Mathf.Min(a.y, b.y, c.y) - 1), y1 = Mathf.Min(size - 1, (int)Mathf.Max(a.y, b.y, c.y) + 1);
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                    {
                        var p = new Vector2(x + 0.5f, y + 0.5f);
                        float wb = ((p.x - a.x) * (c.y - a.y) - (c.x - a.x) * (p.y - a.y)) / area;
                        float wc = ((b.x - a.x) * (p.y - a.y) - (p.x - a.x) * (b.y - a.y)) / area;
                        float wa = 1f - wb - wc;
                        if (wa < -0.08f || wb < -0.08f || wc < -0.08f) continue;
                        int idx = y * size + x;
                        covered[idx] = true;
                        Vector3 w = pos[ia] * wa + pos[ib] * wb + pos[ic] * wc;
                        float h = (w.y - minY) / height;
                        if (h < 0.48f) continue;
                        Color col = src[idx];
                        Color.RGBToHSV(col, out float hue, out float sat, out float val);
                        bool brown = (hue < 0.11f || hue > 0.97f) && sat > 0.45f && val > 0.1f && val < 0.68f;
                        if (!brown) continue;
                        float forward = (w.z - axis.z) / headRadius;
                        bool face = h < 0.77f && forward > 0.35f && Mathf.Abs(w.x - axis.x) < headRadius * 0.65f;
                        if (face) continue;

                        float angle = Mathf.Atan2(w.x - axis.x, w.z - axis.z);
                        float flow = angle + Mathf.Sin(h * 9f + angle * 2f) * 0.12f; // strands curve as they fall
                        float broad = Mathf.PerlinNoise(flow * 9f + 11f, h * 2.2f) - 0.5f;
                        float fine = Mathf.PerlinNoise(flow * 31f + 3f, h * 4f) - 0.5f;
                        float shade = 1f + broad * 0.55f + fine * 0.4f;
                        shade *= Mathf.Lerp(0.78f, 1.06f, Mathf.InverseLerp(0.5f, 0.85f, h)); // darker toward the tips
                        var result = col * shade;
                        float ringAt = 0.87f + Mathf.Sin(flow * 11f) * 0.012f + fine * 0.05f;
                        float ring = Mathf.Exp(-Mathf.Pow((h - ringAt) / 0.026f, 2f));
                        float low = Mathf.Exp(-Mathf.Pow((h - (ringAt - 0.2f)) / 0.02f, 2f)) * 0.4f;
                        result = Color.Lerp(result, new Color(0.96f, 0.68f, 0.43f), Mathf.Clamp01((ring + low) * (0.5f + broad)));
                        result.a = col.a;
                        dst[idx] = result;
                        if (!painted[idx]) { painted[idx] = true; count++; }
                    }
            }
            // pad painted islands into the unused atlas space so mip levels don't bleed the old colour in
            for (int pass = 0; pass < 4; pass++)
            {
                var grow = (bool[])painted.Clone();
                for (int y = 1; y < size - 1; y++)
                    for (int x = 1; x < size - 1; x++)
                    {
                        int idx = y * size + x;
                        if (painted[idx] || covered[idx]) continue;
                        foreach (int n in new[] { idx - 1, idx + 1, idx - size, idx + size })
                            if (painted[n]) { dst[idx] = dst[n]; grow[idx] = true; break; }
                    }
                painted = grow;
            }

            tex.SetPixels32(dst); tex.Apply();
            File.WriteAllBytes(Path.GetFullPath(Path.Combine(Application.dataPath, "..", OutTex)), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(OutTex);
            var imp = (TextureImporter)AssetImporter.GetAtPath(OutTex);
            imp.maxTextureSize = size; imp.textureCompression = TextureImporterCompression.CompressedHQ;
            imp.SaveAndReimport();

            var mat = AssetDatabase.LoadAssetAtPath<Material>(OutMat);
            if (mat == null)
            {
                mat = new Material(tint.Original);
                AssetDatabase.CreateAsset(mat, OutMat);
            }
            var painting = AssetDatabase.LoadAssetAtPath<Texture2D>(OutTex);
            mat.SetTexture("_BaseMap", painting);
            mat.mainTexture = painting;
            EditorUtility.SetDirty(mat);
            var old = tint.Original;
            tint.Original = mat;
            smr.sharedMaterials = smr.sharedMaterials.Select(m => m == old ? mat : m).ToArray();
            EditorUtility.SetDirty(tint);
            EditorUtility.SetDirty(smr);
            Debug.Log($"[HAIR] painted texels={count} headRadius={headRadius:F2} height={height:F2}");
        }
    }
}
