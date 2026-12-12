using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Systems;

namespace Morion.Player
{
    public static class LookThreatTests
    {
        // HMOTION_LOOKTHREAT: an attacking monster twice as far still out-scores an idle one, nothing changes when
        // off or not attacking; the head speeds up only on an attacker; live: with a monster in her look range made
        // to attack, a fresh scan picks an attacking monster and the head uses the faster smoothing.
        [AddonSelfTest]
        static IEnumerator LookThreatTest(List<string> results)
        {
            float near = HeroineMotion.ThreatScoreOf(2f, false, true, 0.35f);
            float farThreat = HeroineMotion.ThreatScoreOf(4f, true, true, 0.35f);
            bool rule = farThreat < near && Mathf.Approximately(HeroineMotion.ThreatScoreOf(4f, true, false, 0.35f), 4f)
                && Mathf.Approximately(HeroineMotion.ThreatScoreOf(4f, false, true, 0.35f), 4f)
                && Mathf.Approximately(HeroineMotion.ThreatSmoothingOf(6f, true, true, 1.8f), 10.8f)
                && Mathf.Approximately(HeroineMotion.ThreatSmoothingOf(6f, false, true, 1.8f), 6f)
                && Mathf.Approximately(HeroineMotion.ThreatSmoothingOf(6f, true, true, 0.5f), 6f);

            var hm = Object.FindAnyObjectByType<HeroineMotion>();
            if (hm == null || hm.Profile == null || !hm.Profile.LookEnabled || !hm.Profile.LookThreatEnabled)
            {
                results.Add($"HMOTION_LOOKTHREAT no heroine or off (live not judged) rule={rule} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            var P = hm.Profile;
            var hb = hm.GetComponent<Combatant>();
            MonsterAI pick = null;
            float pickD = float.MaxValue;
            foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
            {
                var c = ai.GetComponent<Combatant>();
                if (ai.Vanished || c == null || c.IsDead) continue;
                Vector3 d = ai.transform.position - hm.transform.position; d.y = 0f;
                float yaw = Vector3.Angle(hm.transform.forward, d);
                if (d.magnitude > P.LookMonsterRange - 0.5f || yaw > P.LookMaxTargetAngle - 10f) continue;
                if (d.magnitude < pickD) { pickD = d.magnitude; pick = ai; }
            }
            if (pick == null || (hb != null && hb.IsDead))
            {
                results.Add($"HMOTION_LOOKTHREAT no monster in her look range (live not judged) rule={rule} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            pick.ForceAttackForTest();
            bool scanned = hm.ScanLookForTest();
            var tgt = hm.LookTarget;
            var tai = tgt != null ? tgt.GetComponent<MonsterAI>() : null;
            bool picked = tai != null && tai.Attacking;
            yield return null;
            bool interfered = !pick.Attacking || pick.Vanished || (hb != null && hb.IsDead);
            bool snap = !hm.LookingAtThreat || hm.LookSmoothingNow >= P.LookSmoothing * Mathf.Max(1f, P.LookThreatSnapMul) - 1e-3f;
            bool judged = scanned && !interfered;
            bool live = !judged || (picked && snap);
            bool ok = rule && live;
            string note = !scanned ? " (kill hold, not judged)" : interfered ? " (interfered, not judged)" : "";
            results.Add($"HMOTION_LOOKTHREAT rule={rule} dist={pickD:0.0} picked={picked} watching={hm.LookingAtThreat} "
                + $"smooth={hm.LookSmoothingNow:0.0}/{P.LookSmoothing:0.0}{note} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
