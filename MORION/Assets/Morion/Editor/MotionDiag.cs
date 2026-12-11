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
            if (hero == null) { Debug.LogError("[MDIAG] HeroineHD not found"); return; }
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            AnimationClip StateClip(string n)
            {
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

            foreach (var stateName in new[] { "Walk", "Run", "Idle" })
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
                    const int N = 24;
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
                        // avg backward foot speed if stance = half cycle
                        float footSpeed = excursion / (clip.length * 0.5f);
                        Debug.Log($"[MDIAG] {stateName} foot={f.name} zExc={zMax - zMin:F3} xExc={xMax - xMin:F3} yRange={yMin:F3}..{yMax:F3} footBackSpeed~{footSpeed:F2}m/s");
                    }
                }
            }
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single); // discard sampled poses
            Debug.Log("[MDIAG] done");
        }
    }
}
