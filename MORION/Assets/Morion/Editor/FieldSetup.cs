using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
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
            var extra = new[] { new Vector3(-12f, 0, 9f), new Vector3(13f, 0, -2f), new Vector3(-6f, 0, -14f), new Vector3(4f, 0, 15f) };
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
