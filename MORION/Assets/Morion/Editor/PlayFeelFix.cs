using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MorionEditor
{
    // GOAL 15 round 6 (user feedback): walk slides after a few steps, attacks feel slow, minimap shown twice.
    // Diag(): measure clip lengths/loop flags and the right-hand swing window of the attack clips.
    // Apply(): loop locomotion clips, build trimmed fast attack clips, rewire attack transitions,
    //          remove duplicated minimap frames.
    public static class PlayFeelFix
    {
        const string ScenePath = "Assets/Morion/Scenes/MorionPrototype.unity";
        const string ControllerPath = "Assets/Morion/Art/Heroine/HeroineAnimator.controller";
        const string FbxPath = "Assets/Morion/Art/Heroine/MorionHeroine_HD_v1.fbx";
        const string ClipFolder = "Assets/Morion/Art/Heroine/Clips";

        static AnimatorStateMachine Sm(AnimatorController c) => c.layers[0].stateMachine;
        static AnimatorState FindState(AnimatorController c, string n) => Sm(c).states.FirstOrDefault(s => s.state.name == n).state;

        static Transform FindBone(GameObject hero, params string[] keys)
        {
            foreach (var t in hero.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name.ToLowerInvariant();
                if (keys.All(k => n.Contains(k))) return t;
            }
            return null;
        }

        // Right-hand speed profile -> (peak time, window start, window end) in clip seconds.
        static (float peak, float a, float b, string log) SwingWindow(GameObject hero, AnimationClip clip, Transform hand)
        {
            const float dt = 1f / 30f;
            var times = new List<float>(); var speeds = new List<float>();
            clip.SampleAnimation(hero, 0f);
            Vector3 prev = hero.transform.InverseTransformPoint(hand.position);
            for (float t = dt; t <= clip.length + 1e-4f; t += dt)
            {
                clip.SampleAnimation(hero, t);
                Vector3 p = hero.transform.InverseTransformPoint(hand.position);
                times.Add(t); speeds.Add((p - prev).magnitude / dt);
                prev = p;
            }
            int pi = 0;
            for (int i = 1; i < speeds.Count; i++) if (speeds[i] > speeds[pi]) pi = i;
            float thr = speeds[pi] * 0.25f;
            int ai = pi, bi = pi;
            while (ai > 0 && speeds[ai - 1] > thr) ai--;
            while (bi < speeds.Count - 1 && speeds[bi + 1] > thr) bi++;
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < speeds.Count; i += 3) sb.Append($"{times[i]:F2}:{speeds[i]:F2} ");
            return (times[pi], times[ai], times[bi], sb.ToString());
        }

        // Attack clip window (clip seconds) around the measured swing peak 2.03s: short wind-up + follow-through.
        public const float SlashFrom = 1.65f, SlashTo = 2.45f;
        // 0.8s / 2.6 = 0.31s per swing, blade peak at ~0.15s (runtime constants so tests can check them)
        public const float SlashSpeed = Morion.Player.PlayerController.SlashPlaybackRate;
        public const float Attack2Speed = Morion.Player.PlayerController.Attack2PlaybackRate;

        public static void Apply()
        {
            // 1) Locomotion takes must loop (they were imported loop=false -> pose froze after one cycle = foot slide).
            var importer = (ModelImporter)AssetImporter.GetAtPath(FbxPath);
            var clips = importer.defaultClipAnimations;
            foreach (var c in clips)
                if (c.name == "idle" || c.name == "walk" || c.name == "run") { c.loopTime = true; c.loopPose = false; }
            importer.clipAnimations = clips;
            importer.SaveAndReimport();
            Debug.Log("[PFF] fbx locomotion takes set to loop");

            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var hero = GameObject.Find("Player/Visual/HeroineHD");
            var hand = FindBone(hero, "hand", "r") ?? FindBone(hero, "hand");
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            var fbxClips = AssetDatabase.LoadAllAssetsAtPath(FbxPath).OfType<AnimationClip>().ToList();
            var slashSrc = fbxClips.First(c => c.name == "slash");
            var castSrc = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{ClipFolder}/cast.anim");

            // 2) Trimmed fast clips.
            var slashFast = Trim(slashSrc, SlashFrom, SlashTo, $"{ClipFolder}/slash_fast.anim");
            var cw = SwingWindow(hero, castSrc, hand);
            float castFrom = Mathf.Max(0f, cw.peak - 0.6f), castTo = Mathf.Min(castSrc.length, cw.peak + 0.35f);
            var castFast = Trim(castSrc, castFrom, castTo, $"{ClipFolder}/cast_fast.anim");
            float castSpeed = (cw.peak - castFrom) / 0.22f; // release ~0.22s after the cast starts
            Debug.Log($"[PFF] cast peak={cw.peak:F2} trimmed {castFrom:F2}-{castTo:F2} speed={castSpeed:F2} -> {(castTo - castFrom) / castSpeed:F2}s");

            // 3) Rewire states: short action states, quick blend back.
            var slash = FindState(controller, "Slash"); slash.motion = slashFast; slash.speed = SlashSpeed;
            var attack2 = FindState(controller, "Attack2"); attack2.motion = slashFast; attack2.speed = Attack2Speed;
            var cast = FindState(controller, "Cast"); cast.motion = castFast; cast.speed = castSpeed;
            foreach (var s in new[] { slash, attack2, cast })
                foreach (var t in s.transitions)
                    if (t.hasExitTime) { t.exitTime = 0.9f; t.duration = 0.08f; }
            EditorUtility.SetDirty(controller);

            // 4) Minimap frames were re-added on every AddMinimap run (it removed "Minimap", not "MinimapFrame").
            var canvas = GameObject.Find("HUDCanvas");
            var frames = new List<GameObject>();
            foreach (Transform ch in canvas.transform) if (ch.name == "MinimapFrame") frames.Add(ch.gameObject);
            // keep the newest, fully wired frame (arrow + quest/shop/dungeon markers); older copies lack them
            frames.Sort((a, b) => b.transform.childCount.CompareTo(a.transform.childCount));
            for (int i = 1; i < frames.Count; i++) Object.DestroyImmediate(frames[i]);
            if (frames.Count > 0) frames.RemoveRange(1, frames.Count - 1);
            if (frames.Count > 0)
            {
                var rt = (RectTransform)frames[0].transform;
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1, 1);
                rt.anchoredPosition = new Vector2(-14, -14);
                rt.sizeDelta = new Vector2(176, 176);
            }
            Debug.Log($"[PFF] minimap frames {frames.Count} -> 1");

            // 5) HUD: hotbar goes to the bottom edge (SkillCaster), so help moves to the top center
            //    and the log line sits just above the hotbar.
            var hud = Object.FindAnyObjectByType<Morion.HudController>();
            if (hud != null)
            {
                Place(hud.HelpText, new Vector2(0.5f, 1), new Vector2(0, -12), new Vector2(1040, 44), TextAnchor.UpperCenter, 13);
                Place(hud.LogText, new Vector2(0.5f, 0), new Vector2(0, 132), new Vector2(900, 34), TextAnchor.LowerCenter, -1);
            }

            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[PFF] applied");
        }

        static void Place(UnityEngine.UI.Text t, Vector2 anchor, Vector2 pos, Vector2 size, TextAnchor align, int font)
        {
            if (t == null) return;
            var rt = t.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            t.alignment = align;
            if (font > 0) t.fontSize = font;
            EditorUtility.SetDirty(t); EditorUtility.SetDirty(rt);
        }

        // Copy [from,to] of a clip into a new asset, resampled at 60 fps and shifted to start at 0.
        static AnimationClip Trim(AnimationClip src, float from, float to, string path)
        {
            var dst = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (dst == null) { dst = new AnimationClip(); AssetDatabase.CreateAsset(dst, path); }
            dst.ClearCurves();
            dst.frameRate = 60f;
            const float step = 1f / 60f;
            foreach (var b in AnimationUtility.GetCurveBindings(src))
            {
                var curve = AnimationUtility.GetEditorCurve(src, b);
                var keys = new List<Keyframe>();
                for (float t = from; t < to + step * 0.5f; t += step)
                    keys.Add(new Keyframe(Mathf.Min(t, to) - from, curve.Evaluate(Mathf.Min(t, to))));
                var nc = new AnimationCurve(keys.ToArray());
                for (int i = 0; i < nc.length; i++) nc.SmoothTangents(i, 0f);
                AnimationUtility.SetEditorCurve(dst, b, nc);
            }
            var settings = AnimationUtility.GetAnimationClipSettings(dst);
            settings.loopTime = false;
            AnimationUtility.SetAnimationClipSettings(dst, settings);
            EditorUtility.SetDirty(dst);
            Debug.Log($"[PFF] trimmed '{src.name}' {from:F2}-{to:F2} -> {path} len={dst.length:F2}");
            return dst;
        }

        public static void Diag()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var hero = GameObject.Find("Player/Visual/HeroineHD");
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            var importer = (ModelImporter)AssetImporter.GetAtPath(FbxPath);
            foreach (var c in importer.defaultClipAnimations)
                Debug.Log($"[PFF] fbx take '{c.name}' {c.firstFrame}-{c.lastFrame} loop={c.loopTime}");
            foreach (var s in Sm(controller).states)
            {
                var clip = s.state.motion as AnimationClip;
                Debug.Log($"[PFF] state {s.state.name} clip={(clip != null ? clip.name : "-")} len={(clip != null ? clip.length : 0):F2} loop={(clip != null && clip.isLooping)} speed={s.state.speed}");
            }
            var hand = FindBone(hero, "hand", "r") ?? FindBone(hero, "hand");
            Debug.Log($"[PFF] hand bone={(hand != null ? hand.name : "null")}");
            if (hand == null) return;
            foreach (var n in new[] { "Slash", "Attack2" })
            {
                var clip = FindState(controller, n)?.motion as AnimationClip;
                if (clip == null) continue;
                var w = SwingWindow(hero, clip, hand);
                Debug.Log($"[PFF] {n} '{clip.name}' len={clip.length:F2} peak={w.peak:F2} window={w.a:F2}-{w.b:F2}\n[PFF] {n} speeds {w.log}");
            }
        }
    }
}
