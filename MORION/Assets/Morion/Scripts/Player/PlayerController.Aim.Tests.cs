using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Player
{
    public static class PlayerAimTests
    {
        // HMOTION_AIM: the aim cost prefers a creature ahead over a slightly nearer one behind (weight 0.6), and
        // weight 0 is the old nearest rule. Live: stood 1.6 m from a slime but facing 120 deg away, a swing
        // turns her to it over a few frames (no one-frame snap) and she faces it by the time the blade lands.
        // Her place, facing and HP are put back after.
        [AddonSelfTest]
        static IEnumerator AimTest(List<string> results)
        {
            bool ok = true; var why = new List<string>();
            Vector3 fwd = Vector3.forward;
            float ahead = PlayerController.AimCost(fwd, new Vector3(0f, 0f, 2f), 0.6f);
            float behind = PlayerController.AimCost(fwd, new Vector3(0f, 0f, -1.6f), 0.6f);
            if (!(ahead < behind)) { ok = false; why.Add($"front {ahead:0.00} vs back {behind:0.00}"); }
            if (!(PlayerController.AimCost(fwd, new Vector3(0f, 0f, -1.6f), 0f) < PlayerController.AimCost(fwd, new Vector3(0f, 0f, 2f), 0f))) { ok = false; why.Add("nearest rule"); }

            var ctl = Object.FindAnyObjectByType<PlayerController>();
            Morion.Combat.MonsterAI slime = null;
            foreach (var ai in Object.FindObjectsByType<Morion.Combat.MonsterAI>(FindObjectsInactive.Exclude))
                if (ai.Data != null && ai.Data.Id == "slime" && !ai.GetComponent<Morion.Combat.Combatant>().IsDead) { slime = ai; break; }
            string live = "no heroine/slime";
            var P = Data.HeroineMotionProfile.LoadOrDefault();
            if (ctl != null && slime != null && P.AimTurnRate > 0f && !Morion.MenuState.AnyOpen)
            {
                var cc = ctl.GetComponent<CharacterController>();
                var me = ctl.GetComponent<Morion.Combat.Combatant>();
                float hp = me != null ? me.HP : 0f;
                Vector3 home = ctl.transform.position; Quaternion homeRot = ctl.transform.rotation;
                // wait out any cooldown so the swing starts now
                float tw = Time.realtimeSinceStartup;
                while ((ctl.AttackCooldownRemaining > 0f || ctl.IsDodging) && Time.realtimeSinceStartup - tw < 2f) yield return null;
                Vector3 toward = Vector3.forward;
                Vector3 spot = slime.transform.position - toward * 1.6f;
                if (cc != null) cc.enabled = false;
                ctl.transform.SetPositionAndRotation(spot, Quaternion.LookRotation(Quaternion.Euler(0f, 120f, 0f) * toward));
                if (cc != null) cc.enabled = true;
                yield return null;
                float Angle()
                {
                    Vector3 to = slime.transform.position - ctl.transform.position; to.y = 0f;
                    Vector3 f = ctl.transform.forward; f.y = 0f;
                    return to.sqrMagnitude < 1e-4f ? 0f : Vector3.Angle(f, to);
                }
                float a0 = Angle();
                typeof(PlayerController).GetMethod("DoAttack", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                    .Invoke(ctl, new object[] { ctl.State.ComputeStats() });
                float firstStep = Mathf.Abs(a0 - Angle());   // DoAttack itself must not snap her round
                float t0 = Time.time, maxStep = 0f, prev = Angle();
                while (Time.time - t0 < PlayerController.StrikeDelay) { yield return null; float a = Angle(); maxStep = Mathf.Max(maxStep, Mathf.Abs(prev - a)); prev = a; }
                float atStrike = Angle();
                bool noSnap = firstStep < 1f, faced = atStrike < 12f;
                if (!noSnap) { ok = false; why.Add($"snap {firstStep:0}deg"); }
                if (!faced) { ok = false; why.Add($"off by {atStrike:0}deg at the strike"); }
                live = $"turn {a0:0}deg -> {atStrike:0.0}deg at strike, biggest frame step {maxStep:0}deg";
                yield return new WaitForSeconds(0.3f);
                if (cc != null) cc.enabled = false;
                ctl.transform.SetPositionAndRotation(home, homeRot);
                if (cc != null) cc.enabled = true;
                if (me != null) me.SetHealth(hp, me.MaxHP);
                slime.Respawn();
            }
            results.Add($"HMOTION_AIM front={ahead:0.00} back={behind:0.00} {live} " + (ok ? "PASS" : string.Join(",", why) + " FAIL"));
        }
    }
}
