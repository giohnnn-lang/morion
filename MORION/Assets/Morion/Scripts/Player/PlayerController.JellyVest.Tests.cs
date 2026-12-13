using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    // GEAR_JELLYVEST self-test: rules (the jelly gear list knows the vest and the mantle, not the tunic; the cushion
    // soaks its share, never below nothing). Live on her, pretending the body gear: in the jelly vest a blow wobbles
    // her (count and squash spring) and, with the test flag on, its knockback shrinks by the cushion; in the
    // traveller's tunic nothing changes. With no heroine or the feature off it is reported, not judged.
    public static class JellyVestTests
    {
        [AddonSelfTest]
        static IEnumerator GearJellyVestTest(List<string> results)
        {
            var P = ScriptableObject.CreateInstance<HeroineMotionProfile>();
            bool who = PlayerController.IsJellyGear(P, "slime_jelly_vest") && PlayerController.IsJellyGear(P, "kings_mantle")
                       && !PlayerController.IsJellyGear(P, "traveler_tunic") && !PlayerController.IsJellyGear(P, null);
            bool soak = Mathf.Abs(PlayerController.JellyKnockback(10f, 0.4f) - 6f) < 1e-4f && PlayerController.JellyKnockback(10f, 2f) == 0f
                        && PlayerController.JellyKnockback(-3f, 0.4f) == 0f && PlayerController.JellyKnockback(10f, -1f) == 10f;
            Object.Destroy(P);
            bool rules = who && soak;

            string live = "(not judged: no heroine)"; bool liveOk = true;
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            if (ctl != null && !ctl.JellyEnabledForTest) live = "(not judged: jelly vest off in profile)";
            else if (ctl != null)
            {
                try
                {
                    PlayerController.JellyLiveForTest = true;
                    PlayerController.TorsoOverrideForTest = "slime_jelly_vest";
                    int w0 = ctl.JellyWobbles, c0 = ctl.JellyCushions;
                    float k = ctl.JellyCushionForTest(10f);
                    float want = PlayerController.JellyKnockback(10f, ctl.JellyCushionShareForTest);
                    bool vest = ctl.JellyWobbles == w0 + 1 && Mathf.Abs(k - want) < 1e-4f && ctl.JellyCushions == c0 + (want < 10f ? 1 : 0);
                    PlayerController.JellyLiveForTest = false;
                    float kOff = ctl.JellyCushionForTest(10f);
                    bool shown = ctl.JellyWobbles == w0 + 2 && kOff == 10f;
                    PlayerController.JellyLiveForTest = true;
                    PlayerController.TorsoOverrideForTest = "traveler_tunic";
                    float kT = ctl.JellyCushionForTest(10f);
                    bool tunic = kT == 10f && ctl.JellyWobbles == w0 + 2;
                    liveOk = vest && shown && tunic;
                    live = $"vest={vest}({k:0.##}) lookOnlyOff={shown} tunic={tunic}";
                }
                finally
                {
                    PlayerController.JellyLiveForTest = false;
                    PlayerController.TorsoOverrideForTest = null;
                }
            }
            yield return null;
            bool ok = rules && liveOk;
            results.Add($"GEAR_JELLYVEST who={who} soak={soak} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
