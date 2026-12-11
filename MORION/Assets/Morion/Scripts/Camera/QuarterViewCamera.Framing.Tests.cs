using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Camera
{
    public static class CameraFramingTests
    {
        // LOOK_FRAMING: on a throwaway camera, framing on moves the start distance to FramingDistance and widens
        // the FOV by FramingFovOffset; framing off leaves both alone. Also reports what the live camera is using.
        [AddonSelfTest]
        static IEnumerator FramingTest(List<string> results)
        {
            var on = ScriptableObject.CreateInstance<LookProfile>();
            on.FramingEnabled = true; on.FramingDistance = 10.5f; on.FramingFovOffset = 5f;
            var off = ScriptableObject.CreateInstance<LookProfile>();
            off.FramingEnabled = false;

            float Run(LookProfile L, out float fov)
            {
                var go = new GameObject("FramingSelfTestCam");
                var cam = go.AddComponent<UnityEngine.Camera>();
                cam.enabled = false; cam.fieldOfView = 50f;
                var q = go.AddComponent<QuarterViewCamera>();   // no Target: its LateUpdate does nothing
                q.Distance = 9f;
                q.ApplyFraming(L);
                fov = cam.fieldOfView; float dist = q.Distance;
                Object.Destroy(go);
                return dist;
            }

            float dOn = Run(on, out float fOn), dOff = Run(off, out float fOff);
            Object.Destroy(on); Object.Destroy(off);
            yield return null;

            var live = UnityEngine.Camera.main != null ? UnityEngine.Camera.main.GetComponent<QuarterViewCamera>() : null;
            string liveTxt = live != null ? $"live={(live.FramingApplied ? "on" : "off")} dist={live.Distance:F1} fov={UnityEngine.Camera.main.fieldOfView:F0}" : "live=none";
            bool ok = Mathf.Abs(dOn - 10.5f) < 0.01f && Mathf.Abs(fOn - 55f) < 0.01f
                   && Mathf.Abs(dOff - 9f) < 0.01f && Mathf.Abs(fOff - 50f) < 0.01f;
            results.Add($"LOOK_FRAMING on={dOn:F1}m/{fOn:F0}deg off={dOff:F1}m/{fOff:F0}deg {liveTxt} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
