using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Morion.Combat;
using Morion.Data;

namespace MorionEditor
{
    public static class DungeonSetup
    {
        const string BossFbx = "Assets/Morion/Art/Boss/MorionBossSlimeKing_HD_v1.fbx";
        const string ScenePath = "Assets/Morion/Scenes/MorionPrototype.unity";

        static Material LoadOrMake(string name, Color c, float metallic = 0f, float smooth = 0.6f)
        {
            string path = $"Assets/Morion/Materials/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;
            m = new Material(Shader.Find("Standard"));
            m.name = name; m.color = c;
            m.SetFloat("_Metallic", metallic); m.SetFloat("_Glossiness", smooth);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        static GameObject Prim(GameObject parent, string name, PrimitiveType type, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent.transform);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        public static void IntegrateDungeon()
        {
            var stoneDark = LoadOrMake("StoneDark", new Color(0.42f, 0.42f, 0.48f));
            var stone = LoadOrMake("Stone", new Color(0.62f, 0.62f, 0.66f));
            var gold = LoadOrMake("Gold", new Color(1f, 0.8f, 0.25f), 0.85f, 0.4f);
            var wood = LoadOrMake("Wood", new Color(0.55f, 0.38f, 0.22f));
            var rock = LoadOrMake("Rock", new Color(0.60f, 0.60f, 0.62f));

            string bossPath = "Assets/Morion/Data/BossSlimeKing.asset";
            var bossData = AssetDatabase.LoadAssetAtPath<MonsterData>(bossPath);
            if (bossData == null)
            {
                bossData = ScriptableObject.CreateInstance<MonsterData>();
                bossData.Id = "slime_king"; bossData.DisplayName = "슬라임킹";
                bossData.MaxHP = 320f; bossData.Attack = 14f; bossData.Defense = 2f;
                bossData.MoveSpeed = 2.2f; bossData.SightRange = 15f; bossData.AttackRange = 3.2f;
                bossData.XPReward = 150; bossData.GoldReward = 200;
                AssetDatabase.CreateAsset(bossData, bossPath);
            }

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var old = GameObject.Find("DungeonZone");
            if (old != null) Object.DestroyImmediate(old);

            var dungeon = new GameObject("DungeonZone");
            dungeon.transform.position = new Vector3(22f, 0f, 16f);

            // Floor + walls (20x20, entrance gap on south/-Z side)
            Prim(dungeon, "Floor", PrimitiveType.Plane, new Vector3(0, 0.03f, 0), new Vector3(2.2f, 1, 2.2f), stoneDark);
            Prim(dungeon, "WallNorth", PrimitiveType.Cube, new Vector3(0, 2, 10), new Vector3(21, 4, 1), stone);
            Prim(dungeon, "WallEast", PrimitiveType.Cube, new Vector3(10, 2, 0), new Vector3(1, 4, 21), stone);
            Prim(dungeon, "WallWest", PrimitiveType.Cube, new Vector3(-10, 2, 0), new Vector3(1, 4, 21), stone);
            Prim(dungeon, "WallSouthL", PrimitiveType.Cube, new Vector3(-6.25f, 2, -10), new Vector3(8.5f, 4, 1), stone);
            Prim(dungeon, "WallSouthR", PrimitiveType.Cube, new Vector3(6.25f, 2, -10), new Vector3(8.5f, 4, 1), stone);
            Prim(dungeon, "Lintel", PrimitiveType.Cube, new Vector3(0, 4.6f, -10), new Vector3(5.5f, 1.2f, 1.4f), stoneDark);

            // Pillars + torches
            foreach (var (px, pz) in new[] { (-7f, -7f), (7f, -7f), (-7f, 7f), (7f, 7f) })
            {
                Prim(dungeon, "Pillar", PrimitiveType.Cylinder, new Vector3(px, 2, pz), new Vector3(0.9f, 4, 0.9f), stone);
                Prim(dungeon, "PillarCap", PrimitiveType.Cube, new Vector3(px, 4.2f, pz), new Vector3(1.4f, 0.4f, 1.4f), stoneDark);
            }
            foreach (var (px, pz) in new[] { (-3f, -8.5f), (3f, -8.5f), (0f, 8.5f) })
            {
                var torch = new GameObject("Torch");
                torch.transform.SetParent(dungeon.transform);
                torch.transform.localPosition = new Vector3(px, 0, pz);
                Prim(torch, "Pole", PrimitiveType.Cylinder, new Vector3(0, 1.1f, 0), new Vector3(0.12f, 2.2f, 0.12f), wood);
                var flame = Prim(torch, "Flame", PrimitiveType.Sphere, new Vector3(0, 2.45f, 0), new Vector3(0.45f, 0.7f, 0.45f), gold);
                flame.GetComponent<Collider>().enabled = false;
                var lightGo = new GameObject("TorchLight");
                lightGo.transform.SetParent(torch.transform);
                lightGo.transform.localPosition = new Vector3(0, 2.5f, 0);
                var pl = lightGo.AddComponent<Light>();
                pl.type = LightType.Point; pl.color = new Color(1f, 0.7f, 0.35f); pl.intensity = 18f; pl.range = 11f;
            }
            Prim(dungeon, "Pedestal", PrimitiveType.Cylinder, new Vector3(0, 0.35f, 3), new Vector3(3.2f, 0.7f, 3.2f), stoneDark);

            // Cave entrance marker out in the field (west of dungeon)
            var cave = new GameObject("CaveEntrance");
            cave.transform.position = new Vector3(12f, 0f, 10f);
            Prim(cave, "RockL", PrimitiveType.Sphere, new Vector3(-1.8f, 1.2f, 0), new Vector3(2.2f, 2.6f, 2f), rock);
            Prim(cave, "RockR", PrimitiveType.Sphere, new Vector3(1.8f, 1.2f, 0), new Vector3(2.2f, 2.6f, 2f), rock);
            var top = Prim(cave, "RockTop", PrimitiveType.Sphere, new Vector3(0, 3.1f, 0), new Vector3(5.2f, 1.6f, 2.2f), rock);
            top.transform.rotation = Quaternion.Euler(0, 0, 4f);
            var signPost = Prim(cave, "SignPost", PrimitiveType.Cylinder, new Vector3(0, 0.8f, 1.8f), new Vector3(0.14f, 1.6f, 0.14f), wood);
            Prim(cave, "SignBoard", PrimitiveType.Cube, new Vector3(0, 1.5f, 1.8f), new Vector3(1.4f, 0.6f, 0.1f), wood);

            // Boss (HD Tripo mesh)
            var all = AssetDatabase.LoadAllAssetsAtPath(BossFbx);
            var bossPrefab = all.OfType<GameObject>().FirstOrDefault(g => g.name.Contains("BossSlimeKing"));
            if (bossPrefab == null) bossPrefab = all.OfType<GameObject>().FirstOrDefault(g => g.GetComponentInChildren<SkinnedMeshRenderer>() != null || g.GetComponentInChildren<MeshFilter>() != null);
            if (bossPrefab != null)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(bossPrefab, dungeon.transform);
                inst.name = "BossSlimeKing";
                inst.transform.localPosition = new Vector3(0, 0.7f, 3);
                // measure + scale to 3.2m height, center XZ on pedestal
                var b = new Bounds(); bool first = true;
                foreach (var r in inst.GetComponentsInChildren<Renderer>()) { if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds); }
                float s = b.size.y > 0.01f ? 3.2f / b.size.y : 1f;
                inst.transform.localScale = Vector3.one * s;
                var b2 = new Bounds(); first = true;
                foreach (var r in inst.GetComponentsInChildren<Renderer>()) { if (first) { b2 = r.bounds; first = false; } else b2.Encapsulate(r.bounds); }
                Vector3 target = dungeon.transform.position + new Vector3(0, 0, 3);
                inst.transform.position += new Vector3(target.x - b2.center.x, 0.7f - b2.min.y, target.z - b2.center.z);

                var cc = inst.AddComponent<CharacterController>();
                cc.height = 3f; cc.radius = 1.2f; cc.center = new Vector3(0, 1.5f, 0);
                var body = inst.AddComponent<Combatant>(); body.MaxHP = bossData.MaxHP; body.DefenseStat = bossData.Defense;
                var ai = inst.AddComponent<MonsterAI>(); ai.Data = bossData;
                inst.AddComponent<BossPulse>();
                // strip stray colliders from mesh children to avoid double-hit weirdness
                foreach (var col in inst.GetComponentsInChildren<Collider>()) if (col != cc) col.enabled = false;
                // Hide untextured stray sub-meshes (e.g. grey placeholder cube), keep largest textured mesh(es)
                var renderers = inst.GetComponentsInChildren<Renderer>();
                int maxTris = 0;
                foreach (var r in renderers)
                {
                    var mf = r.GetComponent<MeshFilter>();
                    var smr = r as SkinnedMeshRenderer;
                    int tris = mf != null ? mf.sharedMesh.triangles.Length : (smr != null ? smr.sharedMesh.triangles.Length : 0);
                    maxTris = System.Math.Max(maxTris, tris);
                }
                foreach (var r in renderers)
                {
                    var mf = r.GetComponent<MeshFilter>();
                    var smr = r as SkinnedMeshRenderer;
                    int tris = mf != null ? mf.sharedMesh.triangles.Length : (smr != null ? smr.sharedMesh.triangles.Length : 0);
                    var mat = r.sharedMaterial;
                    bool untextured = mat == null || mat.mainTexture == null;
                    Debug.Log($"[DUNGEON] bossPart name={r.gameObject.name} tris={tris / 3} mat={(mat != null ? mat.name : "null")} textured={mat != null && mat.mainTexture != null}");
                    if (tris < maxTris && untextured) { r.enabled = false; Debug.Log($"[DUNGEON] bossPart hidden (untextured stray): {r.gameObject.name}"); }
                }
                Debug.Log($"[DUNGEON] boss integrated scale={s:F2} bounds={b2.size}");
            }
            else Debug.LogWarning("[DUNGEON] boss prefab not found in " + BossFbx);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();

            // Overview preview of dungeon zone
            try
            {
                var camGo = GameObject.Find("Main Camera");
                var cam = camGo.GetComponent<Camera>();
                var qcam = camGo.GetComponent<Morion.Camera.QuarterViewCamera>();
                Vector3 center = dungeon.transform.position + new Vector3(0, 1, 0);
                camGo.transform.position = center + new Vector3(-16f, 17f, -17f);
                camGo.transform.LookAt(center);
                var rt = new RenderTexture(1280, 720, 24);
                cam.targetTexture = rt; cam.Render();
                var prev = RenderTexture.active; RenderTexture.active = rt;
                var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
                RenderTexture.active = prev; cam.targetTexture = null;
                string png = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Preview_dungeon.png"));
                File.WriteAllBytes(png, tex.EncodeToPNG());
                Debug.Log($"[DUNGEON] preview {png}");
                qcam.Snap();
                Object.DestroyImmediate(tex); Object.DestroyImmediate(rt);
            }
            catch (System.Exception e) { Debug.LogWarning($"[DUNGEON] preview skipped: {e.Message}"); }
            Debug.Log("[DUNGEON] integration done");
        }

        static Bounds Measure(GameObject go)
        {
            var b = new Bounds();
            bool first = true;
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds);
            }
            return b;
        }

        static GameObject PlaceOne(GameObject prefab, Transform parent, Vector3 worldSpot, float targetH, string name)
        {
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            inst.name = name;
            var b0 = Measure(inst);
            if (b0.size.y > 0.01f) inst.transform.localScale *= targetH / b0.size.y;
            var b1 = Measure(inst);
            inst.transform.position += new Vector3(worldSpot.x - b1.center.x, worldSpot.y - b1.min.y, worldSpot.z - b1.center.z);
            return inst;
        }

        static void HideRenderers(GameObject root, string targetName)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name != targetName) continue;
                foreach (var r in t.GetComponents<Renderer>()) r.enabled = false;
            }
        }

        // HD dressing: merged perimeter walls (single mesh), pillar + torch instances, cave arch.
        // Primitive walls/pillars stay as invisible colliders; renderer off only.
        public static void PlaceHD()
        {
            URPSetup.ConvertMaterials();
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var dungeon = GameObject.Find("DungeonZone");
            if (dungeon == null) throw new System.Exception("[DUNGEON] DungeonZone not found");
            var old = dungeon.transform.Find("DungeonHD");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var holder = new GameObject("DungeonHD");
            holder.transform.SetParent(dungeon.transform, false);

            var wallPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Morion/Art/Dungeon/MorionDungeonWalls_HD_v1.fbx");
            if (wallPrefab == null) throw new System.Exception("[DUNGEON] missing walls fbx");
            var walls = (GameObject)PrefabUtility.InstantiatePrefab(wallPrefab, holder.transform);
            walls.name = "WallsHD";
            foreach (var n in new[] { "WallNorth", "WallEast", "WallWest", "WallSouthL", "WallSouthR", "Lintel" })
                HideRenderers(dungeon, n);

            var pillarPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Morion/Art/Dungeon/MorionPillar_HD_v1.fbx");
            var torchPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Morion/Art/Dungeon/MorionTorch_HD_v1.fbx");
            if (pillarPrefab == null || torchPrefab == null) throw new System.Exception("[DUNGEON] missing pillar/torch fbx");
            int pi = 0;
            foreach (var (px, pz) in new[] { (-7f, -7f), (7f, -7f), (-7f, 7f), (7f, 7f) })
                PlaceOne(pillarPrefab, holder.transform, dungeon.transform.position + new Vector3(px, 0f, pz), 4.4f, $"PillarHD_{pi++}");
            HideRenderers(dungeon, "Pillar"); HideRenderers(dungeon, "PillarCap");
            int ti = 0;
            foreach (var (px, pz) in new[] { (-3f, -8.5f), (3f, -8.5f), (0f, 8.5f) })
                PlaceOne(torchPrefab, holder.transform, dungeon.transform.position + new Vector3(px, 0f, pz), 2.6f, $"TorchHD_{ti++}");
            HideRenderers(dungeon, "Pole"); HideRenderers(dungeon, "Flame");

            // Cave entrance arch (field)
            var cave = GameObject.Find("CaveEntrance");
            if (cave != null)
            {
                var caveOld = GameObject.Find("CaveHD");
                if (caveOld != null) Object.DestroyImmediate(caveOld);
                var caveHolder = new GameObject("CaveHD");
                caveHolder.transform.position = cave.transform.position;
                var cavePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Morion/Art/Dungeon/MorionCave_HD_v1.fbx");
                if (cavePrefab != null)
                {
                    PlaceOne(cavePrefab, caveHolder.transform, cave.transform.position, 3.9f, "CaveArchHD");
                    HideRenderers(cave, "RockL"); HideRenderers(cave, "RockR"); HideRenderers(cave, "RockTop");
                }
                else Debug.Log("[DUNGEON] cave HD skipped (fbx missing; primitive arch kept)");
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            var cam = GameObject.Find("Main Camera").GetComponent<Camera>();
            void Shot(Vector3 from, Vector3 look, string file)
            {
                cam.transform.position = from; cam.transform.LookAt(look);
                var rt = new RenderTexture(1280, 720, 24);
                cam.targetTexture = rt;
                cam.Render(); cam.Render();
                var prev = RenderTexture.active; RenderTexture.active = rt;
                var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
                RenderTexture.active = prev; cam.targetTexture = null;
                File.WriteAllBytes(Path.GetFullPath(Path.Combine(Application.dataPath, "..", file)), tex.EncodeToPNG());
                Object.DestroyImmediate(tex); Object.DestroyImmediate(rt);
                Debug.Log($"[DUNGEON] captured {file}");
            }
            var dc = dungeon.transform.position;
            Shot(dc + new Vector3(-16f, 17f, -17f), dc + new Vector3(0, 1, 0), "Preview_dungeon_hd.png");
            Shot(dc + new Vector3(-7f, 4.5f, -13f), dc + new Vector3(0, 1.2f, 2f), "Preview_dungeon_hd_close.png");
            if (cave != null)
                Shot(cave.transform.position + new Vector3(4.5f, 2.5f, 6f), cave.transform.position + new Vector3(0, 1.6f, 0), "Preview_cave_hd.png");
            Debug.Log("[DUNGEON] PlaceHD done");
        }
    }
}
