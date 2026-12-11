using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MorionEditor
{
    // Heroine extra motions (jump/hurt/flip-dodge/fall-death): the Anim8 FBX export (all 8 clips baked)
    // is used only as a clip source. Wanted clips are copied out as standalone .anim assets so the
    // controller does not drag the 2M-face FBX into the build, then wired into HeroineAnimator.
    public static class HeroineClips
    {
        const string ClipsFbx = "Assets/Morion/Art/Heroine/MorionHeroine_clips.fbx";
        const string ClipFolder = "Assets/Morion/Art/Heroine/Clips";
        const string ControllerPath = "Assets/Morion/Art/Heroine/HeroineAnimator.controller";
        const string ScenePath = "Assets/Morion/Scenes/MorionPrototype.unity";

        public static void Extract()
        {
            if (!AssetDatabase.IsValidFolder(ClipFolder)) AssetDatabase.CreateFolder("Assets/Morion/Art/Heroine", "Clips");
            AssetDatabase.ImportAsset(ClipsFbx, ImportAssetOptions.ForceUpdate);
            var all = AssetDatabase.LoadAllAssetsAtPath(ClipsFbx);
            var clips = all.OfType<AnimationClip>().ToList();
            Debug.Log($"[HCLIPS] fbx clips: {string.Join(", ", clips.Select(c => $"{c.name}({c.length:F2}s)"))}");
            // Preset clips keep their preset names; custom text-motion clips get unknown names, so
            // distinguish death (~3s) vs dodge (~1s) by elimination + length.
            AnimationClip FindExact(string w) => clips.FirstOrDefault(c => c.name.Equals(w, System.StringComparison.OrdinalIgnoreCase));
            AnimationClip FindLoose(string w) => clips.FirstOrDefault(c => !c.name.StartsWith("__preview__") && c.name.ToLowerInvariant().Contains(w));
            var known = new System.Collections.Generic.HashSet<string> { "idle", "walk", "run", "slash", "jump", "hurt", "flip", "fall", "cast_a_spell", "chop" };
            var customs = clips.Where(c => !c.name.StartsWith("__preview__") && !known.Contains(c.name.ToLowerInvariant()))
                               .OrderBy(c => c.length).ToList();
            var dodgeSrc = customs.FirstOrDefault();
            var deathSrc = customs.LastOrDefault();
            Debug.Log($"[HCLIPS] custom clips: dodge-candidate={dodgeSrc?.name}({dodgeSrc?.length:F2}s) death-candidate={deathSrc?.name}({deathSrc?.length:F2}s)");
            var wantedMap = new System.Collections.Generic.List<(string, AnimationClip)>
            {
                ("jump", FindExact("jump") ?? FindLoose("jump")),
                ("hurt", FindExact("hurt") ?? FindLoose("hurt")),
                ("dodge", dodgeSrc),
                ("death", deathSrc),
                ("cast", FindExact("cast_a_spell") ?? FindLoose("cast")),
                ("attack2", FindExact("chop") ?? FindLoose("chop")),
            };
            foreach (var (w, src) in wantedMap)
            {
                if (src == null) { Debug.LogError($"[HCLIPS] clip '{w}' not found in {ClipsFbx}"); continue; }
                var path = $"{ClipFolder}/{w}.anim";
                if (AssetDatabase.LoadAssetAtPath<AnimationClip>(path) != null) AssetDatabase.DeleteAsset(path);
                var copy = Object.Instantiate(src);
                copy.name = w;
                copy.wrapMode = WrapMode.ClampForever;
                AssetDatabase.CreateAsset(copy, path);
                Debug.Log($"[HCLIPS] extracted {w} from '{src.name}' len={src.length:F2}s -> {path}");
            }
            AssetDatabase.SaveAssets();
        }

        static AnimationClip LoadClip(string w) => AssetDatabase.LoadAssetAtPath<AnimationClip>($"{ClipFolder}/{w}.anim");

        const string VictorySrcFbx = "Assets/Morion/Art/Heroine/MorionHeroine_victory_src.fbx";

        // GOAL 14: extract the victory celebration clip from the baked FBX export (preset retarget),
        // then delete the source FBX so the 2M-face mesh never enters the build.
        public static void ExtractVictory()
        {
            if (!AssetDatabase.IsValidFolder(ClipFolder)) AssetDatabase.CreateFolder("Assets/Morion/Art/Heroine", "Clips");
            AssetDatabase.ImportAsset(VictorySrcFbx, ImportAssetOptions.ForceUpdate);
            var clips = AssetDatabase.LoadAllAssetsAtPath(VictorySrcFbx).OfType<AnimationClip>()
                .Where(c => !c.name.StartsWith("__preview__")).ToList();
            Debug.Log($"[HCLIPS] victory fbx clips: {string.Join(", ", clips.Select(c => $"{c.name}({c.length:F2}s)"))}");
            var src = clips.FirstOrDefault(c => c.name.ToLowerInvariant().Contains("victory")) ?? clips.OrderByDescending(c => c.length).FirstOrDefault();
            if (src == null) throw new System.Exception("[HCLIPS] no clip found in victory FBX");
            string path = $"{ClipFolder}/victory.anim";
            if (AssetDatabase.LoadAssetAtPath<AnimationClip>(path) != null) AssetDatabase.DeleteAsset(path);
            var copy = Object.Instantiate(src);
            copy.name = "victory";
            copy.wrapMode = WrapMode.ClampForever;
            AssetDatabase.CreateAsset(copy, path);
            Debug.Log($"[HCLIPS] extracted victory from '{src.name}' len={src.length:F2}s -> {path}");
            AssetDatabase.SaveAssets();
            AssetDatabase.DeleteAsset(VictorySrcFbx);
            AssetDatabase.SaveAssets();
            Debug.Log("[HCLIPS] victory source FBX removed");
        }

        public static void ExtendControllerVictory()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (controller == null) throw new System.Exception("[HCLIPS] HeroineAnimator.controller missing");
            if (!controller.parameters.Any(p => p.name == "Victory"))
                controller.AddParameter("Victory", AnimatorControllerParameterType.Trigger);
            var sm = controller.layers[0].stateMachine;
            AnimatorState FindState2(string n) => sm.states.FirstOrDefault(s => s.state.name == n).state;
            var victory = FindState2("Victory");
            if (victory == null) { victory = sm.AddState("Victory"); Debug.Log("[HCLIPS] state Victory created"); }
            var clip = LoadClip("victory");
            if (clip != null) victory.motion = clip;
            victory.speed = 1.4f; // 5.67s clip -> ~4s total, snappier celebration
            bool HasTrans2(AnimatorState from, string param, AnimatorState to)
                => from.transitions.Any(t => t.destinationState == to && t.conditions.Any(c => c.parameter == param));
            var idle = FindState2("Idle"); var walk = FindState2("Walk"); var run = FindState2("Run");
            foreach (var from in new[] { idle, walk, run })
            {
                if (from == null || HasTrans2(from, "Victory", victory)) continue;
                var t = from.AddTransition(victory); t.hasExitTime = false;
                t.AddCondition(AnimatorConditionMode.If, 0f, "Victory");
            }
            if (idle != null && !victory.transitions.Any(t => t.destinationState == idle))
            {
                var t = victory.AddTransition(idle); t.hasExitTime = true; t.exitTime = 0.9f;
            }
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            Debug.Log("[HCLIPS] controller extended: Victory");
        }

        // GOAL 14 locomotion fix: MotionDiag measured foot-backward speed ~2.66 m/s for the run clip
        // at rate 1, while move speeds are 5.4 m/s (walk) and 8.1 m/s (sprint). The old walk clip
        // only reached 0.75 m/s, so feet slid badly. Point both Walk and Run states at the run clip
        // with playback rates sampled from PlayerController (2.0x walk, 3.0x sprint).
        public static void FixLocomotion()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (controller == null) throw new System.Exception("[HCLIPS] HeroineAnimator.controller missing");
            var sm = controller.layers[0].stateMachine;
            AnimatorState Find(string n) => sm.states.FirstOrDefault(s => s.state.name == n).state;
            var runState = Find("Run");
            var walkState = Find("Walk");
            if (runState == null || walkState == null) throw new System.Exception("[HCLIPS] Walk/Run states missing");
            var runClip = runState.motion as AnimationClip;
            if (runClip == null) throw new System.Exception("[HCLIPS] Run state has no clip");
            // Walk state gets the real walk clip (proper double-support) from the heroine FBX sub-assets.
            AnimationClip walkClip = controller.animationClips.FirstOrDefault(c => c.name == "walk");
            if (walkClip == null)
                walkClip = AssetDatabase.LoadAllAssetsAtPath("Assets/Morion/Art/Heroine/MorionHeroine_HD_v1.fbx").OfType<AnimationClip>().FirstOrDefault(c => c.name == "walk");
            if (walkClip == null) throw new System.Exception("[HCLIPS] walk clip not found");
            Debug.Log($"[HCLIPS] locomotion: walk='{walkClip.name}' run='{runClip.name}' walkSpeed {walkState.speed}->{Morion.Player.PlayerController.WalkPlaybackRate} runSpeed {runState.speed}->{Morion.Player.PlayerController.RunPlaybackRate}");
            walkState.motion = walkClip;
            walkState.speed = Morion.Player.PlayerController.WalkPlaybackRate;
            runState.motion = runClip;
            runState.speed = Morion.Player.PlayerController.RunPlaybackRate;
            // Snappier locomotion blends (default 0.25s crossfades made start/stop feel mushy).
            foreach (var s in sm.states)
                foreach (var t in s.state.transitions)
                    if (t.conditions.Any(c => c.parameter == "Speed")) t.duration = 0.12f;
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            Debug.Log("[HCLIPS] locomotion fixed");
        }

        public static void ExtendController()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (controller == null) throw new System.Exception("[HCLIPS] HeroineAnimator.controller missing");
            bool HasParam(string n) => controller.parameters.Any(p => p.name == n);
            foreach (var (n, t) in new[]
            {
                ("Jump", AnimatorControllerParameterType.Trigger),
                ("Dodge", AnimatorControllerParameterType.Trigger),
                ("Hurt", AnimatorControllerParameterType.Trigger),
                ("IsDead", AnimatorControllerParameterType.Bool),
                ("Cast", AnimatorControllerParameterType.Trigger),
                ("Attack2", AnimatorControllerParameterType.Trigger),
            })
            {
                if (!HasParam(n)) controller.AddParameter(n, t);
            }
            var sm = controller.layers[0].stateMachine;
            AnimatorState FindState(string n) => sm.states.FirstOrDefault(s => s.state.name == n).state;
            AnimatorState GetOrAdd(string n, AnimationClip clip)
            {
                var s = FindState(n);
                if (s == null) { s = sm.AddState(n); Debug.Log($"[HCLIPS] state {n} created"); }
                if (clip != null) s.motion = clip;
                return s;
            }
            bool HasTrans(AnimatorState from, string param, AnimatorState to)
                => from.transitions.Any(t => t.destinationState == to && t.conditions.Any(c => c.parameter == param));

            var idle = FindState("Idle"); var walk = FindState("Walk"); var run = FindState("Run");
            if (idle == null || walk == null || run == null) throw new System.Exception("[HCLIPS] base states missing");

            var jump = GetOrAdd("Jump", LoadClip("jump")); jump.speed = 1.8f;
            var dodge = GetOrAdd("Dodge", LoadClip("dodge")); dodge.speed = 2.2f;
            var hurt = GetOrAdd("Hurt", LoadClip("hurt")); hurt.speed = 4.0f;
            var dead = GetOrAdd("Dead", LoadClip("death"));
            var cast = GetOrAdd("Cast", LoadClip("cast")); cast.speed = 1.4f;
            var attack2 = GetOrAdd("Attack2", LoadClip("attack2")); attack2.speed = 1.2f;
            foreach (var from in new[] { idle, walk, run })
            {
                if (!HasTrans(from, "Jump", jump)) { var t = from.AddTransition(jump); t.hasExitTime = false; t.AddCondition(AnimatorConditionMode.If, 0f, "Jump"); }
                if (!HasTrans(from, "Dodge", dodge)) { var t = from.AddTransition(dodge); t.hasExitTime = false; t.AddCondition(AnimatorConditionMode.If, 0f, "Dodge"); }
                if (!HasTrans(from, "Hurt", hurt)) { var t = from.AddTransition(hurt); t.hasExitTime = false; t.AddCondition(AnimatorConditionMode.If, 0f, "Hurt"); }
                if (!HasTrans(from, "Cast", cast)) { var t = from.AddTransition(cast); t.hasExitTime = false; t.AddCondition(AnimatorConditionMode.If, 0f, "Cast"); }
                if (!HasTrans(from, "Attack2", attack2)) { var t = from.AddTransition(attack2); t.hasExitTime = false; t.AddCondition(AnimatorConditionMode.If, 0f, "Attack2"); }
            }
            foreach (var (from, exit) in new[] { (jump, 0.85f), (dodge, 0.85f), (hurt, 0.12f), (cast, 0.85f), (attack2, 0.85f) })
            {
                if (!from.transitions.Any(t => t.destinationState == idle))
                {
                    var t = from.AddTransition(idle); t.hasExitTime = true; t.exitTime = exit;
                }
            }
            if (!dead.transitions.Any(t => t.destinationState == idle && t.conditions.Any(c => c.parameter == "IsDead")))
            {
                var t = dead.AddTransition(idle); t.hasExitTime = false;
                t.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsDead");
            }
            var any = sm.anyStateTransitions;
            if (!any.Any(t => t.destinationState == dead))
            {
                var t = sm.AddAnyStateTransition(dead); t.hasExitTime = false;
                t.AddCondition(AnimatorConditionMode.If, 0f, "IsDead");
            }
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            Debug.Log("[HCLIPS] controller extended: Jump/Dodge/Hurt/Dead");
        }

        // Pose captures via AnimationClip.SampleAnimation (in-memory only; scene reloaded afterwards).
        public static void CapturePoses()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var hero = GameObject.Find("Player/Visual/HeroineHD");
            if (hero == null) { Debug.LogError("[HCLIPS] HeroineHD not found"); return; }
            var cam = GameObject.Find("Main Camera").GetComponent<Camera>();
            var basePos = hero.transform.position;
            foreach (var (name, atSec) in new[] { ("jump", 0.9f), ("dodge", 0.32f), ("hurt", 0.6f), ("death", 2.6f), ("cast", 0.8f), ("attack2", 0.4f), ("victory", 0.8f) })
            {
                var clip = LoadClip(name);
                if (clip == null) { Debug.LogError($"[HCLIPS] missing clip {name}"); continue; }
                hero.transform.position = basePos;
                float frac = Mathf.Clamp01(atSec / clip.length);
                clip.SampleAnimation(hero, clip.length * frac);
                cam.transform.position = basePos + new Vector3(-1.7f, 1.6f, 3.4f);
                cam.transform.LookAt(basePos + Vector3.up * 0.9f);
                var rt = new RenderTexture(1280, 720, 24);
                cam.targetTexture = rt;
                for (int w = 0; w < 4; w++) cam.Render();
                var prev = RenderTexture.active; RenderTexture.active = rt;
                var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
                RenderTexture.active = prev; cam.targetTexture = null;
                string png = Path.GetFullPath(Path.Combine(Application.dataPath, "..", $"Preview_heroine_{name}.png"));
                File.WriteAllBytes(png, tex.EncodeToPNG());
                Object.DestroyImmediate(tex); Object.DestroyImmediate(rt);
                Debug.Log($"[HCLIPS] captured {png} (t={clip.length * frac:F2}/{clip.length:F2}s)");
            }
            // discard sampled poses: reload scene from disk, do not save
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Debug.Log("[HCLIPS] poses captured, scene reloaded unmodified");
        }
    }
}
