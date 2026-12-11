using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Combat
{
    public static class PounceLandTests
    {
        // MMOTION_POUNCELAND: the landing fires once per attack, at the end of the pounce; live: a slime's forced
        // attack lands once, the landing reports the ground under it, and the same landing at a pond's centre
        // splashes with a ring. The slime is put back after.
        [AddonSelfTest]
        static IEnumerator PounceLandTest(List<string> results)
        {
            bool once = !MonsterAI.PounceComesDown(0.3f, 0.3f, 0.2f, 5f, -2f)
                && MonsterAI.PounceComesDown(0.55f, 0.3f, 0.2f, 5f, -2f)
                && !MonsterAI.PounceComesDown(0.6f, 0.3f, 0.2f, 5f, 5f)
                && MonsterAI.PounceComesDown(0.6f, 0.3f, 0.2f, 7f, 5f)
                && !MonsterAI.PounceComesDown(0.6f, 0.3f, 0.2f, -1f, -2f);

            MonsterAI slime = null;
            foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
                if (ai.Data != null && ai.Data.Id == "slime" && !ai.GetComponent<Combatant>().IsDead && !ai.Vanished) { slime = ai; break; }
            if (slime == null || slime.Motion == null || !slime.Motion.PounceLandEnabled)
            {
                results.Add($"MMOTION_POUNCELAND no live slime (live skipped) once={once} {(once ? "PASS" : "FAIL")}");
                yield break;
            }
            var body = slime.GetComponent<Combatant>();
            var cc = slime.GetComponent<CharacterController>();

            // where it stands
            Vector3 here = slime.transform.position;
            string want = Wading.InWater(here) && Wading.Instance != null ? "water" : StepSurfaces.At(here, slime.transform).ToString();
            int n0 = slime.PounceLandings;
            slime.PounceLand();
            bool hereOk = slime.PounceLandings == n0 + 1 && slime.LastPounceGround == want;
            string hereS = $"here={slime.LastPounceGround}/{want} puffs={slime.LastPouncePuffs} ripple={slime.LastPounceRipple}";

            // in a pond
            string wetS = "no pond (not judged)"; bool wetOk = true;
            var w = Wading.Instance;
            var L = Morion.UiSkin.Look;
            var D = LookDirector.Instance != null && LookDirector.Instance.Data != null ? LookDirector.Instance.Data : L;
            Data.PondSpec pond = null;
            if (D.Ponds != null) foreach (var p in D.Ponds) if (p != null) { pond = p; break; }
            if (w != null && pond != null && L.WadeEnabled)
            {
                Vector3 centre = new Vector3(pond.Center.x, 0f, pond.Center.y);
                centre.y = WaterPonds.GroundHeight(centre.x, centre.z, out float h) ? h : here.y;
                int r0 = w.RingsMade;
                if (cc != null) cc.enabled = false;
                slime.transform.position = centre;
                slime.PounceLand();
                string got = slime.LastPounceGround;
                slime.transform.position = here;
                if (cc != null) cc.enabled = true;
                wetOk = got == "water" && w.RingsMade > r0;
                wetS = $"pond={got} rings+={w.RingsMade - r0}";
            }

            // a real (harmless) attack lands once
            string liveS; bool liveOk = true;
            if (!slime.HasTarget) liveS = "no target, AI idle (attack not judged)";
            else
            {
                int a0 = slime.PounceLandings;
                slime.ForceAttackForTest();
                var M = slime.Motion;
                float dur = M.AttackWindup + M.AttackPounce + M.AttackRecover;
                float ts = Time.time, tr = Time.realtimeSinceStartup;
                while (Time.time - ts < dur + 0.3f && Time.realtimeSinceStartup - tr < 4f) yield return null;
                int landed = slime.PounceLandings - a0;
                bool interrupted = body.IsDead || Time.time - ts < dur;
                liveOk = interrupted || landed == 1;
                liveS = interrupted ? "attack interrupted (not judged)" : $"attack landings={landed}";
            }
            bool ok = once && hereOk && wetOk && liveOk;
            results.Add($"MMOTION_POUNCELAND once={once} {hereS} {wetS} {liveS} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
