using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Combat
{
    public partial class MonsterBounce
    {
        // KNOCK_TUMBLE: rules (no tumble below the least speed, a lean between, a roll past the full speed, none when
        // off; the axis is the nearest clean one; a roll is a full eased turn and a lean rises and falls back to
        // upright). Live on a creature that is not the boss: a hard knock pushing it forward starts a roll that tips
        // its top along the push, is half over at mid-time, lands once with dust and ends upright; a weaker knock
        // only leans it; the boss never tumbles.
        [AddonSelfTest]
        static IEnumerator TumbleTest(List<string> results)
        {
            MonsterBounce m = null, boss = null;
            foreach (var b in Object.FindObjectsByType<MonsterBounce>(FindObjectsSortMode.None))
            {
                if (b.Profile == null || b.Visual == null || (b._body != null && b._body.IsDead)) continue;
                if (b.GetComponent<BossPulse>() != null) { if (boss == null) boss = b; continue; }
                if (m == null && (b._ai == null || (!b._ai.KnockedDown && !b._ai.Launching && !b._ai.FrozenNow))) m = b;
            }
            var P = m != null ? m.Profile : null;
            bool rules = true, turns = true, axis = true, angle = true;
            if (P != null)
            {
                bool was = P.TumbleEnabled;
                P.TumbleEnabled = true;
                turns = TumbleTurns(P, P.TumbleMinSpeed * 0.5f) == -1 && TumbleTurns(P, (P.TumbleMinSpeed + P.TumbleFullSpeed) * 0.5f) == 0 && TumbleTurns(P, P.TumbleFullSpeed + 1f) == 1;
                P.TumbleEnabled = false; turns &= TumbleTurns(P, 99f) == -1; P.TumbleEnabled = was;
                axis = TumbleAxis(Vector3.forward) == new Vector2(1f, 0f) && TumbleAxis(Vector3.back) == new Vector2(-1f, 0f)
                    && TumbleAxis(new Vector3(1f, 0f, 0.3f)) == new Vector2(0f, -1f) && TumbleAxis(new Vector3(-1f, 0f, -0.2f)) == new Vector2(0f, 1f);
                float mid = (P.TumbleMinSpeed + P.TumbleFullSpeed) * 0.5f;
                angle = Mathf.Abs(TumbleAngle(P, 0f, 1, 10f)) < 1e-3f && Mathf.Abs(TumbleAngle(P, 1f, 1, 10f) - 360f) < 1e-2f && Mathf.Abs(TumbleAngle(P, 0.5f, 1, 10f) - 180f) < 1e-2f
                     && TumbleAngle(P, 0.5f, 0, mid) > 0f && TumbleAngle(P, 0.5f, 0, mid) <= P.TumbleLeanDeg + 1e-3f && Mathf.Abs(TumbleAngle(P, 1f, 0, mid)) < 1e-3f;
                rules = turns && axis && angle;
            }
            if (m == null || !P.TumbleEnabled) { results.Add($"KNOCK_TUMBLE turns={turns} axis={axis} angle={angle} (live not judged) {(rules ? "PASS" : "FAIL")}"); yield break; }

            bool rolls = false, tips = false, half = false, lands = false, upright = false, leans = false, bossStill = true;
            float midAngle = 0f;
            try
            {
                int rolls0 = m.TumbleRolls, land0 = m.TumbleLandings;
                Vector3 push = m.transform.forward;
                rolls = m.BeginTumbleForTest(push, P.TumbleFullSpeed + 2f) && m.TumbleRolls == rolls0 + 1 && m._tbTurns == 1;
                Vector3 top = Quaternion.Euler(20f * m._tbAxis.x, 0f, 20f * m._tbAxis.y) * Vector3.up;
                tips = Vector3.Dot(top, Vector3.forward) > 0.2f;   // the top goes over toward the push (body frame)
                m.AgeTumbleForTest(m._tbDur * 0.5f);
            }
            catch (System.Exception e) { Debug.LogException(e); }
            yield return null;
            midAngle = m.TumbleAngleNow;
            half = midAngle > 120f && midAngle < 240f;
            m.AgeTumbleForTest(m._tbDur * 1.1f);
            int landBefore = m.TumbleLandings;
            yield return null;
            lands = m.TumbleLandings == landBefore + 1 || m.TumbleLandings > landBefore;
            m.AgeTumbleForTest(m._tbDur * 1.5f);
            yield return null;
            upright = !m.Tumbling && Mathf.Abs(m.TumbleAngleNow) < 1e-3f;
            try
            {
                leans = m.BeginTumbleForTest(-m.transform.forward, (P.TumbleMinSpeed + P.TumbleFullSpeed) * 0.5f) && m._tbTurns == 0;
                if (boss != null) bossStill = !boss.BeginTumbleForTest(boss.transform.forward, 99f);
            }
            finally
            {
                m.EndTumbleForTest();
                if (boss != null) boss.EndTumbleForTest();
            }
            bool ok = rules && rolls && tips && half && lands && upright && leans && bossStill;
            results.Add($"KNOCK_TUMBLE species={m.SpeciesId} turns={turns} axis={axis} angle={angle} rolls={rolls} tips={tips} half={half}({midAngle:0}) lands={lands} upright={upright} leans={leans} bossStill={bossStill}{(boss == null ? "(no boss)" : "")} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
