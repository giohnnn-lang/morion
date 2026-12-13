using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    // COMBAT_MOONCRESCENT self-test: rules (due only once dark enough with a moon blade; the path is ahead, within its
    // length and half its width). Live with her (a moon blade pretended into her hand): at noon the finisher sends
    // nothing, at midnight it sends one; far below the world, a crescent sent past dummies strikes the one on the
    // path, spares one beside the path, one behind her and one the finisher itself reached, and only shows with the
    // test flag off. No heroine or the feature off: reported, not judged.
    public static class MoonCrescentTests
    {
        [AddonSelfTest]
        static IEnumerator MoonCrescentTest(List<string> results)
        {
            bool due = PlayerController.CrescentDue(true, 0.8f, 0.5f) && !PlayerController.CrescentDue(true, 0.3f, 0.5f)
                       && !PlayerController.CrescentDue(false, 1f, 0.5f) && !PlayerController.CrescentDue(true, 0f, 0f);
            bool path = PlayerController.OnCrescentPath(new Vector3(0.5f, 0f, 3f), 5f, 1.6f) && !PlayerController.OnCrescentPath(new Vector3(1f, 0f, 3f), 5f, 1.6f)
                        && !PlayerController.OnCrescentPath(new Vector3(0f, 0f, -0.5f), 5f, 1.6f) && !PlayerController.OnCrescentPath(new Vector3(0f, 0f, 5.5f), 5f, 1.6f);
            bool rules = due && path;

            string live = "(not judged: no heroine)"; bool liveOk = true;
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var look = Morion.UiSkin.Look;
            if (ctl != null && !ctl.CrescentEnabledForTest) live = "(not judged: moon crescent off in profile)";
            else if (ctl != null && (look == null || !look.MoonlightEnabled || !WeaponSlash.IsMoonBlade(look, "moonlit_blade"))) live = "(not judged: moonlit_blade not a moon blade in look profile)";
            else if (ctl != null)
            {
                var moonD = ScriptableObject.CreateInstance<ItemData>(); moonD.Id = "moonlit_blade"; moonD.Rarity = Rarity.Rare; moonD.Slot = ItemSlot.Weapon;
                var made = new List<GameObject>();
                Vector3 at = new Vector3(-830f, -480f, 840f);
                Combatant Make(string n, Vector3 off)
                {
                    var go = new GameObject(n); go.transform.position = at + off; made.Add(go);
                    var col = go.AddComponent<SphereCollider>(); col.radius = 0.4f; col.isTrigger = true;
                    var c = go.AddComponent<Combatant>(); c.Init(1000f, 0f); return c;
                }
                bool noon = false, night = false, lookOnly = false, struckOne = false, spared = false;
                try
                {
                    WeaponSlash.UseOverrideForTest = true;
                    WeaponSlash.OverrideForTest = new ItemInstance(moonD, 50, 0);
                    Vector3 far = new Vector3(0f, -999f, 0f);
                    WeaponSlash.NightForTest = 0f;
                    int k0 = ctl.MoonCrescents;
                    ctl.MoonCrescentForTest(far, 0.1f, 100f, false);
                    noon = ctl.MoonCrescents == k0;
                    WeaponSlash.NightForTest = Mathf.Max(1f, ctl.CrescentFromForTest);
                    ctl.MoonCrescentForTest(far, 0.1f, 100f, false);   // the look only: the flag is off
                    night = ctl.MoonCrescents == k0 + 1;

                    float len = ctl.CrescentLengthForTest, w = ctl.CrescentWidthForTest;
                    var onPath = Make("CrescentOnPath", new Vector3(0f, 0f, len * 0.7f));
                    var beside = Make("CrescentBeside", new Vector3(w * 0.5f + 1.2f, 0f, len * 0.5f));
                    var behind = Make("CrescentBehind", new Vector3(0f, 0f, -1.5f));
                    var reached = Make("CrescentReached", new Vector3(0f, 0f, 1f));
                    Physics.SyncTransforms();
                    Vector3 strikeAt = at + new Vector3(0f, 0f, 1f);
                    int none = ctl.CrescentFrom(at, Vector3.forward, strikeAt, 0.6f, 50f, false);
                    lookOnly = none == 0 && onPath.HP >= 1000f;
                    PlayerController.CrescentLiveForTest = true;
                    int struck = ctl.CrescentFrom(at, Vector3.forward, strikeAt, 0.6f, 50f, false);
                    struckOne = struck == 1 && onPath.HP < 1000f;
                    spared = beside.HP >= 1000f && behind.HP >= 1000f && reached.HP >= 1000f;
                }
                finally
                {
                    PlayerController.CrescentLiveForTest = false;
                    WeaponSlash.UseOverrideForTest = false; WeaponSlash.OverrideForTest = null; WeaponSlash.NightForTest = null;
                    foreach (var g in made) if (g != null) Object.Destroy(g);
                    Object.Destroy(moonD);
                }
                liveOk = noon && night && lookOnly && struckOne && spared;
                live = $"noon={noon} night={night} lookOnly={lookOnly} struck={struckOne} spared={spared}";
            }
            yield return null;
            bool ok = rules && liveOk;
            results.Add($"COMBAT_MOONCRESCENT due={due} path={path} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
