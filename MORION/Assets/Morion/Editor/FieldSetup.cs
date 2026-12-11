using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using Morion.Data;

namespace MorionEditor
{
    // GOAL 5: field monster death/respawn data (and HD field props once their models exist).
    public static class FieldSetup
    {
        const string DataFolder = "Assets/Morion/Data";

        const string ScenePath = "Assets/Morion/Scenes/MorionPrototype.unity";

        // B-009: SceneBuilder parented each slime's Visual with world position kept, so the body was drawn
        // away from its controller/hitbox. Re-center every monster Visual on its root.
        public static void FixMonsterVisuals()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            int fixedCount = 0;
            foreach (var ai in Object.FindObjectsByType<Morion.Combat.MonsterAI>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var v = ai.transform.Find("Visual");
                if (v == null) continue;
                Debug.Log($"[FIELD] {ai.name}@{ai.transform.position} visual local={v.localPosition} rot={v.localEulerAngles}");
                if (v.localPosition.sqrMagnitude > 1e-4f || Quaternion.Angle(v.localRotation, Quaternion.identity) > 0.01f)
                {
                    v.localPosition = Vector3.zero; v.localRotation = Quaternion.identity;
                    EditorUtility.SetDirty(v); fixedCount++;
                }
            }
            foreach (var n in new[] { "Player", "Villager" })
            {
                var go = GameObject.Find(n);
                var v = go != null ? go.transform.Find("Visual") : null;
                if (v == null) continue;
                Debug.Log($"[FIELD] {n}@{go.transform.position} visual local={v.localPosition}");
                if (v.localPosition.sqrMagnitude > 1e-4f) { v.localPosition = Vector3.zero; EditorUtility.SetDirty(v); fixedCount++; }
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log($"[FIELD] visuals re-centered: {fixedCount}");
        }

        // Player/Visual was zeroed by FixMonsterVisuals without moving its children; the heroine, shield etc.
        // had been placed to cancel the old (0,-0.1,4) offset. Shift direct children by that offset so they keep
        // the world placement they were authored at (and no longer jump 4 m when the walk bob zeroes Visual).
        public static void FixPlayerVisualChildren()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var player = GameObject.Find("Player");
            var v = player.transform.Find("Visual");
            var heroine = v.Find("HeroineHD");
            if (v.localPosition.sqrMagnitude > 1e-4f) throw new System.Exception("[FIELD] run FixMonsterVisuals first");
            if (heroine == null || heroine.localPosition.z > -1f) { Debug.Log($"[FIELD] player children already compensated (heroine local={heroine?.localPosition})"); return; }
            var offset = new Vector3(0f, -0.1f, 4f);
            foreach (Transform c in v)
            {
                // only the HD parts were authored against the offset; the original placeholder parts were player-relative
                if (c.name != "HeroineHD" && c.name != "EquipShieldHD") continue;
                var before = c.localPosition;
                c.localPosition += offset;
                EditorUtility.SetDirty(c);
                Debug.Log($"[FIELD] Player/Visual/{c.name}: {before} -> {c.localPosition} world={c.position}");
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        // One-off repair: the first run of FixPlayerVisualChildren also shifted the placeholder parts.
        public static void RestorePlaceholderParts()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var v = GameObject.Find("Player").transform.Find("Visual");
            var offset = new Vector3(0f, -0.1f, 4f);
            foreach (var n in new[] { "Body", "Head", "Hair", "Cape", "WeaponSocket_R" })
            {
                var c = v.Find(n);
                if (c == null || c.localPosition.z < 3f) continue;
                c.localPosition -= offset;
                EditorUtility.SetDirty(c);
                Debug.Log($"[FIELD] restored {n} local={c.localPosition} active={c.gameObject.activeSelf}");
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        // Replace placeholder props named <prefix><n> under World with an HD model (same spot, seeded yaw/size
        // variation, simple collider), deactivating the placeholder. Extra spots add new instances.
        static int PlaceProps(string fbx, string prefix, float height, float colliderRadius, float colliderHeight, Vector3[] extra, int seed)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            if (prefab == null) throw new System.Exception($"[FIELD] missing {fbx}");
            var holderName = prefix + "HD";
            var old = GameObject.Find(holderName);
            if (old != null) Object.DestroyImmediate(old);
            var holder = new GameObject(holderName);
            var rng = new System.Random(seed);
            var spots = new System.Collections.Generic.List<Vector3>();
            var world = GameObject.Find("World");
            foreach (Transform c in world.transform)
                if (c.name.StartsWith(prefix) && int.TryParse(c.name.Substring(prefix.Length), out _))
                {
                    spots.Add(new Vector3(c.position.x, 0f, c.position.z));
                    c.gameObject.SetActive(false);
                }
            if (extra != null) spots.AddRange(extra);
            int i = 0;
            foreach (var p in spots)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, holder.transform);
                inst.name = $"{prefix}HD_{i++}";
                float yaw = (float)rng.NextDouble() * 360f;
                float h = height * (0.85f + 0.3f * (float)rng.NextDouble());
                inst.transform.rotation = Quaternion.Euler(0, yaw, 0) * inst.transform.localRotation;
                var b0 = Measure(inst);
                inst.transform.localScale *= h / Mathf.Max(0.01f, b0.size.y);
                var b1 = Measure(inst);
                inst.transform.position += new Vector3(p.x - b1.center.x, -b1.min.y, p.z - b1.center.z);
                var col = inst.AddComponent<CapsuleCollider>();
                float s = inst.transform.lossyScale.y;
                col.radius = colliderRadius / s; col.height = colliderHeight / s;
                col.center = inst.transform.InverseTransformPoint(new Vector3(p.x, colliderHeight * 0.5f, p.z));
                inst.isStatic = true;
            }
            Debug.Log($"[FIELD] {prefix}: {spots.Count} HD instances");
            return spots.Count;
        }

        // Exact world bounds from mesh vertices (Renderer.bounds can be stale right after a rotation/scale change).
        static Bounds MeasureMesh(GameObject go)
        {
            var b = new Bounds();
            bool first = true;
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
            {
                var m = mf.transform.localToWorldMatrix;
                foreach (var v in mf.sharedMesh.vertices)
                {
                    var p = m.MultiplyPoint3x4(v);
                    if (first) { b = new Bounds(p, Vector3.zero); first = false; }
                    else b.Encapsulate(p);
                }
            }
            return b;
        }

        static Bounds Measure(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        public static void PlaceTrees()
        {
            URPSetup.ConvertMaterials();
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var extra = new[]
            {
                new Vector3(-17f, 0, -4f), new Vector3(16f, 0, -9f), new Vector3(-16f, 0, 14f), new Vector3(15f, 0, 13f),
                new Vector3(-7f, 0, 17f), new Vector3(9f, 0, 18f), new Vector3(-18f, 0, -16f), new Vector3(18f, 0, 3f),
                new Vector3(-24f, 0, -11f), new Vector3(-29f, 0, 6f), new Vector3(-32f, 0, -4f), new Vector3(-22f, 0, 10f),
            };
            PlaceProps("Assets/Morion/Art/Village/MorionTree_HD_v1.fbx", "Tree", 4.6f, 0.45f, 3f, extra, 7);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            CaptureOverview("Preview_field_trees.png");
        }

        public static void PlaceRocks()
        {
            URPSetup.ConvertMaterials();
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var extra = new[] { new Vector3(-12f, 0, 9f), new Vector3(13f, 0, -2f), new Vector3(-6f, 0, -14f), new Vector3(4f, 0, 15f), new Vector3(-26f, 0, -12f), new Vector3(-30f, 0, 3f), new Vector3(-23f, 0, -6f) };
            PlaceProps("Assets/Morion/Art/Village/MorionRock_HD_v1.fbx", "Rock", 1.3f, 0.7f, 1.2f, extra, 11);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            CaptureOverview("Preview_field_rocks.png");
        }

        // HD treasure chest: the FBX is split into ChestBase/ChestLid (Blender split at the rim).
        // The lid mesh is re-parented under a new "Lid" pivot at the back rim hinge, so the existing
        // Interactable.Trigger rotation (-100 deg X) opens the HD lid exactly as it did the placeholder.
        public static void PlaceChest()
        {
            URPSetup.ConvertMaterials();
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var chest = GameObject.Find("TreasureChest");
            if (chest == null) throw new System.Exception("[FIELD] TreasureChest not found");
            // remove previous HD instance / placeholder parts (Interactable on the root stays)
            var prev = chest.transform.Find("MorionChest_HD_v1");
            if (prev != null) Object.DestroyImmediate(prev.gameObject);
            var oldLid = chest.transform.Find("Lid");
            if (oldLid != null) Object.DestroyImmediate(oldLid.gameObject);
            var oldBase = chest.transform.Find("Base");
            if (oldBase != null) Object.DestroyImmediate(oldBase.gameObject);

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Morion/Art/Chest/MorionChest_HD_v1.fbx");
            if (prefab == null) throw new System.Exception("[FIELD] missing MorionChest_HD_v1.fbx");
            chest.transform.rotation = Quaternion.identity;
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, chest.transform);
            inst.name = "MorionChest_HD_v1";
            const float targetHeight = 0.85f;
            const float rimFrac = 0.55f;
            var b0 = Measure(inst);
            inst.transform.localScale *= targetHeight / Mathf.Max(0.01f, b0.size.y);
            var b1 = Measure(inst);
            // ground + center on the chest origin, lock side facing +Z
            inst.transform.position += new Vector3(chest.transform.position.x - b1.center.x, chest.transform.position.y - b1.min.y, chest.transform.position.z - b1.center.z);

            Transform lidMesh = null;
            foreach (var t in inst.GetComponentsInChildren<Transform>())
                if (t.name.Contains("ChestLid")) lidMesh = t;
            if (lidMesh == null) throw new System.Exception("[FIELD] ChestLid mesh not found in HD chest prefab");
            var lb = Measure(lidMesh.gameObject);
            var rimY = chest.transform.position.y + targetHeight * rimFrac;
            var pivot = new GameObject("Lid");
            pivot.transform.SetParent(chest.transform, false);
            pivot.transform.position = new Vector3(b1.center.x, rimY, lb.min.z);
            lidMesh.SetParent(pivot.transform, true);
            pivot.transform.localRotation = Quaternion.identity;
            EditorUtility.SetDirty(pivot); EditorUtility.SetDirty(lidMesh);
            Debug.Log($"[FIELD] chest HD placed bounds={b1.size} hinge={pivot.transform.position} lidTris={lidMesh.GetComponentsInChildren<MeshFilter>().Length} renderers={lidMesh.GetComponentsInChildren<Renderer>().Length}");
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            CaptureOverview("Preview_chest.png");
            // close-up from the front (+Z) to verify the lock side and the lid seam
            var cam = GameObject.Find("Main Camera").GetComponent<Camera>();
            var cp = chest.transform.position;
            cam.transform.position = cp + new Vector3(1.6f, 1.5f, 2.8f); cam.transform.LookAt(cp + new Vector3(0f, 0.45f, 0f));
            var rt = new RenderTexture(1280, 720, 24);
            cam.targetTexture = rt;
            for (int w = 0; w < 4; w++) cam.Render();
            var prevRt = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
            RenderTexture.active = prevRt; cam.targetTexture = null;
            System.IO.File.WriteAllBytes(System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", "Preview_chest_close.png")), tex.EncodeToPNG());
            Object.DestroyImmediate(tex); Object.DestroyImmediate(rt);
            Debug.Log("[FIELD] captured Preview_chest_close.png");
        }

        // HD villager (이장): HD mesh under Villager/Visual, placeholder Body/Head deactivated,
        // normalized to 1.55 m, grounded on the NPC root, facing +Z (verified by close capture).
        public static void PlaceVillager()
        {
            URPSetup.ConvertMaterials();
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var villager = GameObject.Find("Villager");
            if (villager == null) throw new System.Exception("[FIELD] Villager not found");
            var visual = villager.transform.Find("Visual");
            if (visual == null) throw new System.Exception("[FIELD] Villager/Visual not found");
            visual.localPosition = Vector3.zero; visual.localRotation = Quaternion.identity;
            var prev = visual.Find("MorionVillager_HD_v1");
            if (prev != null) Object.DestroyImmediate(prev.gameObject);
            foreach (var n in new[] { "Body", "Head" })
            {
                var p = visual.Find(n);
                if (p != null && p.gameObject.activeSelf) { p.gameObject.SetActive(false); EditorUtility.SetDirty(p.gameObject); }
            }
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Morion/Art/Villager/MorionVillager_HD_v1.fbx");
            if (prefab == null) throw new System.Exception("[FIELD] missing MorionVillager_HD_v1.fbx");
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, visual);
            inst.name = "MorionVillager_HD_v1";
            inst.transform.localRotation = Quaternion.Euler(0f, 90f, 0f) * inst.transform.localRotation; // v2 model front is +X at yaw 180; yaw 90 faces +Z (keep FBX root conversion rotation)
            const float targetHeight = 1.55f;
            var b0 = MeasureMesh(inst);
            inst.transform.localScale *= targetHeight / Mathf.Max(0.01f, b0.size.y);
            var b1 = MeasureMesh(inst);
            inst.transform.position += new Vector3(villager.transform.position.x - b1.center.x, villager.transform.position.y - b1.min.y, villager.transform.position.z - b1.center.z);
            var b2 = MeasureMesh(inst);
            Debug.Log($"[FIELD] villager HD placed bounds(pre)={b1.size} bounds(post)={b2.size} center(post)={b2.center} root={villager.transform.position}");
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            var cam = GameObject.Find("Main Camera").GetComponent<Camera>();
            var cp = villager.transform.position;
            cam.transform.position = cp + new Vector3(1.5f, 1.4f, 2.6f); cam.transform.LookAt(cp + new Vector3(0f, 0.8f, 0f));
            var rt = new RenderTexture(1280, 720, 24);
            cam.targetTexture = rt;
            for (int w = 0; w < 4; w++) cam.Render();
            var prevRt = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
            RenderTexture.active = prevRt; cam.targetTexture = null;
            System.IO.File.WriteAllBytes(System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", "Preview_villager_close.png")), tex.EncodeToPNG());
            Object.DestroyImmediate(tex); Object.DestroyImmediate(rt);
            Debug.Log("[FIELD] captured Preview_villager_close.png");
        }

        // Merged scatter meshes (Blender scatter_merge.py): vertices already in field coords, one draw call.
        static void PlaceScatter(string fbx, string holderName, string preview)
        {
            URPSetup.ConvertMaterials();
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var old = GameObject.Find(holderName);
            if (old != null) Object.DestroyImmediate(old);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            if (prefab == null) throw new System.Exception($"[FIELD] missing {fbx}");
            var holder = new GameObject(holderName);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, holder.transform);
            inst.name = holderName + "_mesh";
            var b = MeasureMesh(inst);
            Debug.Log($"[FIELD] {holderName} bounds size={b.size} center={b.center} min={b.min}");
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            CaptureOverview(preview);
        }

        public static void PlaceGrass() => PlaceScatter("Assets/Morion/Art/Field/MorionGrassScatter_v1.fbx", "FieldGrassHD", "Preview_field_grass.png");

        public static void PlaceBushes() => PlaceScatter("Assets/Morion/Art/Field/MorionBushScatter_v1.fbx", "FieldBushHD", "Preview_field_bushes.png");

        public static void PlaceGrassWest() => PlaceScatter("Assets/Morion/Art/Field/MorionGrassWestScatter_v1.fbx", "FieldGrassWestHD", "Preview_field_grass_west.png");

        public static void PlaceBushesWest() => PlaceScatter("Assets/Morion/Art/Field/MorionBushWestScatter_v1.fbx", "FieldBushWestHD", "Preview_field_bushes_west.png");

        // West zone: E-W dirt path + fences, signpost at the junction, cloned monsters in the west field.
        public static void PlaceWestZone()
        {
            URPSetup.ConvertMaterials();
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var old = GameObject.Find("WestZone");
            if (old != null) Object.DestroyImmediate(old);
            var holder = new GameObject("WestZone");

            // dirt path strip (Plane is 10x10 units: scale 3.2 x 0.35 = 32x3.5 m)
            var pathMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Morion/Materials/Path.mat");
            var path = GameObject.CreatePrimitive(PrimitiveType.Plane);
            path.name = "WestPath";
            path.transform.SetParent(holder.transform);
            path.transform.localPosition = new Vector3(-17f, 0.02f, -2f);
            path.transform.localScale = new Vector3(3.2f, 1f, 0.35f);
            if (pathMat != null) path.GetComponent<Renderer>().sharedMaterial = pathMat;
            path.GetComponent<Collider>().enabled = false;

            // fences along both sides (yaw 90 so segment length runs E-W)
            var fencePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Morion/Art/Field/MorionFence_HD_v1.fbx");
            if (fencePrefab == null) throw new System.Exception("[FIELD] missing fence fbx");
            int fc = 0;
            for (float x = -31.5f; x <= -6.4f; x += 2.2f)
            {
                foreach (float z in new[] { -4.1f, 0.1f })
                {
                    var inst = (GameObject)PrefabUtility.InstantiatePrefab(fencePrefab, holder.transform);
                    inst.name = $"FenceW_{fc++}";
                    inst.transform.localRotation = Quaternion.Euler(0f, 90f, 0f) * inst.transform.localRotation;
                    var b0 = MeasureMesh(inst);
                    float len = Mathf.Max(b0.size.x, b0.size.z);
                    inst.transform.localScale *= 2.2f / Mathf.Max(0.01f, len);
                    var b1 = MeasureMesh(inst);
                    inst.transform.position += new Vector3(x - b1.center.x, -b1.min.y, z - b1.center.z);
                    var b2 = MeasureMesh(inst);
                    var box = inst.AddComponent<BoxCollider>();
                    var s = inst.transform.lossyScale;
                    box.size = new Vector3(b2.size.x / s.x, b2.size.y / s.y, b2.size.z / s.z);
                    box.center = inst.transform.InverseTransformPoint(b2.center);
                }
            }
            Debug.Log($"[FIELD] west fences={fc}");

            // signpost at the junction (southwest corner of the crossing)
            var signPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Morion/Art/Field/MorionSignpost_HD_v1.fbx");
            if (signPrefab == null) throw new System.Exception("[FIELD] missing signpost fbx");
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(signPrefab, holder.transform);
                inst.name = "WestSignpost";
                var b0 = MeasureMesh(inst);
                if (b0.size.y > 0.01f) inst.transform.localScale *= 1.9f / b0.size.y;
                var b1 = MeasureMesh(inst);
                var spot = new Vector3(-3.4f, 0f, -4.4f);
                inst.transform.position += new Vector3(spot.x - b1.center.x, -b1.min.y, spot.z - b1.center.z);
                var col = inst.AddComponent<BoxCollider>();
                var b2 = MeasureMesh(inst);
                var s2 = inst.transform.lossyScale;
                col.size = new Vector3(b2.size.x / s2.x, b2.size.y / s2.y, b2.size.z / s2.z);
                col.center = inst.transform.InverseTransformPoint(b2.center);
            }

            // monsters: clone existing field monsters into the west field
            Morion.Combat.MonsterAI FindMon(string id)
            {
                foreach (var ai in Object.FindObjectsByType<Morion.Combat.MonsterAI>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    if (ai.Data != null && ai.Data.Id == id) return ai;
                return null;
            }
            void CloneMon(string id, Vector3 pos, string name)
            {
                var src = FindMon(id);
                if (src == null) throw new System.Exception($"[FIELD] source monster {id} not found");
                var clone = Object.Instantiate(src.gameObject);
                clone.name = name;
                clone.transform.SetParent(holder.transform, false);
                clone.transform.position = pos;
                clone.SetActive(true);
                Debug.Log($"[FIELD] west monster {name} ({id}) at {pos}");
            }
            CloneMon("slime", new Vector3(-24f, 0.1f, 5f), "WestSlime1");
            CloneMon("slime", new Vector3(-29f, 0.1f, -7f), "WestSlime2");
            CloneMon("fox", new Vector3(-26f, 0.1f, 1.8f), "WestFox");
            CloneMon("shroom", new Vector3(-27f, 0.1f, 7f), "WestShroom");

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);

            var cam = GameObject.Find("Main Camera").GetComponent<Camera>();
            cam.transform.position = new Vector3(-17f, 13f, -16f);
            cam.transform.LookAt(new Vector3(-24f, 0f, -1f));
            var rt = new RenderTexture(1280, 720, 24);
            cam.targetTexture = rt;
            for (int i = 0; i < 4; i++) cam.Render();
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
            RenderTexture.active = prev; cam.targetTexture = null;
            System.IO.File.WriteAllBytes(System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", "Preview_westzone.png")), tex.EncodeToPNG());
            Object.DestroyImmediate(tex); Object.DestroyImmediate(rt);
            Debug.Log("[FIELD] captured Preview_westzone.png");
        }

        // Wooden fence segments along both sides of the central path (x=+-2.7), with a gap at the plaza.
        public static void PlaceFence()
        {
            URPSetup.ConvertMaterials();
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var old = GameObject.Find("FenceHD");
            if (old != null) Object.DestroyImmediate(old);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Morion/Art/Field/MorionFence_HD_v1.fbx");
            if (prefab == null) throw new System.Exception("[FIELD] missing MorionFence_HD_v1.fbx");
            var holder = new GameObject("FenceHD");
            const float segLen = 2.2f;
            const float yawDeg = 0f;
            int placed = 0;
            for (float z = -13.2f; z <= 13.3f; z += segLen)
            {
                if (Mathf.Abs(z) < 1.8f) continue;
                foreach (float x in new[] { -2.7f, 2.7f })
                {
                    var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, holder.transform);
                    inst.name = $"Fence_{placed}";
                    inst.transform.localRotation = Quaternion.Euler(0f, yawDeg, 0f) * inst.transform.localRotation;
                    var b0 = MeasureMesh(inst);
                    float len = Mathf.Max(b0.size.x, b0.size.z);
                    inst.transform.localScale *= segLen / Mathf.Max(0.01f, len);
                    var b1 = MeasureMesh(inst);
                    inst.transform.position += new Vector3(x - b1.center.x, -b1.min.y, z - b1.center.z);
                    var b2 = MeasureMesh(inst);
                    var box = inst.AddComponent<BoxCollider>();
                    var s = inst.transform.lossyScale;
                    box.size = new Vector3(b2.size.x / s.x, b2.size.y / s.y, b2.size.z / s.z);
                    box.center = inst.transform.InverseTransformPoint(b2.center);
                    placed++;
                }
            }
            Debug.Log($"[FIELD] fence segments={placed}");
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            var cam = GameObject.Find("Main Camera").GetComponent<Camera>();
            cam.transform.position = new Vector3(-1.5f, 2.0f, 5.5f); cam.transform.LookAt(new Vector3(2.7f, 0.6f, 2.5f));
            var rt = new RenderTexture(1280, 720, 24);
            cam.targetTexture = rt;
            for (int w = 0; w < 4; w++) cam.Render();
            var prevRt = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
            RenderTexture.active = prevRt; cam.targetTexture = null;
            System.IO.File.WriteAllBytes(System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", "Preview_fence_close.png")), tex.EncodeToPNG());
            Object.DestroyImmediate(tex); Object.DestroyImmediate(rt);
            Debug.Log("[FIELD] captured Preview_fence_close.png");
        }

        // Deepen ground/path colors for contrast (pale washed-out planes read as one cream sheet from the game camera).
        public static void FixGroundColors()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            foreach (var (matName, col) in new[]
            {
                ("Ground", new Color(0.30f, 0.58f, 0.28f)),
                ("Path", new Color(0.76f, 0.62f, 0.40f)),
            })
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>($"Assets/Morion/Materials/{matName}.mat");
                if (m == null) throw new System.Exception($"[FIELD] missing material {matName}");
                Debug.Log($"[FIELD] {matName} shader={m.shader.name} before color={m.color}");
                m.color = col;
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
                if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.05f);
                EditorUtility.SetDirty(m);
            }
            AssetDatabase.SaveAssets();
            // Unity's Plane primitive is 10x10 units: the authored Path scale (4,1,30) made a 40x300 m
            // sheet covering the whole field (that cream sheet WAS the path). Shrink to a real 4x30 m path.
            var pathGo = GameObject.Find("Path");
            if (pathGo != null)
            {
                pathGo.transform.localScale = new Vector3(0.4f, 1f, 3f);
                EditorUtility.SetDirty(pathGo.transform);
                Debug.Log($"[FIELD] Path scale fixed to {pathGo.transform.localScale} pos={pathGo.transform.position}");
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            CaptureOverview("Preview_field_ground.png");
        }

        // Shopkeeper 포포 behind the stall counter (counter faces -Z, keeper at +0.55 behind center, facing -Z).
        public static void PlaceShopkeeper()
        {
            URPSetup.ConvertMaterials();
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var root = GameObject.Find("ShopStall");
            if (root == null) throw new System.Exception("[FIELD] ShopStall not found");
            var prev = root.transform.Find("PopoHD");
            if (prev != null) Object.DestroyImmediate(prev.gameObject);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Morion/Art/Shop/MorionPopo_HD_v1.fbx");
            if (prefab == null) throw new System.Exception("[FIELD] missing MorionPopo_HD_v1.fbx");
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root.transform);
            inst.name = "PopoHD";
            inst.transform.localRotation = Quaternion.Euler(0f, 270f, 0f) * inst.transform.localRotation;
            const float targetHeight = 1.58f;
            var b0 = MeasureMesh(inst);
            inst.transform.localScale *= targetHeight / Mathf.Max(0.01f, b0.size.y);
            var spot = root.transform.position + new Vector3(0f, 0f, 0.85f);
            var b1 = MeasureMesh(inst);
            inst.transform.position += new Vector3(spot.x - b1.center.x, -b1.min.y, spot.z - b1.center.z);
            var b2 = MeasureMesh(inst);
            Debug.Log($"[FIELD] popo placed bounds={b2.size} center={b2.center} spot={spot}");
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            // capture-only: keep wandering monsters out of the frame (after save, so nothing persists)
            foreach (var ai in Object.FindObjectsByType<Morion.Combat.MonsterAI>(FindObjectsInactive.Include, FindObjectsSortMode.None)) ai.gameObject.SetActive(false);
            var cam = GameObject.Find("Main Camera").GetComponent<Camera>();
            var cp = b2.center;
            void Shot(Vector3 off, Vector3 lookOff, string file)
            {
                cam.transform.position = cp + off; cam.transform.LookAt(cp + lookOff);
                var rt = new RenderTexture(1280, 720, 24);
                cam.targetTexture = rt;
                for (int w = 0; w < 4; w++) cam.Render();
                var prevRt = RenderTexture.active; RenderTexture.active = rt;
                var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
                RenderTexture.active = prevRt; cam.targetTexture = null;
                System.IO.File.WriteAllBytes(System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", file)), tex.EncodeToPNG());
                Object.DestroyImmediate(tex); Object.DestroyImmediate(rt);
                Debug.Log($"[FIELD] captured {file}");
            }
            Shot(new Vector3(0f, 1.3f, -4.2f), new Vector3(0f, 0.15f, 0f), "Preview_popo_front.png");
            Shot(new Vector3(0f, 1.3f, 4.2f), new Vector3(0f, 0.15f, 0f), "Preview_popo_back.png");
            CaptureOverview("Preview_popo_overview.png");
        }

        // Performance audit: renderer/submesh counts (draw-call proxy) and triangle totals per top-level holder.
        public static void AuditPerf()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            int renderers = 0, drawCalls = 0;
            long totalTris = 0;
            var byHolder = new System.Collections.Generic.Dictionary<string, long>();
            string HolderOf(Transform t)
            {
                var cur = t;
                while (cur.parent != null) cur = cur.parent;
                return cur.name;
            }
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (!r.enabled) continue;
                renderers++;
                int subs = r.sharedMaterials != null ? r.sharedMaterials.Length : 1;
                drawCalls += Mathf.Max(1, subs);
                Mesh mesh = null;
                var mf2 = r.GetComponent<MeshFilter>();
                if (mf2 != null) mesh = mf2.sharedMesh;
                else if (r is SkinnedMeshRenderer smr) mesh = smr.sharedMesh;
                if (mesh == null) continue;
                long tris = 0;
                for (int i = 0; i < mesh.subMeshCount; i++) tris += mesh.GetIndexCount(i) / 3;
                totalTris += tris;
                var h = HolderOf(r.transform);
                byHolder[h] = byHolder.TryGetValue(h, out var v) ? v + tris : tris;
            }
            Debug.Log($"[PERF] renderers={renderers} drawCallProxy={drawCalls} totalTris={totalTris}");
            foreach (var kv in byHolder.OrderByDescending(k => k.Value).Take(12))
                Debug.Log($"[PERF] {kv.Key}: {kv.Value} tris");
            var top = new System.Collections.Generic.List<(string, long)>();
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (!r.enabled) continue;
                Mesh mesh = null;
                var mf3 = r.GetComponent<MeshFilter>();
                if (mf3 != null) mesh = mf3.sharedMesh;
                else if (r is SkinnedMeshRenderer smr2) mesh = smr2.sharedMesh;
                if (mesh == null) continue;
                long tris = 0;
                for (int i = 0; i < mesh.subMeshCount; i++) tris += mesh.GetIndexCount(i) / 3;
                var path = r.name;
                var pp = r.transform.parent;
                while (pp != null) { path = pp.name + "/" + path; pp = pp.parent; }
                top.Add((path, tris));
            }
            foreach (var kv in top.OrderByDescending(k => k.Item2).Take(10))
                Debug.Log($"[PERF-TOP] {kv.Item2} tris {kv.Item1}");
        }

        // Pause menu visual check: open it in editor, render HUD via ScreenSpaceCamera like ShopSetup captures.
        public static void CapturePause()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var pm = Morion.PauseMenu.Ensure();
            pm.Open();
            var canvas = GameObject.Find("HUDCanvas").GetComponent<Canvas>();
            var cam = GameObject.Find("Main Camera").GetComponent<Camera>();
            canvas.renderMode = UnityEngine.RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = cam.nearClipPlane + 0.02f;
            var rt = new RenderTexture(1280, 720, 24);
            cam.targetTexture = rt;
            cam.Render(); cam.Render();
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
            RenderTexture.active = prev; cam.targetTexture = null;
            System.IO.File.WriteAllBytes(System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", "Preview_pause.png")), tex.EncodeToPNG());
            Object.DestroyImmediate(tex); Object.DestroyImmediate(rt);
            pm.Close();
            // discard editor-time pause state (scene file untouched: no save)
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Debug.Log("[FIELD] captured Preview_pause.png");
        }

        // WebGL build verification (GOAL 8): success + output presence is the criterion (browser run is out of scope).
        public static void BuildWebGL()
        {
            URPSetup.ConvertMaterials();
            var outPath = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", "BuildsWebGL"));
            var opts = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Morion/Scenes/MorionPrototype.unity" },
                locationPathName = outPath,
                targetGroup = UnityEditor.BuildTargetGroup.WebGL,
                target = UnityEditor.BuildTarget.WebGL,
                options = UnityEditor.BuildOptions.None
            };
            var report = UnityEditor.BuildPipeline.BuildPlayer(opts);
            Debug.Log($"[BUILD-WEBGL] result={report.summary.result} size={report.summary.totalSize} errors={report.summary.totalErrors} out={outPath}");
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
                throw new System.Exception("WebGL build failed: " + report.summary.result);
        }

        // Minimap: top-down ortho camera (north-up) -> 256px RT asset -> HUD RawImage top-right.
        public static void AddMinimap()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            const string rtPath = "Assets/Morion/Art/MinimapRT.renderTexture";
            var rt = AssetDatabase.LoadAssetAtPath<RenderTexture>(rtPath);
            if (rt == null)
            {
                rt = new RenderTexture(256, 256, 16);
                rt.name = "MinimapRT";
                AssetDatabase.CreateAsset(rt, rtPath);
            }

            var oldCam = GameObject.Find("MinimapCam");
            if (oldCam != null) Object.DestroyImmediate(oldCam);
            var camGo = new GameObject("MinimapCam");
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 14f;
            cam.nearClipPlane = 1f;
            cam.farClipPlane = 120f;
            cam.backgroundColor = new Color(0.55f, 0.75f, 0.65f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.targetTexture = rt;
            camGo.AddComponent<Morion.Systems.MinimapRig>();
            var player = GameObject.Find("Player");
            camGo.transform.position = new Vector3(player.transform.position.x, 40f, player.transform.position.z);
            camGo.transform.rotation = Quaternion.LookRotation(Vector3.down, new Vector3(0f, 0f, -1f));

            var canvas = GameObject.Find("HUDCanvas");
            if (canvas == null) throw new System.Exception("[FIELD] HUDCanvas not found");
            // remove every previous frame (older runs looked for "Minimap" and left frames stacked)
            for (int i = canvas.transform.childCount - 1; i >= 0; i--)
            {
                var ch = canvas.transform.GetChild(i);
                if (ch.name == "Minimap" || ch.name == "MinimapFrame") Object.DestroyImmediate(ch.gameObject);
            }
            var frame = new GameObject("MinimapFrame", typeof(RectTransform), typeof(Image));
            frame.transform.SetParent(canvas.transform, false);
            var fr = (RectTransform)frame.transform;
            fr.anchorMin = fr.anchorMax = new Vector2(1f, 1f);
            fr.sizeDelta = new Vector2(152f, 152f);
            fr.anchoredPosition = new Vector2(-84f, -84f);
            frame.GetComponent<Image>().color = new Color(0.08f, 0.08f, 0.1f, 0.85f);

            var mapGo = new GameObject("Minimap", typeof(RectTransform), typeof(RawImage));
            mapGo.transform.SetParent(frame.transform, false);
            var mr = (RectTransform)mapGo.transform;
            mr.anchorMin = Vector2.zero; mr.anchorMax = Vector2.one;
            mr.offsetMin = new Vector2(4f, 4f); mr.offsetMax = new Vector2(-4f, -4f);
            mr.localScale = new Vector3(-1f, 1f, 1f); // top-down cam (up=-Z) mirrors E-W; flip for north-up/east-right
            mapGo.GetComponent<RawImage>().texture = rt;

            var arrowGo = new GameObject("PlayerArrow", typeof(RectTransform), typeof(RawImage));
            arrowGo.transform.SetParent(frame.transform, false);
            var ar = (RectTransform)arrowGo.transform;
            ar.anchorMin = ar.anchorMax = new Vector2(0.5f, 0.5f);
            ar.sizeDelta = new Vector2(30f, 30f);
            ar.anchoredPosition = Vector2.zero;
            var arrowImg = arrowGo.GetComponent<RawImage>();
            arrowImg.color = new Color(1f, 0.3f, 0.2f, 1f);
            arrowImg.raycastTarget = false;
            const string arrowTexPath = "Assets/Morion/Art/MinimapArrow.asset";
            var arrowTex = AssetDatabase.LoadAssetAtPath<Texture2D>(arrowTexPath);
            if (arrowTex == null)
            {
                arrowTex = Morion.Systems.MinimapRig.MakeArrowTexture();
                AssetDatabase.CreateAsset(arrowTex, arrowTexPath);
            }
            arrowImg.texture = arrowTex;

            const string dotPath = "Assets/Morion/Art/MinimapDot.asset";
            var dotTex = AssetDatabase.LoadAssetAtPath<Texture2D>(dotPath);
            if (dotTex == null)
            {
                dotTex = Morion.Systems.MinimapRig.MakeDotTexture();
                AssetDatabase.CreateAsset(dotTex, dotPath);
            }
            void Marker(string name, Color col)
            {
                var oldM = frame.transform.Find(name);
                if (oldM != null) Object.DestroyImmediate(oldM.gameObject);
                var mgo = new GameObject(name, typeof(RectTransform), typeof(RawImage));
                mgo.transform.SetParent(frame.transform, false);
                var mr2 = (RectTransform)mgo.transform;
                mr2.anchorMin = mr2.anchorMax = new Vector2(0.5f, 0.5f);
                mr2.sizeDelta = new Vector2(18f, 18f);
                mr2.anchoredPosition = Vector2.zero;
                var img = mgo.GetComponent<RawImage>();
                img.texture = dotTex;
                img.color = col;
                img.raycastTarget = false;
            }
            Marker("MarkerQuest", new Color(1f, 0.8f, 0.15f, 1f));
            Marker("MarkerShop", new Color(0.35f, 0.75f, 1f, 1f));
            Marker("MarkerDungeon", new Color(0.9f, 0.35f, 0.9f, 1f));

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();

            // HUD capture with minimap visible (ScreenSpaceCamera trick, like pause capture)
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceCamera;
            var mainCam = GameObject.Find("Main Camera").GetComponent<Camera>();
            var hudCanvas = canvas.GetComponent<Canvas>();
            hudCanvas.worldCamera = mainCam;
            hudCanvas.planeDistance = mainCam.nearClipPlane + 0.02f;
            for (int w = 0; w < 4; w++) cam.Render(); // URP first-frame warmup (see URPSetup)
            var rt2 = new RenderTexture(1280, 720, 24);
            mainCam.targetTexture = rt2;
            mainCam.Render(); mainCam.Render();
            var prev = RenderTexture.active; RenderTexture.active = rt2;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
            RenderTexture.active = prev; mainCam.targetTexture = null;
            System.IO.File.WriteAllBytes(System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", "Preview_minimap_hud.png")), tex.EncodeToPNG());
            Object.DestroyImmediate(tex); Object.DestroyImmediate(rt2);
            // RT close-up
            var tex2 = new Texture2D(256, 256, TextureFormat.RGB24, false);
            prev = RenderTexture.active; RenderTexture.active = rt;
            tex2.ReadPixels(new Rect(0, 0, 256, 256), 0, 0); tex2.Apply();
            RenderTexture.active = prev;
            System.IO.File.WriteAllBytes(System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", "Preview_minimap.png")), tex2.EncodeToPNG());
            Object.DestroyImmediate(tex2);
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single); // discard capture-time canvas mode change
            Debug.Log("[FIELD] minimap added + Preview_minimap_hud.png / Preview_minimap.png captured");
        }

        // Attach DayNightCycle to the Sun, save, then capture noon/dusk/night (in-memory only, scene reloaded after).
        public static void AddDayNight()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var sun = GameObject.Find("Sun");
            if (sun == null) throw new System.Exception("[FIELD] Sun not found");
            var old = sun.GetComponent<Morion.Systems.DayNightCycle>();
            if (old == null) sun.AddComponent<Morion.Systems.DayNightCycle>();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);

            var cycle = sun.GetComponent<Morion.Systems.DayNightCycle>();
            var cam = GameObject.Find("Main Camera").GetComponent<Camera>();
            var dungeon = GameObject.Find("DungeonZone");
            void Shot(float t01, Vector3 from, Vector3 look, string file)
            {
                cycle.Apply(t01);
                cam.transform.position = from; cam.transform.LookAt(look);
                // push torch boost without runtime flicker
                var rt = new RenderTexture(1280, 720, 24);
                cam.targetTexture = rt;
                for (int w = 0; w < 4; w++) cam.Render();
                var prev = RenderTexture.active; RenderTexture.active = rt;
                var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
                RenderTexture.active = prev; cam.targetTexture = null;
                System.IO.File.WriteAllBytes(System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", file)), tex.EncodeToPNG());
                Object.DestroyImmediate(tex); Object.DestroyImmediate(rt);
                Debug.Log($"[FIELD] captured {file} t={t01}");
            }
            Shot(0.25f, new Vector3(-4f, 15f, -24f), new Vector3(0f, 0f, -2f), "Preview_daynight_noon.png");
            Shot(0.47f, new Vector3(-4f, 15f, -24f), new Vector3(0f, 0f, -2f), "Preview_daynight_dusk.png");
            var dc = dungeon.transform.position;
            Shot(0.78f, dc + new Vector3(-16f, 17f, -17f), dc + new Vector3(0, 1, 0), "Preview_daynight_night.png");
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single); // discard capture-time sun changes
            Debug.Log("[FIELD] day/night added + captures done");
        }

        // Global post volume: gentle bloom (torches/loot glow) + slight vignette. Profile asset persists in project.
        public static void AddPostVolume()
        {
            const string profilePath = "Assets/Morion/Art/PostProfile.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
            bool hasBloom = profile != null && profile.TryGet(out Bloom _);
            if (profile == null || !hasBloom)
            {
                // Components must be added BEFORE CreateAsset or they serialize as null sub-asset refs.
                if (profile == null) profile = ScriptableObject.CreateInstance<VolumeProfile>();
                else profile.components.Clear();
                var newBloom = profile.Add<Bloom>();
                newBloom.active = true;
                newBloom.threshold.overrideState = true; newBloom.threshold.value = 1.05f;
                newBloom.intensity.overrideState = true; newBloom.intensity.value = 0.55f;
                newBloom.scatter.overrideState = true; newBloom.scatter.value = 0.6f;
                var newVig = profile.Add<Vignette>();
                newVig.active = true;
                newVig.intensity.overrideState = true; newVig.intensity.value = 0.22f;
                AssetDatabase.AddObjectToAsset(newBloom, profile);
                AssetDatabase.AddObjectToAsset(newVig, profile);
                if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath) == null)
                    AssetDatabase.CreateAsset(profile, profilePath);
                EditorUtility.SetDirty(profile);
                AssetDatabase.SaveAssets();
                profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
                Debug.Log($"[FIELD] post profile rebuilt, reload TryGetBloom={profile.TryGet(out Bloom _)} components={profile.components.Count}");
            }
            if (!profile.TryGet(out Bloom bloom)) bloom = profile.Add<Bloom>();
            bloom.active = true;
            bloom.threshold.overrideState = true; bloom.threshold.value = 1.05f;
            bloom.intensity.overrideState = true; bloom.intensity.value = 0.55f;
            bloom.scatter.overrideState = true; bloom.scatter.value = 0.6f;
            if (!profile.TryGet(out Vignette vig)) vig = profile.Add<Vignette>();
            vig.active = true;
            vig.intensity.overrideState = true; vig.intensity.value = 0.22f;
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var old = GameObject.Find("PostVolume");
            if (old != null) Object.DestroyImmediate(old);
            var go = new GameObject("PostVolume");
            var vol = go.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = profile;
            EditorUtility.SetDirty(vol);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[FIELD] post volume added (bloom+vignette)");
        }

        // Potion item assets + monster potion drops (consumables are intercepted in GameLoop.GiveItem).
        public static void AddPotions()
        {
            void MakePotion(string id, string display, Rarity rarity, int sell, Color tint, string desc)
            {
                string path = $"Assets/Morion/Resources/MorionItems/{id}.asset";
                if (AssetDatabase.LoadAssetAtPath<ItemData>(path) != null) return;
                var it = ScriptableObject.CreateInstance<ItemData>();
                it.Id = id;
                it.DisplayName = display;
                it.Description = desc;
                it.Slot = ItemSlot.Accessory; // dummy slot; consumables never enter the bag
                it.Rarity = rarity;
                it.RequiredLevel = 1;
                it.SellPrice = sell;
                it.Tint = tint;
                AssetDatabase.CreateAsset(it, path);
                Debug.Log($"[FIELD] potion item {id} created");
            }
            MakePotion("potion_red", "빨간 포션", Rarity.Common, 15, new Color(0.9f, 0.25f, 0.2f), "체력 40% 회복 (R 키)");
            MakePotion("potion_blue", "파란 포션", Rarity.Fine, 25, new Color(0.3f, 0.5f, 0.95f), "마나 40% 회복 (F 키)");

            void AddLoot(string file, params (string id, float chance)[] entries)
            {
                var m = AssetDatabase.LoadAssetAtPath<MonsterData>($"Assets/Morion/Data/{file}.asset");
                if (m == null) throw new System.Exception($"[FIELD] missing monster data {file}");
                var list = m.Loot != null ? new System.Collections.Generic.List<LootEntry>(m.Loot) : new System.Collections.Generic.List<LootEntry>();
                foreach (var (id, chance) in entries)
                {
                    if (list.Exists(e => e.ItemId == id)) continue;
                    list.Add(new LootEntry { ItemId = id, Chance = chance, QualityMin = 50, QualityMax = 50 });
                }
                m.Loot = list.ToArray();
                EditorUtility.SetDirty(m);
                Debug.Log($"[FIELD] {file} loot entries={m.Loot.Length}");
            }
            AddLoot("Slime", ("potion_red", 0.08f));
            AddLoot("Fox", ("potion_red", 0.10f));
            AddLoot("Shroom", ("potion_red", 0.08f), ("potion_blue", 0.04f));
            AddLoot("BossSlimeKing", ("potion_red", 0.15f), ("potion_blue", 0.25f));
            AssetDatabase.SaveAssets();
        }

        // Rain visual check in edit mode: temp WeatherSystem, simulate particles, render village overview.
        public static void CaptureWeather()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var go = new GameObject("WeatherCapture");
            var w = go.AddComponent<Morion.Systems.WeatherSystem>();
            w.ForceState(Morion.Systems.WeatherSystem.WeatherState.Rain);
            var player = GameObject.Find("Player");
            if (w.RainParticles != null)
            {
                w.RainParticles.transform.position = player.transform.position + new Vector3(0f, 13f, 0f);
                w.RainParticles.Simulate(1.6f, true, true);
            }
            var cam = GameObject.Find("Main Camera").GetComponent<Camera>();
            cam.transform.position = new Vector3(-4f, 15f, -24f);
            cam.transform.LookAt(new Vector3(0f, 0f, -2f));
            var rt = new RenderTexture(1280, 720, 24);
            cam.targetTexture = rt;
            for (int i = 0; i < 4; i++) cam.Render();
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
            RenderTexture.active = prev; cam.targetTexture = null;
            System.IO.File.WriteAllBytes(System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", "Preview_weather_rain.png")), tex.EncodeToPNG());
            Object.DestroyImmediate(tex); Object.DestroyImmediate(rt);
            Object.DestroyImmediate(go);
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single); // discard temp objects
            Debug.Log("[FIELD] captured Preview_weather_rain.png");
        }

        public static void CaptureOverview(string file)
        {
            var cam = GameObject.Find("Main Camera").GetComponent<Camera>();
            foreach (var (pos, look, suffix) in new[]
            {
                (new Vector3(-4f, 15f, -24f), new Vector3(0f, 0f, -2f), ""),
                (new Vector3(2f, 4.5f, -11f), new Vector3(0f, 1.2f, -3f), "_ground"),
            })
            {
                cam.transform.position = pos; cam.transform.LookAt(look);
                var rt = new RenderTexture(1280, 720, 24);
                cam.targetTexture = rt;
                for (int w = 0; w < 4; w++) cam.Render();
                var prev = RenderTexture.active; RenderTexture.active = rt;
                var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
                RenderTexture.active = prev; cam.targetTexture = null;
                var name = System.IO.Path.GetFileNameWithoutExtension(file) + suffix + ".png";
                System.IO.File.WriteAllBytes(System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", name)), tex.EncodeToPNG());
                Object.DestroyImmediate(tex); Object.DestroyImmediate(rt);
            }
            Debug.Log($"[FIELD] captured {file}");
        }

        // B-009 (fox/shroom): their HD models under Visual carry a compensating xz offset from the old parenting.
        // At runtime MonsterBounce zeroes Visual, so the models were drawn ~10 m from their controllers.
        public static void FixMonsterChildren()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            foreach (var ai in Object.FindObjectsByType<Morion.Combat.MonsterAI>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var v = ai.transform.Find("Visual");
                if (v == null) continue;
                foreach (Transform c in v)
                {
                    var lp = c.localPosition;
                    if (new Vector2(lp.x, lp.z).magnitude < 1.5f) continue;
                    // keep the model's own bounds centered on the controller
                    c.localPosition = new Vector3(0f, lp.y, 0f);
                    var rs = c.GetComponentsInChildren<Renderer>();
                    if (rs.Length > 0)
                    {
                        var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                        var d = ai.transform.position - b.center; d.y = 0f;
                        c.position += d;
                    }
                    EditorUtility.SetDirty(c);
                    Debug.Log($"[FIELD] {ai.name}/{c.name}: local {lp} -> {c.localPosition}");
                }
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        public static void MonsterData()
        {
            foreach (var (asset, respawn, puff) in new[]
            {
                ("Slime", 25f, new Color(0.55f, 1f, 0.55f)),
                ("Fox", 30f, new Color(1f, 0.72f, 0.4f)),
                ("Shroom", 30f, new Color(1f, 0.45f, 0.45f)),
                ("BossSlimeKing", 0f, new Color(1f, 0.85f, 0.35f)),
            })
            {
                var m = AssetDatabase.LoadAssetAtPath<MonsterData>($"{DataFolder}/{asset}.asset");
                if (m == null) throw new System.Exception($"[FIELD] missing {asset}");
                m.RespawnSeconds = respawn; m.DeathPuffColor = puff;
                EditorUtility.SetDirty(m);
                Debug.Log($"[FIELD] {m.Id}: respawn={respawn}s puff={puff}");
            }
            AssetDatabase.SaveAssets();
        }
    }
}
