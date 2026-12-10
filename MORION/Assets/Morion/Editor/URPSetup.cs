using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace MorionEditor
{
    public static class URPSetup
    {
        const string SettingsFolder = "Assets/Morion/Settings";
        const string PipelinePath = SettingsFolder + "/URP_Pipeline.asset";
        const string RendererPath = SettingsFolder + "/URP_Renderer.asset";
        const string ScenePath = "Assets/Morion/Scenes/MorionPrototype.unity";

        static System.Type FindType(string fullName)
        {
            foreach (var asm in System.AppDomain.CurrentDomain.GetAssemblies())
            {
                System.Type t = null;
                try { t = asm.GetType(fullName); } catch { }
                if (t != null) return t;
            }
            return null;
        }

        public static void Convert()
        {
            var rpType = FindType("UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset");
            var rendererType = FindType("UnityEngine.Rendering.Universal.UniversalRendererData");
            if (rpType == null || rendererType == null)
            {
                Debug.LogError($"[URP] types not found rp={rpType != null} renderer={rendererType != null} (package resolve?)");
                return;
            }
            Debug.Log($"[URP] types found rp={rpType.Assembly.GetName().Name} renderer={rendererType.Assembly.GetName().Name}");

            if (!AssetDatabase.IsValidFolder(SettingsFolder))
                AssetDatabase.CreateFolder("Assets/Morion", "Settings");

            foreach (var p in new[] { PipelinePath, RendererPath })
                if (AssetDatabase.LoadAssetAtPath<Object>(p) != null) AssetDatabase.DeleteAsset(p);

            var rendererData = ScriptableObject.CreateInstance(rendererType);
            AssetDatabase.CreateAsset(rendererData, RendererPath);

            var rpAsset = ScriptableObject.CreateInstance(rpType);
            var so = new SerializedObject(rpAsset);
            var listProp = so.FindProperty("m_RendererDataList");
            if (listProp != null)
            {
                listProp.arraySize = 1;
                listProp.GetArrayElementAtIndex(0).objectReferenceValue = rendererData;
                var idxProp = so.FindProperty("m_DefaultRendererIndex");
                if (idxProp != null) idxProp.intValue = 0;
                so.ApplyModifiedPropertiesWithoutUndo();
                Debug.Log("[URP] renderer list wired");
            }
            else Debug.LogWarning("[URP] m_RendererDataList property not found");
            AssetDatabase.CreateAsset(rpAsset, PipelinePath);

            var rpCast = rpAsset as RenderPipelineAsset;
            GraphicsSettings.defaultRenderPipeline = rpCast;
            int origLevel = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = rpCast;
            }
            QualitySettings.SetQualityLevel(origLevel, false);
            Debug.Log("[URP] GraphicsSettings + Quality assigned");

            int converted = ConvertMaterials();
            Debug.Log($"[URP] materials converted={converted}");

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var camGo = GameObject.Find("Main Camera");
            var camDataType = FindType("UnityEngine.Rendering.Universal.UniversalAdditionalCameraData");
            if (camGo != null && camDataType != null && camGo.GetComponent(camDataType) == null)
            {
                camGo.AddComponent(camDataType);
                Debug.Log("[URP] camera data added");
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // Preview (not saved)
            try
            {
                var cam = camGo.GetComponent<Camera>();
                var qcam = camGo.GetComponent<Morion.Camera.QuarterViewCamera>();
                var player = GameObject.Find("Player");
                Vector3 p = player.transform.position;
                camGo.transform.position = p + new Vector3(1.3f, 1.15f, 1.9f);
                camGo.transform.LookAt(p + Vector3.up * 1.0f);
                var heroine = player.transform.Find("Visual/HeroineHD");
                var heroAnim = heroine != null ? heroine.GetComponent<Animator>() : null;
                if (heroAnim != null) { heroAnim.Play("Idle", 0, 0f); heroAnim.Update(0.016f); Debug.Log("[URP] heroine animator evaluated for preview"); }
                var rt = new RenderTexture(1280, 720, 24);
                cam.targetTexture = rt;
                for (int warm = 0; warm < 3; warm++) cam.Render(); // shader/texture warm-up (first-render garble guard)
                cam.Render();
                var prev = RenderTexture.active; RenderTexture.active = rt;
                var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
                RenderTexture.active = prev; cam.targetTexture = null;
                string png = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Preview_urp.png"));
                File.WriteAllBytes(png, tex.EncodeToPNG());
                Debug.Log($"[URP] preview {png}");
                qcam.Snap();
                Object.DestroyImmediate(tex); Object.DestroyImmediate(rt);
            }
            catch (System.Exception e) { Debug.LogWarning($"[URP] preview skipped: {e.Message}"); }

            Debug.Log("[URP] conversion done");
        }

        public static void DiagnoseHeroine()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var player = GameObject.Find("Player");
            var heroine = player.transform.Find("Visual/HeroineHD");
            var smr = heroine.GetComponentInChildren<SkinnedMeshRenderer>(true);
            var camGo = GameObject.Find("Main Camera");
            var cam = camGo.GetComponent<Camera>();
            var qcam = camGo.GetComponent<Morion.Camera.QuarterViewCamera>();
            Vector3 p = player.transform.position;
            camGo.transform.position = p + new Vector3(1.3f, 1.15f, 1.9f);
            camGo.transform.LookAt(p + Vector3.up * 1.0f);

            var orig = smr.sharedMaterial;
            var unlit = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            unlit.color = new Color(0.9f, 0.25f, 0.2f);
            smr.sharedMaterial = unlit;
            Shot2(cam, "Preview_diag_unlit.png");
            smr.sharedMaterial = orig;
            Debug.Log($"[URP] diag done origMat={orig.name} shader={orig.shader.name} bones={smr.bones.Length}");
            qcam.Snap();
        }

        static void Shot2(Camera cam, string file)
        {
            var rt = new RenderTexture(1280, 720, 24);
            cam.targetTexture = rt; cam.Render();
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
            RenderTexture.active = prev; cam.targetTexture = null;
            string png = Path.GetFullPath(Path.Combine(Application.dataPath, "..", file));
            File.WriteAllBytes(png, tex.EncodeToPNG());
            Debug.Log($"[URP] diag preview {png}");
            Object.DestroyImmediate(tex); Object.DestroyImmediate(rt);
        }

        public static void InspectMaterials()
        {
            void LogMat(Material m, string label)
            {
                if (m == null) { Debug.Log($"[URPDBG] {label} NULL"); return; }
                string baseMap = m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") != null ? m.GetTexture("_BaseMap").name : "-";
                string mainTex = m.HasProperty("_MainTex") && m.GetTexture("_MainTex") != null ? m.GetTexture("_MainTex").name : "-";
                string bc = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor").ToString() : "-";
                string col = m.HasProperty("_Color") ? m.GetColor("_Color").ToString() : "-";
                float met = m.HasProperty("_Metallic") ? m.GetFloat("_Metallic") : -1f;
                float smo = m.HasProperty("_Smoothness") ? m.GetFloat("_Smoothness") : -1f;
                Debug.Log($"[URPDBG] {label} shader={m.shader.name} baseColor={bc} color={col} baseMap={baseMap} mainTex={mainTex} metallic={met} smoothness={smo} keywords={string.Join(",", m.shaderKeywords)}");
            }
            foreach (var n in new[] { "Ground", "Path", "Leaf", "Trunk", "Teal", "Hair" })
                LogMat(AssetDatabase.LoadAssetAtPath<Material>($"Assets/Morion/Materials/{n}.mat"), n);
            foreach (var f in new[] { "Assets/Morion/Art/Heroine/MorionHeroine_HD_v1.fbx", "Assets/Morion/Art/Village/MorionVillageHouse_HD_v1.fbx" })
                foreach (var m in AssetDatabase.LoadAllAssetsAtPath(f).OfType<Material>()) LogMat(m, f.Split('/').Last());

            // Heroine deep-dive: texture slots, ST tiling, mesh channels
            var heroMat = AssetDatabase.LoadAllAssetsAtPath("Assets/Morion/Art/Heroine/MorionHeroine_HD_v1.fbx").OfType<Material>().FirstOrDefault();
            if (heroMat != null)
            {
                for (int i = 0; i < UnityEditor.ShaderUtil.GetPropertyCount(heroMat.shader); i++)
                {
                    var pn = UnityEditor.ShaderUtil.GetPropertyName(heroMat.shader, i);
                    var ptype = UnityEditor.ShaderUtil.GetPropertyType(heroMat.shader, i);
                    if (ptype == UnityEditor.ShaderUtil.ShaderPropertyType.TexEnv)
                    {
                        var tx = heroMat.GetTexture(pn);
                        Debug.Log($"[URPDBG] heroTex {pn} = {(tx != null ? tx.name : "-")}");
                    }
                }
                if (heroMat.HasProperty("_BaseMap_ST")) Debug.Log($"[URPDBG] hero _BaseMap_ST={heroMat.GetVector("_BaseMap_ST")}");
                if (heroMat.HasProperty("_MainTex_ST")) Debug.Log($"[URPDBG] hero _MainTex_ST={heroMat.GetVector("_MainTex_ST")}");
                Debug.Log($"[URPDBG] hero keywords={string.Join(",", heroMat.shaderKeywords)} instKeywords={string.Join(",", heroMat.enabledKeywords.Select(k => k.name))}");
            }
            foreach (var mesh in AssetDatabase.LoadAllAssetsAtPath("Assets/Morion/Art/Heroine/MorionHeroine_HD_v1.fbx").OfType<Mesh>())
            {
                Debug.Log($"[URPDBG] heroMesh verts={mesh.vertexCount} uvLen={(mesh.uv != null ? mesh.uv.Length : -1)} uv2Len={(mesh.uv2 != null ? mesh.uv2.Length : -1)} colorsLen={(mesh.colors != null ? mesh.colors.Length : -1)} tangentsLen={(mesh.tangents != null ? mesh.tangents.Length : -1)}");
            }
        }

        public static int ConvertMaterials()
        {
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null) { Debug.LogError("[URP] Lit shader not found"); return 0; }
            var mats = new HashSet<Material>();
            foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets/Morion" }))
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                if (m != null) mats.Add(m);
            }
            string[] fbxs = {
                "Assets/Morion/Art/Heroine/MorionHeroine_HD_v1.fbx",
                "Assets/Morion/Art/Boss/MorionBossSlimeKing_HD_v1.fbx",
                "Assets/Morion/Art/Village/MorionVillageHouse_HD_v1.fbx",
                "Assets/Morion/Art/Equipment/MorionShield_HD_v1.fbx",
                "Assets/Morion/Art/Equipment/MorionSword_HD_v1.fbx",
                "Assets/Morion/Art/Monsters/MorionFox_HD_v1.fbx",
                "Assets/Morion/Art/Monsters/MorionShroom_HD_v1.fbx",
            };
            foreach (var f in fbxs)
                foreach (var m in AssetDatabase.LoadAllAssetsAtPath(f).OfType<Material>()) mats.Add(m);

            int n = 0;
            foreach (var m in mats) if (ConvertOne(m, lit)) n++;
            AssetDatabase.SaveAssets();
            return n;
        }

        static bool ConvertOne(Material m, Shader lit)
        {
            if (m == null || m.shader == null) return false;
            if (!m.shader.name.Contains("Standard")) return false;
            Color col = m.HasProperty("_Color") ? m.color : Color.white;
            Texture mainTex = m.HasProperty("_MainTex") ? m.GetTexture("_MainTex") : null;
            Texture bumpTex = m.HasProperty("_BumpMap") ? m.GetTexture("_BumpMap") : null;
            float metallic = m.HasProperty("_Metallic") ? m.GetFloat("_Metallic") : 0f;
            float smoothness = m.HasProperty("_Glossiness") ? m.GetFloat("_Glossiness") : 0.5f;
            m.shader = lit;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
            if (mainTex != null && m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", mainTex);
            if (bumpTex != null && m.HasProperty("_BumpMap")) m.SetTexture("_BumpMap", bumpTex);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(m);
            return true;
        }
    }
}
