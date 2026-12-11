using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Player
{
    public partial class HeroineMotion
    {
        // HMOTION_HOST: the layer is attached by PlayerController, finds the Tripo bones and runs every frame.
        [AddonSelfTest]
        static IEnumerator HostTest(List<string> results)
        {
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var m = ctl != null ? ctl.GetComponent<HeroineMotion>() : null;
            if (m == null) { results.Add("HMOTION_HOST component missing FAIL"); yield break; }
            int f0 = m.FramesApplied;
            for (int i = 0; i < 10; i++) yield return null;
            bool runs = m.FramesApplied > f0;
            bool profile = m.Profile != null && m.Profile.Enabled;
            bool ok = m.BonesFound && runs && profile;
            results.Add($"HMOTION_HOST bones={m.BonesFound} frames+={m.FramesApplied - f0} profile={profile} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
