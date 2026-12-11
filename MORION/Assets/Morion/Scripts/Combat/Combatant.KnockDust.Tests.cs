using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Combat
{
    public static class KnockDustSurfaceTests
    {
        // COMBAT_KNOCKSURFACE: skid dust takes the profile colour of soil / stone / wood and keeps fewer puffs on
        // hard ground; live: a slime's puff where it stands matches the ground under it, and the same puff at a
        // pond's centre throws droplets with a ring instead of dust. The slime is put back after.
        [AddonSelfTest]
        static IEnumerator KnockSurfaceTest(List<string> results)
        {
            var F = ScriptableObject.CreateInstance<Data.HitFeelData>();
            bool colours = Combatant.KnockDustColorFor(F, StepSurface.Soil) == F.KnockDustColor
                && Combatant.KnockDustColorFor(F, StepSurface.Stone) == F.KnockDustStoneColor
                && Combatant.KnockDustColorFor(F, StepSurface.Wood) == F.KnockDustWoodColor;
            int hard = Mathf.FloorToInt(4 * F.KnockDustHardShare + 0.5f);
            bool puffs = Combatant.KnockPuffsFor(F, StepSurface.Soil, 4) == 4 && Combatant.KnockPuffsFor(F, StepSurface.Stone, 4) == hard
                && Combatant.KnockPuffsFor(F, StepSurface.Wood, 4) == hard;
            Object.Destroy(F);
            yield return null;

            Combatant body = null;
            foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
            {
                var c = ai.GetComponent<Combatant>();
                if (ai.Data != null && ai.Data.Id == "slime" && c != null && !c.IsDead) { body = c; break; }
            }
            string live = "no live slime (not judged)", wet = "no pond (not judged)";
            bool liveOk = true, wetOk = true;
            if (body != null)
            {
                Vector3 home = body.transform.position;
                int n0 = body.KnockDustPuffs;
                body.KnockPuff(4);
                string want = Wading.InWater(home) && Wading.Instance != null ? "water" : StepSurfaces.At(home, body.transform).ToString();
                liveOk = body.KnockDustPuffs == n0 + 1 && body.LastKnockGround == want;
                live = $"ground={body.LastKnockGround} want={want} puffs={body.LastKnockPuffs}";

                var w = Wading.Instance;
                var L = Morion.UiSkin.Look;
                var D = LookDirector.Instance != null && LookDirector.Instance.Data != null ? LookDirector.Instance.Data : L;
                Data.PondSpec pond = null;
                if (D.Ponds != null) foreach (var p in D.Ponds) if (p != null) { pond = p; break; }
                if (w != null && pond != null && L.WadeEnabled)
                {
                    var cc = body.GetComponent<CharacterController>();
                    Vector3 centre = new Vector3(pond.Center.x, 0f, pond.Center.y);
                    centre.y = WaterPonds.GroundHeight(centre.x, centre.z, out float h) ? h : home.y;
                    int r0 = w.RingsMade;
                    if (cc != null) cc.enabled = false;
                    body.transform.position = centre;
                    body.KnockPuff(4);
                    string got = body.LastKnockGround;
                    body.transform.position = home;
                    if (cc != null) cc.enabled = true;
                    wetOk = got == "water" && w.RingsMade == r0 + 1;
                    wet = $"pond={got} rings+={w.RingsMade - r0}";
                }
            }
            bool ok = colours && puffs && liveOk && wetOk;
            results.Add($"COMBAT_KNOCKSURFACE colours={colours} puffs={puffs} {live} {wet} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
