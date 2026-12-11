using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Morion.Combat;

namespace MorionEditor
{
    // Visual quality pass: painted ground, HD slime, closer camera, sun shadows, cave entrance cleanup.
    // Idempotent: safe to run again. Batch: -executeMethod MorionEditor.VisualUpgrade.Apply
    public static class VisualUpgrade
    {
        const string ScenePath = "Assets/Morion/Scenes/MorionPrototype.unity";
        const string GroundDir = "Assets/Morion/Art/Ground";
        const string SlimeFbx = "Assets/Morion/Art/Monsters/MorionSlime_HD_v1.fbx";
        const string SlimeTex = "Assets/Morion/Art/Monsters/MorionSlime_HD_v1_basecolor.jpg";
        const string SlimeMatPath = "Assets/Morion/Materials/SlimeHD.mat";
        const float SlimeHeight = 1.15f;
        const float SlimeYaw = 90f; // the Tripo mesh faces -X

        public static void Apply()
        {
            URPSetup.ConvertMaterials();
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Ground();
            Slimes();
            Cave();
            Dungeon();
            CameraAndLight();
            VisualPolish.Run();
            Facing();
            HeroineHair.Run();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[VISUAL] done");
        }

        static Texture2D Tex(string path, bool linear)
        {
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            if (imp == null) throw new System.Exception("[VISUAL] missing " + path);
            imp.wrapMode = TextureWrapMode.Repeat;
            imp.anisoLevel = 8;
            imp.sRGBTexture = !linear;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static void Ground()
        {
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(GroundDir + "/MorionGround.shader");
            var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Morion/Materials/Ground.mat");
            if (shader == null || mat == null) throw new System.Exception("[VISUAL] ground shader/material missing");
            mat.shader = shader;
            mat.SetTexture("_GrassTex", Tex(GroundDir + "/MorionGround_grass.png", false));
            mat.SetTexture("_DirtTex", Tex(GroundDir + "/MorionGround_dirt.png", false));
            mat.SetTexture("_NoiseTex", Tex(GroundDir + "/MorionGround_noise.png", true));
            EditorUtility.SetDirty(mat);
            // the paths are painted by the ground shader now; the flat strips would cover them
            int hidden = 0;
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (r.name == "Path" || r.name == "WestPath") { r.enabled = false; hidden++; }
            Debug.Log($"[VISUAL] ground painted, flat path strips hidden={hidden}");
        }

        static void Slimes()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SlimeFbx);
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(SlimeTex);
            if (prefab == null || tex == null) { Debug.LogWarning("[VISUAL] slime fbx/texture not imported yet; slimes skipped"); return; }
            var mat = AssetDatabase.LoadAssetAtPath<Material>(SlimeMatPath);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, SlimeMatPath);
            }
            mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Smoothness", 0.45f);
            // a little self-light keeps the jelly bright and readable in shade and at night
            mat.EnableKeyword("_EMISSION");
            mat.SetTexture("_EmissionMap", tex);
            mat.SetColor("_EmissionColor", new Color(0.12f, 0.12f, 0.12f));
            EditorUtility.SetDirty(mat);

            int count = 0;
            foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (ai.Data == null || ai.Data.Id != "slime") continue;
                var visual = ai.transform.Find("Visual");
                if (visual == null) throw new System.Exception("[VISUAL] slime without Visual: " + ai.name);
                for (int i = visual.childCount - 1; i >= 0; i--) Object.DestroyImmediate(visual.GetChild(i).gameObject);
                visual.localPosition = Vector3.zero;
                visual.localScale = Vector3.one;

                var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, visual);
                inst.name = "SlimeMesh";
                inst.transform.localRotation = Quaternion.Euler(0f, SlimeYaw, 0f) * inst.transform.localRotation;
                inst.transform.localScale *= SlimeHeight / Mathf.Max(0.01f, Measure(inst).size.y);
                var b = Measure(inst);
                var p = ai.transform.position;
                inst.transform.position += new Vector3(p.x - b.center.x, p.y - b.min.y, p.z - b.center.z);
                foreach (var r in inst.GetComponentsInChildren<Renderer>())
                    r.sharedMaterials = Enumerable.Repeat(mat, r.sharedMaterials.Length).ToArray();
                foreach (var c in inst.GetComponentsInChildren<Collider>()) c.enabled = false;

                var bounce = ai.GetComponent<MonsterBounce>();
                if (bounce == null) bounce = ai.gameObject.AddComponent<MonsterBounce>();
                bounce.Visual = visual;
                bounce.BounceHeight = 0.16f;
                bounce.Frequency = 5f;
                count++;
            }
            if (count == 0) throw new System.Exception("[VISUAL] no slimes found");
            Debug.Log($"[VISUAL] HD slimes={count}");
        }

        // The grey primitive arch survived on a duplicate CaveEntrance; hide its renderers everywhere (colliders stay).
        static void Cave()
        {
            int hidden = 0;
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var parent = r.transform.parent;
                if (parent == null || parent.name != "CaveEntrance") continue;
                if (r.name.StartsWith("Rock") || r.name.StartsWith("Sign")) { r.enabled = false; hidden++; }
            }
            Debug.Log($"[VISUAL] cave primitives hidden={hidden}");
        }

        // The dungeon was built on top of existing field props and the cave arch sat inside its corner:
        // move the arch to the gate, clear props out of the walls and give the floor real flagstones.
        static void Dungeon()
        {
            var dungeon = GameObject.Find("DungeonZone");
            var center = dungeon.transform.position;
            var gate = new Vector3(center.x, 0f, center.z - 11.6f);

            var arch = GameObject.Find("CaveHD");
            if (arch != null)
            {
                arch.transform.rotation = Quaternion.Euler(0f, 270f, 0f); // mouth toward the field
                var b = Measure(arch);
                arch.transform.position += new Vector3(gate.x - b.center.x, -b.min.y, gate.z - b.center.z);
            }
            // the arch is decoration: the old primitive colliders would block the gate
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (t.name == "CaveEntrance")
                {
                    t.position = gate;
                    foreach (var c in t.GetComponentsInChildren<Collider>(true)) c.enabled = false;
                }

            int cleared = 0;
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (!t.name.StartsWith("TreeHD_") && !t.name.StartsWith("RockHD_")) continue;
                var p = Measure(t.gameObject).center - center;
                bool inside = Mathf.Abs(p.x) < 12.5f && Mathf.Abs(p.z) < 12.5f;
                bool atGate = Mathf.Abs(p.x) < 5f && p.z < -9f && p.z > -18f;
                if (inside || atGate) { t.gameObject.SetActive(false); cleared++; }
            }

            const string matPath = "Assets/Morion/Materials/DungeonFloor.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, matPath);
            }
            mat.SetTexture("_BaseMap", Tex(GroundDir + "/MorionGround_flagstone.png", false));
            mat.SetTextureScale("_BaseMap", new Vector2(4f, 4f));
            mat.SetFloat("_Smoothness", 0.1f);
            EditorUtility.SetDirty(mat);
            var floor = dungeon.transform.Find("Floor");
            if (floor != null) floor.GetComponent<Renderer>().sharedMaterial = mat;
            var pedestal = dungeon.transform.Find("Pedestal");
            if (pedestal != null) pedestal.GetComponent<Renderer>().sharedMaterial = mat;
            Debug.Log($"[VISUAL] cave arch moved to gate, props cleared={cleared}, floor textured={floor != null}");
        }

        static void CameraAndLight()
        {
            var camGo = GameObject.Find("Main Camera");
            var cam = camGo.GetComponent<Camera>();
            cam.fieldOfView = 42f;
            var q = camGo.GetComponent<Morion.Camera.QuarterViewCamera>();
            q.Distance = 6f;
            q.PitchDegrees = 45f;
            q.Snap();

            var sun = GameObject.Find("Sun").GetComponent<Light>();
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.62f;

            var pipeline = AssetDatabase.LoadAssetAtPath<Object>("Assets/Morion/Settings/URP_Pipeline.asset");
            var so = new SerializedObject(pipeline);
            so.FindProperty("m_SoftShadowsSupported").boolValue = true;
            so.FindProperty("m_ShadowDistance").floatValue = 32f;
            so.FindProperty("m_MSAA").intValue = 4;
            so.ApplyModifiedPropertiesWithoutUndo();
            // distance haze so the field fades into the sky instead of ending in a hard line
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 16f;
            RenderSettings.fogEndDistance = 70f;
            RenderSettings.fogColor = new Color(0.74f, 0.85f, 0.93f);
            Debug.Log("[VISUAL] camera closer, soft sun shadows on");
        }

        // Tripo characters are authored facing -X, so without a quarter turn they walk and fight sideways.
        static void Facing()
        {
            var player = GameObject.Find("Player");
            var heroine = player.transform.Find("Visual/HeroineHD");
            heroine.localRotation = Quaternion.Euler(0f, 90f, 0f);
            PrefabUtility.RecordPrefabInstancePropertyModifications(heroine);

            int turned = 0;
            foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (ai.Data == null) continue;
                if (ai.Data.Id == "fox" || ai.Data.Id == "shroom")
                {
                    var visual = ai.transform.Find("Visual");
                    if (visual == null || visual.childCount == 0) continue;
                    var mesh = visual.GetChild(0);
                    var source = PrefabUtility.GetCorrespondingObjectFromSource(mesh.gameObject);
                    var rest = source != null ? source.transform.localRotation : Quaternion.identity;
                    mesh.localRotation = Quaternion.Euler(0f, 90f, 0f) * rest;
                    var b = VertexBounds(mesh.gameObject);
                    var root = ai.transform.position;
                    mesh.position += new Vector3(root.x - b.center.x, root.y - b.min.y, root.z - b.center.z);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(mesh);
                    turned++;
                }
                else if (ai.Data.Id == "slime_king")
                {
                    // the boss mesh is the root object itself, so the AI applies the turn when it aims.
                    // The imported model's own upright rotation has to be kept underneath.
                    var source = PrefabUtility.GetCorrespondingObjectFromSource(ai.gameObject);
                    var upright = source != null ? source.transform.localRotation : Quaternion.identity;
                    ai.ModelRotation = Quaternion.Euler(0f, 90f, 0f) * upright;
                    ai.transform.rotation = Quaternion.LookRotation(Vector3.back) * ai.ModelRotation; // greet from the south
                    var b = VertexBounds(ai.gameObject);
                    var pedestal = GameObject.Find("DungeonZone").transform.position + new Vector3(0f, 0f, 3f);
                    ai.transform.position += new Vector3(pedestal.x - b.center.x, 0.1f - b.min.y, pedestal.z - b.center.z);
                    // the cylinder pedestal's collider is really a big ball: flatten it to a floor disc without one
                    var disc = GameObject.Find("DungeonZone").transform.Find("Pedestal");
                    if (disc != null)
                    {
                        disc.localPosition = new Vector3(0f, 0.06f, 3f);
                        disc.localScale = new Vector3(5f, 0.03f, 5f);
                        disc.GetComponent<Collider>().enabled = false;
                    }
                    // The controller's values are in the model's local units (scaled ~3.7x and tipped upright), so
                    // the old "3m tall" capsule was really 11m, sunk in the floor, and shoved the boss into the air.
                    var cc = ai.GetComponent<CharacterController>();
                    float scale = ai.transform.lossyScale.x;
                    cc.center = ai.transform.InverseTransformPoint(ai.transform.position + Vector3.up * 1.55f);
                    cc.height = 3f / scale;
                    cc.radius = 1.2f / scale;
                    cc.stepOffset = 0.1f;
                    EditorUtility.SetDirty(cc);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(cc);
                    Debug.Log($"[VISUAL] boss upright={upright.eulerAngles} size={b.size} ccCenter={cc.center}");
                    EditorUtility.SetDirty(ai);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(ai);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(ai.transform);
                    turned++;
                }
            }
            Debug.Log($"[VISUAL] facing fixed: heroine + monsters={turned}");
        }

        // World bounds from the vertices of visible meshes: Renderer.bounds is stale right after a rotation in batch mode.
        static Bounds VertexBounds(GameObject go)
        {
            var b = new Bounds();
            bool first = true;
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
            {
                var r = mf.GetComponent<Renderer>();
                if (r == null || !r.enabled) continue;
                var m = mf.transform.localToWorldMatrix;
                foreach (var v in mf.sharedMesh.vertices)
                {
                    var p = m.MultiplyPoint3x4(v);
                    if (first) { b = new Bounds(p, Vector3.zero); first = false; }
                    else b.Encapsulate(p);
                }
            }
            if (first) throw new System.Exception("[VISUAL] no visible mesh in " + go.name);
            return b;
        }

        static Bounds Measure(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }
    }
}
