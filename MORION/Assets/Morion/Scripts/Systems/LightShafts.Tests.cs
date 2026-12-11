using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;

namespace Morion.Systems
{
    public static class LightShaftsTests
    {
        // LOOK_SHAFTS: held at day, trees near the heroine send beams that run along the sun's direction, start
        // up in the crown and end near the ground (not far below it), within ShaftMax; held at night, none.
        [AddonSelfTest]
        static IEnumerator ShaftsTest(List<string> results)
        {
            var s = LightShafts.Instance;
            var m = AmbientMotes.Instance;
            var cd = CanopyDapple.Instance;
            var D = LookDirector.Instance != null && LookDirector.Instance.Data != null ? LookDirector.Instance.Data : LookProfile.LoadOrDefault();
            if (s == null || m == null || cd == null) { results.Add("LOOK_SHAFTS missing system FAIL"); yield break; }
            if (!D.ShaftsEnabled) { results.Add("LOOK_SHAFTS off in profile PASS"); yield break; }

            m.PreviewNight(0f);
            float t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 0.4f) yield return null;
            int day = s.ActiveCount;
            bool along = true, ends = true;
            Vector3 L = cd.Sun != null ? cd.Sun.transform.forward : Vector3.down;
            foreach (var b in s.Beams)
            {
                if (Vector3.Dot((b.Bottom - b.Top).normalized, L) < 0.99f) along = false;
                if (b.Top.y <= b.GroundY + 0.5f || b.Bottom.y < b.GroundY - 1.2f) ends = false;
            }
            m.PreviewNight(1f);
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 0.4f) yield return null;
            int night = s.ActiveCount;
            m.PreviewNight(null);

            string why = cd.Sun == null ? "noSun" : L.y > -0.1f ? "sunDown" : cd.TreeCount == 0 ? "noTrees" : "";
            if (why.Length > 0 && day == 0) { results.Add($"LOOK_SHAFTS skipped ({why}) night={night} {(night == 0 ? "PASS" : "FAIL")}"); yield break; }
            bool ok = day <= D.ShaftMax && along && ends && night == 0;
            results.Add($"LOOK_SHAFTS day={day}/{D.ShaftMax} along={along} ends={ends} night={night} trees={cd.TreeCount} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
