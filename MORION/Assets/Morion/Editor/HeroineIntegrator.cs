using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MorionEditor
{
    public static class HeroineIntegrator
    {
        const string FbxPath = "Assets/Morion/Art/Heroine/MorionHeroine_HD_v1.fbx";
        const string ControllerPath = "Assets/Morion/Art/Heroine/HeroineAnimator.controller";
        const string ScenePath = "Assets/Morion/Scenes/MorionPrototype.unity";

        public static void Integrate()
        {
            // 1) Loop settings on imported clips
            var importer = AssetImporter.GetAtPath(FbxPath) as ModelImporter;
            if (importer != null)
            {
                var clips = importer.clipAnimations;
                for (int i = 0; i < clips.Length; i++)
                {
                    string n = clips[i].name.ToLowerInvariant();
                    if (n.Contains("idle") || n.Contains("walk") || n.Contains("run"))
                    {
                        clips[i].loopTime = true;
                        clips[i].wrapMode = WrapMode.Loop;
                    }
                }
                importer.clipAnimations = clips;
                importer.SaveAndReimport();
                Debug.Log("[HEROINE] clip loops updated");
            }

            var all = AssetDatabase.LoadAllAssetsAtPath(FbxPath);
            AnimationClip Find(string n) => all.OfType<AnimationClip>().FirstOrDefault(c => c.name == n);
            var heroPrefab = all.OfType<GameObject>().FirstOrDefault(g => g.name == "MorionHeroine_HD_v1");
            if (heroPrefab == null) { Debug.LogError("[HEROINE] root prefab not found"); return; }
            Debug.Log($"[HEROINE] clips idle={Find("idle") != null} walk={Find("walk") != null} run={Find("run") != null} slash={Find("slash") != null}");

            // 2) Animator controller
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (controller == null)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
                controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
                controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
                var sm = controller.layers[0].stateMachine;
                var idle = sm.AddState("Idle"); idle.motion = Find("idle");
                var walk = sm.AddState("Walk"); walk.motion = Find("walk");
                var run = sm.AddState("Run"); run.motion = Find("run");
                var slash = sm.AddState("Slash"); slash.motion = Find("slash");
                sm.defaultState = idle;

                void Trans(AnimatorState from, string param, float min, float max, AnimatorState to, bool exitTime = false)
                {
                    var t = from.AddTransition(to);
                    t.hasExitTime = exitTime;
                    if (param != null)
                    {
                        t.AddCondition(AnimatorConditionMode.Greater, min, param);
                        if (max > min) t.AddCondition(AnimatorConditionMode.Less, max, param);
                    }
                    return;
                }
                Trans(idle, "Speed", 0.1f, 1.4f, walk);
                Trans(walk, "Speed", 1.4f, 999f, run);
                Trans(run, "Speed", 0f, 1.4f, walk);
                Trans(walk, "Speed", 0f, 0.1f, idle);
                Trans(run, "Speed", 0f, 0.1f, idle);
                var atkIdle = idle.AddTransition(slash); atkIdle.hasExitTime = false;
                atkIdle.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
                var atkWalk = walk.AddTransition(slash); atkWalk.hasExitTime = false;
                atkWalk.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
                var atkRun = run.AddTransition(slash); atkRun.hasExitTime = false;
                atkRun.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
                var back = slash.AddTransition(idle); back.hasExitTime = true; back.exitTime = 0.85f;
                EditorUtility.SetDirty(controller);
                AssetDatabase.SaveAssets();
                Debug.Log("[HEROINE] animator controller created");
            }

            // 3) Scene integration
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var player = GameObject.Find("Player");
            var visual = player.transform.Find("Visual");
            if (player == null || visual == null) { Debug.LogError("[HEROINE] Player/Visual not found"); return; }

            foreach (var n in new[] { "Body", "Head", "Hair", "Cape" })
            {
                var t = visual.Find(n);
                if (t != null) t.gameObject.SetActive(false);
            }
            var socket = visual.Find("WeaponSocket_R");
            if (socket != null) socket.gameObject.SetActive(false);

            var existing = visual.Find("HeroineHD");
            if (existing != null) Object.DestroyImmediate(existing.gameObject);

            var inst = (GameObject)PrefabUtility.InstantiatePrefab(heroPrefab, visual);
            inst.name = "HeroineHD";
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.identity;

            // measure + scale to 1.65m height, feet at y=0
            Bounds Measure(GameObject go)
            {
                var b = new Bounds();
                bool first = true;
                foreach (var r in go.GetComponentsInChildren<Renderer>())
                {
                    if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds);
                }
                return b;
            }
            var b0 = Measure(inst);
            float targetH = 1.65f;
            float s = b0.size.y > 0.001f ? targetH / b0.size.y : 1f;
            inst.transform.localScale = Vector3.one * s;
            var b1 = Measure(inst);
            // Align mesh bounds (not root origin) to player position, feet at ground.
            Vector3 pPos = player.transform.position;
            Vector3 delta = new Vector3(pPos.x - b1.center.x, -b1.min.y, pPos.z - b1.center.z);
            inst.transform.position += delta;
            var b2 = Measure(inst);
            var bodyT = visual.Find("Body");
            Debug.Log($"[HEROINE] integrated scale={s:F3} boundsBeforeShift center={b1.center} minY={b1.min.y:F3} finalBounds center={b2.center} size={b2.size} minY={b2.min.y:F3} placeholderBodyActive={(bodyT != null && bodyT.gameObject.activeInHierarchy)} heroRootWorld={inst.transform.position}");

            var animator = inst.GetComponent<Animator>();
            if (animator == null) animator = inst.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            foreach (var smr in inst.GetComponentsInChildren<SkinnedMeshRenderer>())
                smr.updateWhenOffscreen = true;
            EditorUtility.SetDirty(inst);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();

            // 4) Close-up preview (not saved)
            try
            {
                var camGo = GameObject.Find("Main Camera");
                var cam = camGo.GetComponent<Camera>();
                var qcam = camGo.GetComponent<Morion.Camera.QuarterViewCamera>();
                float oldDist = qcam.Distance;
                float oldYaw = qcam.YawDegrees;
                Vector3 heroPos = b2.center; heroPos.y = b2.min.y;
                Debug.Log($"[HEROINE] preview heroBoundsCenter={b2.center} playerWorld={player.transform.position}");
                camGo.transform.position = heroPos + new Vector3(-1.6f, 1.7f, 3.2f);
                camGo.transform.LookAt(heroPos + Vector3.up * 1.0f);
                Debug.Log($"[HEROINE] preview camWorld={camGo.transform.position}");
                var rt = new RenderTexture(1280, 720, 24);
                cam.targetTexture = rt; cam.Render();
                var prev = RenderTexture.active; RenderTexture.active = rt;
                var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
                RenderTexture.active = prev; cam.targetTexture = null;
                string png = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Preview_heroine.png"));
                File.WriteAllBytes(png, tex.EncodeToPNG());
                Debug.Log($"[HEROINE] preview saved {png}");
                qcam.Distance = oldDist; qcam.YawDegrees = oldYaw; qcam.Snap();
                Object.DestroyImmediate(tex); Object.DestroyImmediate(rt);
            }
            catch (System.Exception e) { Debug.LogWarning($"[HEROINE] preview skipped: {e.Message}"); }

            Debug.Log("[HEROINE] integration done");
        }
    }
}
