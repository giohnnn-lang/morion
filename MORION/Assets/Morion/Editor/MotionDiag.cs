using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MorionEditor
{
    // GOAL 14 motion diagnosis: measure heroine walk/run stride (root curves + foot excursion)
    // so state playback speed can be matched to actual CharacterController move speed (no foot slide).
    public static class MotionDiag
    {
        const string ScenePath = "Assets/Morion/Scenes/MorionPrototype.unity";
        const string ControllerPath = "Assets/Morion/Art/Heroine/HeroineAnimator.controller";

        public static void Run()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var hero = GameObject.Find("Player/Visual/HeroineHD");
            _ = scene;
            if (hero == null) { Debug.LogError("[MDIAG] HeroineHD not found"); return; }
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            AnimationClip StateClip(string n)
            {
                if (n == "WalkOrig")
                {
                    var c = controller.animationClips.FirstOrDefault(x => x.name == "walk");
                    if (c != null) return c;
                    foreach (var a in AssetDatabase.LoadAllAssetsAtPath("Assets/Morion/Art/Heroine/MorionHeroine_HD_v1.fbx").OfType<AnimationClip>())
                        if (a.name == "walk") return a;
                    return null;
                }
                foreach (var s in controller.layers[0].stateMachine.states)
                    if (s.state.name == n) return s.state.motion as AnimationClip;
                return null;
            }

            // Binding paths + leg bone names (path mismatch would explain static legs)
            {
                foreach (var stateName in new[] { "Walk", "Run" })
                {
                    var clip = StateClip(stateName);
                    if (clip == null) continue;
                    var paths = AnimationUtility.GetCurveBindings(clip).Select(b => b.path).Distinct().Take(14);
                    Debug.Log($"[MDIAG] {stateName} binding paths sample: {string.Join(" | ", paths)}");
                }
                var legbones = new List<string>();
                foreach (var t in hero.GetComponentsInChildren<Transform>(true))
                {
                    string n = t.name.ToLowerInvariant();
                    if (n.Contains("hip") || n.Contains("thigh") || n.Contains("shin") || n.Contains("knee") || n.Contains("leg")) legbones.Add(t.name);
                }
                Debug.Log($"[MDIAG] leg-ish bones: {string.Join(", ", legbones.Take(24))}");
            }

            // Foot-like bones
            var feet = new List<Transform>();
            foreach (var t in hero.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name.ToLowerInvariant();
                if (n.Contains("foot") || n.Contains("toe") || n.Contains("ankle")) feet.Add(t);
            }
            Debug.Log($"[MDIAG] foot bones: {string.Join(", ", feet.Select(f => f.name))}");
            Debug.Log($"[MDIAG] hero scale={hero.transform.lossyScale} rot={hero.transform.eulerAngles}");

            foreach (var stateName in new[] { "Walk", "Run", "WalkOrig", "Idle" })
            {
                var clip = StateClip(stateName);
                if (clip == null) { Debug.Log($"[MDIAG] {stateName}: no clip"); continue; }
                // Root-motion curves (path "" = root)
                var rootInfo = new List<string>();
                foreach (var b in AnimationUtility.GetCurveBindings(clip))
                {
                    if (b.path != "" || !b.propertyName.StartsWith("m_LocalPosition")) continue;
                    var curve = AnimationUtility.GetEditorCurve(clip, b);
                    rootInfo.Add($"{b.propertyName}: {curve.Evaluate(0f):F3}->{curve.Evaluate(clip.length):F3}");
                }
                Debug.Log($"[MDIAG] {stateName} clip='{clip.name}' len={clip.length:F3}s rate={clip.frameRate:F0} root=[{string.Join("; ", rootInfo)}]");

                if (stateName != "Idle" && feet.Count > 0)
                {
                    const int N = 48;
                    var tracks = feet.ToDictionary(f => f, f => new List<Vector3>());
                    for (int i = 0; i < N; i++)
                    {
                        float t = clip.length * i / N;
                        clip.SampleAnimation(hero, t);
                        foreach (var f in feet) tracks[f].Add(hero.transform.InverseTransformPoint(f.position));
                    }
                    foreach (var f in feet)
                    {
                        var pts = tracks[f];
                        float zMin = pts.Min(p => p.z), zMax = pts.Max(p => p.z);
                        float xMin = pts.Min(p => p.x), xMax = pts.Max(p => p.x);
                        float yMin = pts.Min(p => p.y), yMax = pts.Max(p => p.y);
                        float excursion = Mathf.Max(zMax - zMin, xMax - xMin);
                        float footSpeed = excursion / (clip.length * 0.5f);
                        // Stance analysis on the forward axis (local X): samples with foot near ground.
                        float yThresh = yMin + 0.30f * (yMax - yMin);
                        var stance = pts.Where(p => p.y <= yThresh).ToList();
                        float stanceFrac = stance.Count / (float)pts.Count;
                        float stanceSpeed = 0f;
                        if (stance.Count >= 2)
                        {
                            float sxMin = stance.Min(p => p.x), sxMax = stance.Max(p => p.x);
                            float stanceDur = clip.length * stanceFrac;
                            stanceSpeed = stanceDur > 0.001f ? (sxMax - sxMin) / stanceDur : 0f;
                        }
                        Debug.Log($"[MDIAG] {stateName} foot={f.name} xExc={xMax - xMin:F3} yRange={yMin:F3}..{yMax:F3} avgBack={footSpeed:F2} stanceFrac={stanceFrac:F2} stanceSpeed={stanceSpeed:F2}m/s");
                    }
                }
            }
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single); // discard sampled poses
            Debug.Log("[MDIAG] done");
        }

        // GOAL 14 skill FX still: spawn a fireball projectile + whirlwind flash via reflection
        // (edit-mode scene does not run SkillCaster.Update), then render close-ups. Scene not saved.
        public static void CaptureSkillFx()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var player = GameObject.Find("Player");
            var caster = player != null ? player.GetComponent<Morion.SkillCaster>() : null;
            var cam = GameObject.Find("Main Camera")?.GetComponent<Camera>();
            if (player == null || caster == null || cam == null) { Debug.LogError("[MDIAG] capture setup missing"); return; }
            Morion.Data.SkillData fireball = null, whirlwind = null;
            foreach (var s in caster.Skills) { if (s.Id == "fireball") fireball = s; if (s.Id == "whirlwind") whirlwind = s; }
            var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            var spawnProj = typeof(Morion.SkillCaster).GetMethod("SpawnProjectile", flags);
            var spawnFlash = typeof(Morion.SkillCaster).GetMethod("SpawnFlash", flags);
            if (fireball == null || spawnProj == null) { Debug.LogError("[MDIAG] fireball/method missing"); return; }

            // Face the camera-ish direction (-Z toward default cam at spawn) and spawn in front.
            player.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            spawnProj.Invoke(caster, new object[] { Vector3.forward, 10f, false, fireball });
            if (whirlwind != null && spawnFlash != null)
                spawnFlash.Invoke(caster, new object[] { player.transform.position + Vector3.up * 0.8f, whirlwind.Radius, whirlwind.EffectColor });

            var basePos = player.transform.position;
            cam.transform.position = basePos + new Vector3(-3.4f, 2.1f, -3.6f); // front-side view, open plaza side
            cam.transform.LookAt(basePos + Vector3.up * 1.15f + Vector3.forward * 0.9f);
            var rt = new RenderTexture(1280, 720, 24);
            cam.targetTexture = rt;
            for (int w = 0; w < 5; w++) cam.Render(); // warm up shaders/bloom
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
            RenderTexture.active = prev; cam.targetTexture = null;
            string png = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", "Preview_skillfx.png"));
            System.IO.File.WriteAllBytes(png, tex.EncodeToPNG());
            Debug.Log($"[MDIAG] skillfx capture {png}");
        }

        // Side-view gait phases for walk/run clips (foot contact judgement). Scene reloaded, not saved.
        public static void CaptureSideGaits()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var hero = GameObject.Find("Player/Visual/HeroineHD");
            var player = GameObject.Find("Player");
            var cam = GameObject.Find("Main Camera")?.GetComponent<Camera>();
            if (hero == null || player == null || cam == null) { Debug.LogError("[MDIAG] side gait setup missing"); return; }
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Morion/Art/Heroine/HeroineAnimator.controller");
            AnimationClip StateClip2(string n)
            {
                foreach (var s in controller.layers[0].stateMachine.states)
                    if (s.state.name == n) return s.state.motion as AnimationClip;
                return null;
            }
            var walkClip = StateClip2("Walk");
            var runClip = StateClip2("Run");
            var basePos = player.transform.position;
            // Heroine's world facing in this scene is -Z (away from default cam); put the side camera on +X.
            cam.transform.position = basePos + new Vector3(2.3f, 0.95f, 0f);
            cam.transform.LookAt(basePos + new Vector3(0f, 0.72f, 0f));
            foreach (var (label, clip) in new[] { ("walk", walkClip), ("run", runClip) })
            {
                if (clip == null) { Debug.LogError($"[MDIAG] no clip for {label}"); continue; }
                const int N = 8;
                for (int i = 0; i < N; i++)
                {
                    float t = clip.length * i / N;
                    clip.SampleAnimation(hero, t);
                    var rt = new RenderTexture(960, 540, 24);
                    cam.targetTexture = rt;
                    for (int w = 0; w < 3; w++) cam.Render();
                    var prev = RenderTexture.active; RenderTexture.active = rt;
                    var tex = new Texture2D(960, 540, TextureFormat.RGB24, false);
                    tex.ReadPixels(new Rect(0, 0, 960, 540), 0, 0); tex.Apply();
                    RenderTexture.active = prev; cam.targetTexture = null;
                    string png = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", $"Preview_gait_{label}_{i}.png"));
                    System.IO.File.WriteAllBytes(png, tex.EncodeToPNG());
                    Object.DestroyImmediate(tex); Object.DestroyImmediate(rt);
                }
                Debug.Log($"[MDIAG] gait captures {label} len={clip.length:F2}");
            }
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Debug.Log("[MDIAG] side gaits done");
        }
    }
}
