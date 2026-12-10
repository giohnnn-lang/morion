using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MorionEditor
{
    public static class VillageEquipmentSetup
    {
        const string HouseFbx = "Assets/Morion/Art/Village/MorionVillageHouse_HD_v1.fbx";
        const string ShieldFbx = "Assets/Morion/Art/Equipment/MorionShield_HD_v1.fbx";
        const string ScenePath = "Assets/Morion/Scenes/MorionPrototype.unity";

        static Bounds Measure(GameObject go)
        {
            var b = new Bounds(); bool first = true;
            foreach (var r in go.GetComponentsInChildren<Renderer>()) { if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds); }
            return b;
        }

        static GameObject FindRoot(string fbx, string contains)
        {
            var all = AssetDatabase.LoadAllAssetsAtPath(fbx);
            return all.OfType<GameObject>().FirstOrDefault(g => g.name.Contains(contains))
                ?? all.OfType<GameObject>().FirstOrDefault(g => g.GetComponentInChildren<Renderer>() != null);
        }

        static void Shot(Camera cam, string file)
        {
            var rt = new RenderTexture(1280, 720, 24);
            cam.targetTexture = rt; cam.Render();
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
            RenderTexture.active = prev; cam.targetTexture = null;
            string png = Path.GetFullPath(Path.Combine(Application.dataPath, "..", file));
            File.WriteAllBytes(png, tex.EncodeToPNG());
            Debug.Log($"[VILLAGE] preview {png}");
            Object.DestroyImmediate(tex); Object.DestroyImmediate(rt);
        }

        public static void IntegrateVillageEquipment()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            var oldVillage = GameObject.Find("VillageHD");
            if (oldVillage != null) Object.DestroyImmediate(oldVillage);
            var village = new GameObject("VillageHD");

            // Retire flat-roof test-rig houses (replaced by HD houses below)
            var world = GameObject.Find("World");
            if (world != null)
                foreach (Transform child in world.transform)
                    if (child.name == "House") child.gameObject.SetActive(false);

            var housePrefab = FindRoot(HouseFbx, "VillageHouse");
            if (housePrefab != null)
            {
                foreach (var (hx, hz, ry) in new[] { (-11f, -13f, 25f), (11f, -15f, -20f), (-14f, 4f, 75f) })
                {
                    var inst = (GameObject)PrefabUtility.InstantiatePrefab(housePrefab, village.transform);
                    inst.name = "HouseHD";
                    inst.transform.position = new Vector3(hx, 0, hz);
                    var origRot = inst.transform.localRotation;
                    inst.transform.rotation = Quaternion.Euler(0, ry, 0) * origRot;
                    var b0 = Measure(inst);
                    float s = b0.size.y > 0.01f ? 5.5f / b0.size.y : 1f;
                    inst.transform.localScale = Vector3.one * s;
                    var b1 = Measure(inst);
                    inst.transform.position += new Vector3(hx - b1.center.x, -b1.min.y, hz - b1.center.z);
                    var b2 = Measure(inst);
                    var box = inst.AddComponent<BoxCollider>();
                    box.center = inst.transform.InverseTransformPoint(new Vector3(b2.center.x, b2.center.y, b2.center.z));
                    box.size = Vector3.Scale(b2.size, Vector3.one / s) * 0.85f;
                    Debug.Log($"[VILLAGE] house at ({hx},{hz}) scale={s:F2} size={b2.size}");
                }
            }
            else Debug.LogWarning("[VILLAGE] house prefab not found");

            // Shield equipment on player back (hidden until equip)
            var player = GameObject.Find("Player");
            var visual = player != null ? player.transform.Find("Visual") : null;
            GameObject shieldInst = null;
            if (visual != null)
            {
                var existing = visual.Find("EquipShieldHD");
                if (existing != null) Object.DestroyImmediate(existing.gameObject);
                var shieldPrefab = FindRoot(ShieldFbx, "Shield");
                if (shieldPrefab != null)
                {
                    shieldInst = (GameObject)PrefabUtility.InstantiatePrefab(shieldPrefab, visual);
                    shieldInst.name = "EquipShieldHD";
                    shieldInst.transform.localPosition = new Vector3(0, 1.02f, -0.42f);
                    shieldInst.transform.localRotation = Quaternion.Euler(-8f, 180f, 0);
                    var b0 = Measure(shieldInst);
                    float s = b0.size.y > 0.01f ? 0.9f / b0.size.y : 1f;
                    shieldInst.transform.localScale = Vector3.one * s;
                    var b1 = Measure(shieldInst);
                    // center shield on back point (player pos + up1.02 - back0.42)
                    Vector3 want = player.transform.position + new Vector3(0, 1.02f, -0.42f);
                    shieldInst.transform.position += want - b1.center;
                    shieldInst.SetActive(false);
                    Debug.Log($"[VILLAGE] shield integrated scale={s:F2} size={Measure(shieldInst).size}");
                }
                else Debug.LogWarning("[VILLAGE] shield prefab not found");
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();

            // Previews (unsaved camera/temp changes)
            var camGo = GameObject.Find("Main Camera");
            var cam = camGo.GetComponent<Camera>();
            var qcam = camGo.GetComponent<Morion.Camera.QuarterViewCamera>();
            try
            {
                camGo.transform.position = new Vector3(-6f, 13f, -20f);
                camGo.transform.LookAt(new Vector3(-2f, 1f, -6f));
                Shot(cam, "Preview_village.png");
            }
            catch (System.Exception e) { Debug.LogWarning($"[VILLAGE] village preview skipped: {e.Message}"); }
            try
            {
                if (shieldInst != null) shieldInst.SetActive(true);
                Vector3 p = player.transform.position;
                camGo.transform.position = p + new Vector3(2.2f, 2.0f, -3.6f);
                camGo.transform.LookAt(p + Vector3.up * 1.0f);
                Shot(cam, "Preview_shield.png");
                if (shieldInst != null) shieldInst.SetActive(false);
            }
            catch (System.Exception e) { Debug.LogWarning($"[VILLAGE] shield preview skipped: {e.Message}"); }
            qcam.Snap();
            Debug.Log("[VILLAGE] integration done");
        }
    }
}
