using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Combat
{
    public static class CombatEvadeTests
    {
        // COMBAT_EVADE: an evade window makes TryEvade answer yes (and count it) only while it is open (EndEvade
        // closes it at once); the heroine's dodge opens it for DodgeEvadeSeconds; a bite that lands while it is
        // open does no damage (MonsterAI checks TryEvade before TakeDamage). The heroine's place and HP are put back.
        [AddonSelfTest]
        static IEnumerator EvadeTest(List<string> results)
        {
            var why = new List<string>();
            var go = new GameObject("EvadeTestDummy");
            go.transform.position = new Vector3(0f, -400f, 0f);
            var c = go.AddComponent<Combatant>();
            c.Init(10f, 0f);
            if (c.TryEvade()) why.Add("closed window evaded");
            c.Evade(0.2f);
            bool open = c.Evading && c.TryEvade();
            if (!open || c.Evaded != 1) why.Add($"open={open} n={c.Evaded}");
            float t0 = Time.time;
            while (Time.time - t0 < 0.3f) yield return null;
            if (c.TryEvade()) why.Add("window did not close");
            c.Evade(1f); c.EndEvade();
            if (c.TryEvade()) why.Add("EndEvade did not close");
            Object.Destroy(go);

            string live = "no heroine (skipped)";
            var P = Morion.Data.HeroineMotionProfile.LoadOrDefault();
            var ctl = Object.FindAnyObjectByType<Morion.Player.PlayerController>();
            var me = ctl != null ? ctl.GetComponent<Combatant>() : null;
            if (ctl != null && me != null && !me.IsDead && P.DodgeEvadeSeconds > 0.01f && !Morion.MenuState.AnyOpen)
            {
                float tw = Time.realtimeSinceStartup;
                while ((ctl.DodgeCooldownRemaining > 0f || ctl.IsDodging) && Time.realtimeSinceStartup - tw < 2f) yield return null;
                Vector3 home = ctl.transform.position;
                float hp = me.HP;
                bool started = ctl.TryStartDodge(ctl.transform.forward);
                bool evadingNow = me.Evading;
                int n0 = me.Evaded;
                // what a monster bite does inside the window
                bool missed = me.TryEvade();
                float hpAfter = me.HP;
                float tc = Time.time;
                while (Time.time - tc < P.DodgeEvadeSeconds + 0.12f) yield return null;
                bool closedAfter = !me.Evading;
                if (!started || !evadingNow || !missed || me.Evaded != n0 + 1 || hpAfter < hp - 0.01f || !closedAfter)
                    why.Add("live");
                live = $"started={started} evading={evadingNow} missed={missed} hp {hp:0}->{hpAfter:0} closedAfter={closedAfter}";
                var cc = ctl.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                ctl.transform.position = home;
                if (cc != null) cc.enabled = true;
            }
            bool ok = why.Count == 0;
            results.Add($"COMBAT_EVADE {(ok ? "window ok" : string.Join(",", why))} live {live} window={P.DodgeEvadeSeconds:0.00} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
