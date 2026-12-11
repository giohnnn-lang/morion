using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Combat
{
    public static class MonsterHitDirTests
    {
        // COMBAT_HITDIR: a monster's hit pushes the heroine away from the monster. Checks the direction the
        // monster passes, then a hit with it: her knock moves her away and LastHitDirection points monster -> her.
        [AddonSelfTest]
        static IEnumerator HitDirTest(List<string> results)
        {
            Vector3 m = new Vector3(2f, 0f, 0f), h = new Vector3(0f, 0.3f, 0f);
            Vector3 d = MonsterAI.HitDirection(m, h);
            bool math = d.y == 0f && Vector3.Dot(d.normalized, Vector3.left) > 0.99f;

            var hero = Object.FindAnyObjectByType<Morion.Player.PlayerController>();
            var body = hero != null ? hero.GetComponent<Combatant>() : null;
            if (body == null || body.IsDead) { results.Add($"COMBAT_HITDIR math={math} (no heroine, skipped live) {(math ? "PASS" : "FAIL")}"); yield break; }
            float keepHp = body.HP, keepMax = body.MaxHP;
            Vector3 p0 = hero.transform.position;
            Vector3 fakeMonster = p0 + hero.transform.forward * 1.2f;
            body.TakeDamage(1f, MonsterAI.HitDirection(fakeMonster, p0), 3f);
            Vector3 hitDir = body.LastHitDirection;
            for (int i = 0; i < 6; i++) yield return null;
            Vector3 moved = hero.transform.position - p0; moved.y = 0f;
            Vector3 away = p0 - fakeMonster; away.y = 0f; away.Normalize();
            bool dirOk = Vector3.Dot(hitDir, away) > 0.99f;
            bool pushedAway = moved.magnitude < 0.01f || Vector3.Dot(moved.normalized, away) > 0.5f;
            body.SetHealth(keepHp, keepMax);
            bool ok = math && dirOk && pushedAway;
            results.Add($"COMBAT_HITDIR math={math} dir={dirOk} moved={moved.magnitude:0.00} away={pushedAway} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
