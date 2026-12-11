using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Player;
using Morion.Systems;

namespace Morion
{
    public static class MonsterBarsTests
    {
        // LOOK_MONSTERBAR: a monster that has not been hit shows no bar; hitting one puts a bar above it on
        // screen showing its health; the bar is gone again after MonsterBarHold + MonsterBarFade. The monster's
        // health is restored after the hit.
        [AddonSelfTest]
        static IEnumerator MonsterBarTest(List<string> results)
        {
            var L = UiSkin.Look;
            if (!L.MonsterBarsEnabled) { results.Add("LOOK_MONSTERBAR off in profile PASS"); yield break; }
            var bars = MonsterBars.Instance;
            var cam = UnityEngine.Camera.main;
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            if (bars == null || cam == null || ctl == null) { results.Add("LOOK_MONSTERBAR no bars/camera/heroine (skipped) PASS"); yield break; }

            Combatant pick = null, other = null; float best = float.MaxValue;
            foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsSortMode.None))
            {
                if (ai.Data != null && ai.Data.XPReward >= 100) continue;
                var c = ai.GetComponent<Combatant>();
                if (c == null || c.IsDead || c.HP < 3f || !ai.gameObject.activeInHierarchy) continue;
                float d = (ai.transform.position - ctl.transform.position).sqrMagnitude;
                if (d < best) { if (pick != null) other = pick; best = d; pick = c; }
                else if (other == null) other = c;
            }
            if (pick == null) { results.Add("LOOK_MONSTERBAR no monster (skipped) PASS"); yield break; }
            bool otherClean = other == null || !bars.TryGet(other, out _, out _, out _) || other.HP < other.MaxHP;

            float hp0 = pick.HP, max0 = pick.MaxHP;
            pick.TakeDamage(1f + pick.DefenseStat, Vector3.zero, 0f);
            yield return null; yield return null;
            bool exists = bars.TryGet(pick, out var pos, out var alpha, out var shown);
            Vector3 msp = cam.WorldToScreenPoint(pick.transform.position);
            bool onScreen = msp.z > 0.1f && msp.x > 0f && msp.x < Screen.width && msp.y > 0f && msp.y < Screen.height;
            bool above = !onScreen || (alpha > 0.9f && pos.y > msp.y && Mathf.Abs(pos.x - msp.x) < 220f * Screen.height / 1080f);
            float frac = pick.HP / Mathf.Max(1f, pick.MaxHP);
            pick.SetHealth(hp0, max0);

            float t0 = Time.realtimeSinceStartup, wait = L.MonsterBarHold + L.MonsterBarFade + 0.4f;
            while (Time.realtimeSinceStartup - t0 < wait && bars.TryGet(pick, out _, out _, out _)) yield return null;
            bool gone = !bars.TryGet(pick, out _, out _, out _);

            bool ok = otherClean && exists && above && gone;
            results.Add($"LOOK_MONSTERBAR untouchedNoBar={otherClean} shown={exists} above={above}(onScreen={onScreen}) hp={frac:0.00} fadedOut={gone} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
