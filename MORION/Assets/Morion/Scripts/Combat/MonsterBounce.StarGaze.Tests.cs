using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Player;
using Morion.Systems;

namespace Morion.Combat
{
    // MMOTION_STARGAZE self-test: rules (the up share eases in, holds and ends when the dust lands; the dip comes only
    // after it lands; both 0 at the ends). Hook: a cast with the star staff pretended into her hand sends one show.
    // Live on a creature: dust thrown up beside it tips its face up close to the full angle, then dips it forward
    // after the landing, and it is over by rise + settle; dust far outside its radius does nothing.
    // No heroine / no creature / time paused: that part is reported, not judged.
    public static class StarGazeTests
    {
        [AddonSelfTest]
        static IEnumerator MonsterStarGazeTest(List<string> results)
        {
            bool rule = MonsterBounce.StarGazeUp(0f, 1f) == 0f && MonsterBounce.StarGazeUp(1f, 1f) == 0f && MonsterBounce.StarGazeUp(0.6f, 1f) == 1f
                        && MonsterBounce.StarGazeUp(0.1f, 1f) > 0f && MonsterBounce.StarGazeUp(0.1f, 1f) < 1f
                        && MonsterBounce.StarGazeDown(0.5f, 1f, 0.4f) == 0f && MonsterBounce.StarGazeDown(1.2f, 1f, 0.4f) > 0.99f
                        && MonsterBounce.StarGazeDown(1.5f, 1f, 0.4f) == 0f && MonsterBounce.StarGazeDown(1.399f, 1f, 0.4f) < 0.02f;   // 1.4f - 1f is a hair under 0.4 in float

            string hook = "hook=(not judged: no heroine)"; bool hookOk = true;
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            if (ctl != null && (!ctl.StarEnabledForTest || ctl.State == null)) hook = "hook=(not judged: star staff off)";
            else if (ctl != null)
            {
                var staffD = ScriptableObject.CreateInstance<ItemData>(); staffD.Id = "star_staff"; staffD.Rarity = Rarity.Rare; staffD.Slot = ItemSlot.Weapon;
                float mp0 = ctl.State.CurrentMP;
                try
                {
                    WeaponSlash.UseOverrideForTest = true;
                    WeaponSlash.OverrideForTest = new ItemInstance(staffD, 50, 0);
                    int s0 = MonsterAI.StarShows;
                    ctl.StarStaffCast(10f);
                    hookOk = MonsterAI.StarShows == s0 + 1;
                    hook = $"hook={hookOk}";
                    yield return new WaitForSeconds(Mathf.Max(0f, ctl.StarDelayForTest) + 0.2f);   // let the dust land before her mana is put back
                }
                finally
                {
                    WeaponSlash.UseOverrideForTest = false; WeaponSlash.OverrideForTest = null;
                    if (ctl != null && ctl.State != null) ctl.State.CurrentMP = mp0;
                    Object.Destroy(staffD);
                }
            }

            string live = "live=(not judged: no creature or time paused)"; bool liveOk = true;
            MonsterAI pick = null; MonsterBounce mb = null;
            if (Time.timeScale >= 0.05f)
                foreach (var a in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
                {
                    var c = a.GetComponent<Combatant>(); var b = a.GetComponent<MonsterBounce>();
                    if (c == null || c.IsDead || b == null || b.Profile == null || !b.Profile.StarGazeEnabled || b.Profile.StarGazeUpDeg <= 1f
                        || b.Profile.StarGazeRadius < 1f || a.Vanished || a.FrozenNow) continue;
                    pick = a; mb = b; break;
                }
            if (pick != null)
            {
                bool far = false, started = false, over = false;
                float hi = 0f, lo = 0f;
                try
                {
                    var t = pick.transform;
                    mb.StarGazeClearForTest();
                    far = !mb.StarGaze(t.position + t.right * (mb.Profile.StarGazeRadius + 5f), 0.5f);
                    int n0 = mb.StarGazes;
                    float rise = 0.5f, settle = Mathf.Max(0.05f, mb.Profile.StarGazeSettle);
                    started = mb.StarGaze(t.position + t.forward * 0.5f, rise) && mb.StarGazes == n0 + 1;
                    float g = Time.time, r = Time.realtimeSinceStartup;
                    while (mb != null && mb.StarGazing && Time.time - g < rise + settle + 0.5f && Time.realtimeSinceStartup - r < rise + settle + 5f)
                    {
                        yield return null;
                        if (mb == null) break;
                        hi = Mathf.Max(hi, mb.StarGazePitchNow); lo = Mathf.Min(lo, mb.StarGazePitchNow);
                    }
                    over = mb != null && !mb.StarGazing && Time.time - g <= rise + settle + 0.2f;
                }
                finally { if (mb != null) mb.StarGazeClearForTest(); }
                if (mb == null) live = "live=(creature gone mid-test, not judged)";
                else
                {
                    var P = mb.Profile;
                    bool up = hi > P.StarGazeUpDeg * 0.8f && hi <= P.StarGazeUpDeg + 1e-3f;
                    bool dip = P.StarGazeDownDeg <= 0f || (lo < -P.StarGazeDownDeg * 0.5f && lo >= -P.StarGazeDownDeg - 1e-3f);
                    liveOk = far && started && up && dip && over;
                    live = $"far={far} started={started} up={up}({hi:0.0}) dip={dip}({lo:0.0}) over={over}";
                }
            }
            yield return null;
            bool ok = rule && hookOk && liveOk;
            results.Add($"MMOTION_STARGAZE rule={rule} {hook} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
