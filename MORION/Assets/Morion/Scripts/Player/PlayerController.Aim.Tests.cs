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
                Vector3 Flat(Vector3 v) { v.y = 0f; return v; }
                Vector3 to0 = Flat(slime.transform.position - ctl.transform.position);
                float a0 = Vector3.Angle(Flat(ctl.transform.forward), to0);
                Vector3 fBefore = Flat(ctl.transform.forward);
                typeof(PlayerController).GetMethod("DoAttack", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                    .Invoke(ctl, new object[] { ctl.State.ComputeStats() });
                float firstStep = Vector3.Angle(fBefore, Flat(ctl.transform.forward));   // DoAttack itself must not snap her round
                // Judge the turn against the direction she chose at the swing (the creature may hop on, or a
                // nearer one ahead may win the pick): that heading is fixed, so the residual doesn't depend on
                // where the creatures wander during the wind-up.
                var tgt = ctl.AimTarget;
                Vector3 aimDir = tgt != null ? Flat(tgt.transform.position - ctl.transform.position) : to0;
                if (aimDir.sqrMagnitude < 1e-4f) aimDir = to0;
                float Angle() => Vector3.Angle(Flat(ctl.transform.forward), aimDir);
                string picked = tgt == null ? "none" : tgt.gameObject == slime.gameObject ? "slime" : "other " + tgt.name;
                float t0 = Time.time, maxStep = 0f, prev = Angle();
                while (Time.time - t0 < PlayerController.StrikeDelay) { yield return null; float a = Angle(); maxStep = Mathf.Max(maxStep, Mathf.Abs(prev - a)); prev = a; }
                float atStrike = Angle();
                bool noSnap = firstStep < 1f, faced = atStrike < 12f;
                if (tgt == null) { ok = false; why.Add("no aim target"); }
                if (!noSnap) { ok = false; why.Add($"snap {firstStep:0}deg"); }
                if (!faced) { ok = false; why.Add($"off by {atStrike:0}deg at the strike"); }
                Vector3 toNow = Flat(slime.transform.position - ctl.transform.position);
                float drift = toNow.sqrMagnitude > 1e-4f ? Vector3.Angle(aimDir, toNow) : 0f;
                live = $"aim={picked} turn {a0:0}deg -> {atStrike:0.0}deg at strike, biggest frame step {maxStep:0}deg, slime drift {drift:0}deg";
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
