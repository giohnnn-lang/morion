using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Camera
{
    public static class OcclusionTests
    {
        // LOOK_OCCLUDE: offline, a tree standing on the view line hides, one whose box corner only grazes the line
        // does not, one beside/behind the heroine does not. Live: during a 1.5 s walk no tree, house or rock
        // flips hidden/shown more than twice (no blinking), and with the camera snapped every hidden object
        // really stands on the view line.
        [AddonSelfTest]
        static IEnumerator OccludeTest(List<string> results)
        {
            var L = LookDirector.Instance != null && LookDirector.Instance.Data != null ? LookDirector.Instance.Data : LookProfile.LoadOrDefault();
            if (!L.OccluderHideEnabled) { results.Add("LOOK_OCCLUDE off in profile PASS"); yield break; }
            Vector3 cam = new Vector3(0f, 7f, -7f), head = new Vector3(0f, 0.9f, 0f);
            float rs = L.OccluderRadiusScale, hc = L.OccluderHeadClear;
            // 4 m wide tree, 6 m tall, halfway along the line
            bool onLine = QuarterViewCamera.BlocksView(cam, head, new Bounds(new Vector3(0f, 3f, -3.5f), new Vector3(4f, 6f, 4f)), rs, hc);
            // same tree moved sideways so only its box corner reaches the line
            bool graze = QuarterViewCamera.BlocksView(cam, head, new Bounds(new Vector3(1.8f, 3f, -3.5f), new Vector3(4f, 6f, 4f)), rs, hc);
            // a tree right behind her (farther from the camera than she is)
            bool behind = QuarterViewCamera.BlocksView(cam, head, new Bounds(new Vector3(0f, 3f, 2.5f), new Vector3(3f, 6f, 3f)), rs, hc);
            bool geoOk = onLine && !graze && !behind;

            var qv = Object.FindAnyObjectByType<QuarterViewCamera>();
            var ctl = Object.FindAnyObjectByType<Morion.Player.PlayerController>();
            if (qv == null || ctl == null || qv.Target == null || Morion.MenuState.AnyOpen)
            { results.Add($"LOOK_OCCLUDE onLine={onLine} graze={graze} behind={behind} live=skipped {(geoOk ? "PASS" : "FAIL")}"); yield break; }

            Vector3 home = ctl.transform.position; Quaternion homeRot = ctl.transform.rotation;
            yield return null;
            int groups = qv.OccluderGroups != null ? qv.OccluderGroups.Count : 0;
            var before = new Dictionary<QuarterViewCamera.OccluderGroup, int>();
            if (qv.OccluderGroups != null) foreach (var g in qv.OccluderGroups) before[g] = g.Toggles;
            ctl.VirtualMoveDir = new Vector3(1f, 0f, 0.4f); ctl.VirtualSprint = false; ctl.VirtualMoveActive = true;
            float t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 1.5f) yield return null;
            ctl.VirtualMoveActive = false; ctl.VirtualMoveDir = Vector3.zero;
            int worst = 0;
            if (qv.OccluderGroups != null)
                foreach (var g in qv.OccluderGroups) worst = Mathf.Max(worst, g.Toggles - (before.TryGetValue(g, out int n) ? n : 0));

            // settle in place, then every hidden object must truly be on the view line
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < L.OccluderShowDelay + 0.3f) yield return null;
            int wrong = 0, hidden = 0;
            Vector3 headNow = qv.Target.position + Vector3.up * 0.9f;
            if (qv.OccluderGroups != null)
                foreach (var g in qv.OccluderGroups)
                {
                    if (!g.Hidden || g.Root == null) continue;
                    hidden++;
                    Bounds b = default; bool any = false;
                    foreach (var r in g.Renderers) if (r != null) { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
                    if (any && !QuarterViewCamera.BlocksView(qv.transform.position, headNow, b, rs, hc)) wrong++;
                }

            var cc = ctl.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            ctl.transform.SetPositionAndRotation(home, homeRot);
            if (cc != null) cc.enabled = true;
            qv.Snap();
            yield return null;

            bool ok = geoOk && worst <= 2 && wrong == 0;
            results.Add($"LOOK_OCCLUDE onLine={onLine} graze={graze} behind={behind} groups={groups} maxFlips={worst} hidden={hidden} wrongHidden={wrong} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
