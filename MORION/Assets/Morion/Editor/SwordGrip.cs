using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MorionEditor
{
    // B-008: the sword FBX pivot is the mesh center, so the blade middle sat on the hand bone.
    // Moves the sword so its grip (between crossguard and pommel) sits on R_Hand.
    public static class SwordGrip
    {
        const string ScenePath = "Assets/Morion/Scenes/MorionPrototype.unity";
        const string HeroineFbx = "Assets/Morion/Art/Heroine/MorionHeroine_HD_v1.fbx";

        static Transform FindDeep(Transform t, string name)
        {
            if (t.name == name) return t;
            foreach (Transform c in t) { var r = FindDeep(c, name); if (r != null) return r; }
            return null;
        }

        // Grip point and blade direction in sword-mesh local space.
        static void Analyze(Mesh mesh, out Vector3 grip, out Vector3 bladeDir, out string info)
        {
            var v = mesh.vertices;
            var size = mesh.bounds.size;
            int axis = size.x >= size.y && size.x >= size.z ? 0 : (size.y >= size.z ? 1 : 2);
            float min = mesh.bounds.min[axis], max = mesh.bounds.max[axis];
            const int bins = 60;
            var width = new float[bins];
            foreach (var p in v)
            {
                int b = Mathf.Clamp((int)((p[axis] - min) / (max - min) * bins), 0, bins - 1);
                float w = 0;
                for (int k = 0; k < 3; k++) if (k != axis) w = Mathf.Max(w, Mathf.Abs(p[k] - mesh.bounds.center[k]));
                width[b] = Mathf.Max(width[b], w);
            }
            int guard = System.Array.IndexOf(width, width.Max());
            bool hiltAtMin = guard < bins / 2; // the hilt is the short side of the crossguard
            float guardPos = min + (guard + 0.5f) / bins * (max - min);
            float pommel = hiltAtMin ? min : max;
            grip = mesh.bounds.center;
            grip[axis] = Mathf.Lerp(guardPos, pommel, 0.4f); // just below the guard, where the fist goes
            bladeDir = Vector3.zero;
            bladeDir[axis] = hiltAtMin ? 1f : -1f;
            info = $"axis={axis} len={max - min:F3} guardBin={guard}/{bins} hiltAtMin={hiltAtMin}";
        }

        public static void Fix()
        {
            URPSetup.ConvertMaterials();
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var heroine = GameObject.Find("Player").transform.Find("Visual/HeroineHD");
            var hand = FindDeep(heroine, "R_Hand");
            var sword = hand.Find("EquipSwordHD");
            if (sword == null) throw new System.Exception("[SWORD] EquipSwordHD not under R_Hand");
            AlignGrip(sword, hand);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            Capture(heroine.gameObject, hand, sword.GetComponentInChildren<Renderer>(true));
        }

        // Keep orientation (eye-checked earlier); translate so the grip sits on the hand bone.
        public static void AlignGrip(Transform sword, Transform hand)
        {
            var mf = sword.GetComponentInChildren<MeshFilter>(true);
            Analyze(mf.sharedMesh, out var gripLocal, out _, out var info);
            Vector3 gripWorld = mf.transform.TransformPoint(gripLocal);
            float before = (gripWorld - hand.position).magnitude;
            sword.position += hand.position - gripWorld;
            gripWorld = mf.transform.TransformPoint(gripLocal);
            Debug.Log($"[SWORD] {info} grip->hand {before:F3}m -> {(gripWorld - hand.position).magnitude:F4}m localPos={sword.localPosition}");
            PrefabUtility.RecordPrefabInstancePropertyModifications(sword);
        }

        // Compare the R_Hand bone with the skinned vertices it drives (baked pose).
        public static void Diagnose()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var heroine = GameObject.Find("Player").transform.Find("Visual/HeroineHD");
            var smr = heroine.GetComponentInChildren<SkinnedMeshRenderer>(true);
            var clips = AssetDatabase.LoadAllAssetsAtPath(HeroineFbx).OfType<AnimationClip>().ToList();
            int handIdx = System.Array.FindIndex(smr.bones, b => b.name == "R_Hand");
            foreach (var (clipName, t) in new[] { ("idle", 0.1f), ("walk", 0.9f) })
            {
                clips.First(c => c.name == clipName).SampleAnimation(heroine.gameObject, t);
                var baked = new Mesh();
                smr.BakeMesh(baked, true);
                var bv = baked.vertices; var w = smr.sharedMesh.boneWeights;
                Vector3 sum = Vector3.zero; int n = 0;
                for (int i = 0; i < bv.Length; i++)
                    if (w[i].boneIndex0 == handIdx && w[i].weight0 > 0.5f) { sum += smr.transform.TransformPoint(bv[i]); n++; }
                var hand = smr.bones[handIdx];
                Vector3 c = n > 0 ? sum / n : Vector3.zero;
                Debug.Log($"[SWORD] diag {clipName}: handVerts={n} meshHand={c} bone={hand.position} gap={(c - hand.position).magnitude:F3}m bodyCenter={smr.bounds.center}");
                Object.DestroyImmediate(baked);
            }
        }

        public static void CaptureOnly()
        {
            URPSetup.ConvertMaterials();
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var heroine = GameObject.Find("Player").transform.Find("Visual/HeroineHD");
            var hand = FindDeep(heroine, "R_Hand");
            Capture(heroine.gameObject, hand, hand.Find("EquipSwordHD").GetComponentInChildren<Renderer>(true));
        }

        static void Capture(GameObject heroine, Transform hand, Renderer swordR)
        {
            var cam = GameObject.Find("Main Camera").GetComponent<Camera>();
            var clips = AssetDatabase.LoadAllAssetsAtPath(HeroineFbx).OfType<AnimationClip>().ToList();
            var body = heroine.GetComponentInChildren<SkinnedMeshRenderer>(true);
            foreach (var (clipName, t) in new[] { ("idle", 0.1f), ("walk", 0.9f), ("slash", 0.5f) })
            {
                clips.First(c => c.name == clipName).SampleAnimation(heroine, t);
                // Batchmode Render() does not re-skin after SampleAnimation; render a baked copy of the posed body instead.
                var baked = new Mesh();
                body.BakeMesh(baked, true);
                var proxy = new GameObject("PosedProxy");
                proxy.transform.SetPositionAndRotation(body.transform.position, body.transform.rotation);
                proxy.AddComponent<MeshFilter>().sharedMesh = baked;
                proxy.AddComponent<MeshRenderer>().sharedMaterials = body.sharedMaterials;
                body.enabled = false;
                var center = proxy.GetComponent<MeshRenderer>().bounds.center;
                // view from the sword-hand side so the grip is visible
                var side = (hand.position - center); side.y = 0;
                cam.transform.position = clipName == "walk"
                    ? center + Vector3.up * 2.2f + side.normalized * 0.3f   // top-down: shows the arm hidden behind hair
                    : center + side.normalized * 1.9f + Vector3.up * 0.5f;
                cam.transform.LookAt(center);
                var rt = new RenderTexture(960, 720, 24);
                cam.targetTexture = rt;
                for (int w = 0; w < 4; w++) cam.Render();
                var prev = RenderTexture.active; RenderTexture.active = rt;
                var tex = new Texture2D(960, 720, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 960, 720), 0, 0); tex.Apply();
                RenderTexture.active = prev; cam.targetTexture = null;
                File.WriteAllBytes(Path.GetFullPath(Path.Combine(Application.dataPath, "..", $"Preview_sword_{clipName}.png")), tex.EncodeToPNG());
                Object.DestroyImmediate(tex); Object.DestroyImmediate(rt);
                Object.DestroyImmediate(proxy); Object.DestroyImmediate(baked);
                body.enabled = true;
                float d = Vector3.Distance(swordR.bounds.ClosestPoint(hand.position), hand.position);
                Debug.Log($"[SWORD] {clipName}@{t} hand->swordBounds={d:F3}m");
            }
        }
    }
}
