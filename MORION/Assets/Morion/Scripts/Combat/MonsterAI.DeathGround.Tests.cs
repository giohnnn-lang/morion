using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Combat
{
    public static class MonsterDeathGroundTests
    {
        // LOOK_DEATHGROUND: the defeat dust takes the profile colour of soil / stone / wood; live: a monster
        // defeated in the middle of a pond splashes (a ring, no dust), and one defeated where it stands reports
        // the ground under it (with a grass ripple when that is grass). Both are brought back with Respawn().
        [AddonSelfTest]
        static IEnumerator DeathGroundTest(List<string> results)
        {
            var L = Morion.UiSkin.Look;
            bool colours = MonsterAI.DeathDustFor(L, StepSurface.Soil) == L.DeathDustColor
                && MonsterAI.DeathDustFor(L, StepSurface.Stone) == L.DeathStoneDustColor
                && MonsterAI.DeathDustFor(L, StepSurface.Wood) == L.DeathWoodDustColor;

            MonsterAI pick = null;
            foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsSortMode.None))
            {
                var c = ai.GetComponent<Combatant>();
                if (ai.isActiveAndEnabled && !ai.Vanished && c != null && !c.IsDead && ai.Data != null && ai.Data.XPReward < 100) { pick = ai; break; }
            }
            if (pick == null || HitFeedback.Instance == null || !L.DeathGroundEnabled)
            {
                results.Add($"LOOK_DEATHGROUND no monster/feedback (live skipped) colours={colours} {(colours ? "PASS" : "FAIL")}");
                yield break;
            }
            var body = pick.GetComponent<Combatant>();
            var cc = pick.GetComponent<CharacterController>();

            // 1) where it stands
            Vector3 here = pick.transform.position;
            string wantHere = Wading.InWater(here) && Wading.Instance != null ? "water" : StepSurfaces.At(here, pick.transform).ToString();
            body.TakeDamage(99999f, Vector3.zero, 0f);
            float t0 = Time.realtimeSinceStartup;
            while (!pick.Vanished && Time.realtimeSinceStartup - t0 < 3f) yield return null;
            bool hereOk = pick.Vanished && pick.LastDeathGround == wantHere && (!pick.LastDeathOnGrass || pick.LastDeathRipple || L.DeathGrassBend <= 0f || GrassField.WaveBendNow >= L.DeathGrassBend);
            string hereS = $"here={pick.LastDeathGround}/{wantHere} grass={pick.LastDeathOnGrass} ripple={pick.LastDeathRipple} dust={pick.LastDeathDust}";
            pick.Respawn();
            yield return null;

            // 2) in a pond
            string wetS = "no pond (not judged)"; bool wetOk = true;
            var w = Wading.Instance;
            var D = LookDirector.Instance != null && LookDirector.Instance.Data != null ? LookDirector.Instance.Data : L;
            Data.PondSpec pond = null;
            if (D.Ponds != null) foreach (var p in D.Ponds) if (p != null) { pond = p; break; }
            if (w != null && pond != null && L.WadeEnabled && !body.IsDead)
            {
                Vector3 centre = new Vector3(pond.Center.x, 0f, pond.Center.y);
                centre.y = WaterPonds.GroundHeight(centre.x, centre.z, out float h) ? h : here.y;
                if (cc != null) cc.enabled = false;
                pick.transform.position = centre;
                if (cc != null) cc.enabled = true;
                int r0 = w.RingsMade;
                body.TakeDamage(99999f, Vector3.zero, 0f);
                t0 = Time.realtimeSinceStartup;
                while (!pick.Vanished && Time.realtimeSinceStartup - t0 < 3f) yield return null;
                wetOk = pick.Vanished && pick.LastDeathGround == "water" && pick.LastDeathDust == 0 && w.RingsMade > r0;
                wetS = $"pond={pick.LastDeathGround} dust={pick.LastDeathDust} rings+={w.RingsMade - r0}";
                pick.Respawn();
                yield return null;
            }
            bool ok = colours && hereOk && wetOk;
            results.Add($"LOOK_DEATHGROUND colours={colours} {hereS} {wetS} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
