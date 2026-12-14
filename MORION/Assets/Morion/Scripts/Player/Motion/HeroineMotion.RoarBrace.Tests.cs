using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    public static class RoarBraceTests
    {
        // HMOTION_ROARBRACE: rules (due only for a near roar when she is up and cooled down; the envelope is 0 before
        // and after, full while the roar holds, between on the way in and out; the shiver only while it roars). Hook:
        // a boss forced into its second wind raises the roar once; a roar right by her (through MonsterAI.Roared)
        // starts a brace, a far one or a self-test roar does not. Live, boss on her right: chest leans away, head tucks
        // and turns left (-), shoulders rise, a shiver runs, close to the full amounts, then it is over by its length.
        [AddonSelfTest]
        static IEnumerator RoarBraceTest(List<string> results)
        {
            bool rule = HeroineMotion.RoarBraceDue(true, false, 5f, 16f, 5f, 3f)
                        && !HeroineMotion.RoarBraceDue(false, false, 5f, 16f, 5f, 3f)
                        && !HeroineMotion.RoarBraceDue(true, true, 5f, 16f, 5f, 3f)
                        && !HeroineMotion.RoarBraceDue(true, false, 20f, 16f, 5f, 3f)
                        && !HeroineMotion.RoarBraceDue(true, false, 5f, 16f, 1f, 3f)
                        && HeroineMotion.RoarBraceEnvelope(0f, 0.15f, 1.1f, 0.5f) == 0f
                        && HeroineMotion.RoarBraceEnvelope(1.7f, 0.15f, 1.1f, 0.5f) == 0f
                        && HeroineMotion.RoarBraceEnvelope(0.6f, 0.15f, 1.1f, 0.5f) == 1f
                        && HeroineMotion.RoarBraceEnvelope(0.07f, 0.15f, 1.1f, 0.5f) > 0f && HeroineMotion.RoarBraceEnvelope(0.07f, 0.15f, 1.1f, 0.5f) < 1f
                        && HeroineMotion.RoarBraceEnvelope(1.35f, 0.15f, 1.1f, 0.5f) > 0f && HeroineMotion.RoarBraceEnvelope(1.35f, 0.15f, 1.1f, 0.5f) < 1f
                        && HeroineMotion.RoarBraceShiver(1.2f, 1.1f, 2.5f, 14f) == 0f
                        && Mathf.Abs(HeroineMotion.RoarBraceShiver(0.3f, 1.1f, 2.5f, 14f)) <= 2.5f + 1e-4f;
            float shMax = 0f;
            for (int i = 0; i < 20; i++) shMax = Mathf.Max(shMax, Mathf.Abs(HeroineMotion.RoarBraceShiver(0.05f + i * 0.01f, 1.1f, 2.5f, 14f)));
            rule &= shMax > 1f;

            // hook: a boss forced into its second wind raises the roar once
            string hook = "hook=(not judged: no calm boss)"; bool hookOk = true;
            MonsterAI boss = null;
            foreach (var a in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
            {
                var c = a.GetComponent<Combatant>();
                if (c == null || c.IsDead || a.Vanished || a.Enraged || a.GetComponent<BossPulse>() == null || a.Motion == null) continue;
                boss = a; break;
            }
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var m = ctl != null ? ctl.GetComponent<HeroineMotion>() : null;
            if (boss != null)
            {
                int r0 = MonsterAI.RoarsRaised;
                try { boss.ForceEnrageForTest(); hookOk = MonsterAI.RoarsRaised == r0 + 1; }
                finally { if (boss != null) boss.CalmForTest(); if (m != null) m.RoarBraceClearForTest(); }
                hook = $"hook={hookOk}";
            }

            if (m == null || !m.BonesFound || !m.Profile.Enabled || !m.Profile.RoarBraceEnabled || Time.timeScale < 0.05f)
            {
                bool ok0 = rule && hookOk;
                results.Add($"HMOTION_ROARBRACE no heroine/brace off or time paused (live skipped) rule={rule} {hook} {(ok0 ? "PASS" : "FAIL")}");
                yield break;
            }
            var P = m.Profile;
            const float Hold = 0.8f;
            bool hooked = false, farNo = false, testNo = false, over = false;
            float lean = 0f, tuck = 0f, turn = 0f, sh = 0f, shiver = 0f;
            try
            {
                yield return null;   // the motion hooks itself on its first step
                Vector3 right = m.RoarBraceRightForTest;
                Vector3 fwd = Vector3.Cross(right, Vector3.up);
                Vector3 feet = m.RoarBraceFeetForTest;

                m.RoarBraceClearForTest();
                int b0 = m.RoarBraces;
                MonsterAI.RoaredForTest(feet + fwd * (P.RoarBraceRadius + 4f), Hold);
                farNo = m.RoarBraces == b0 && !m.RoarBracing;
                MonsterAI.RoaredForTest(feet + right * 4f, Hold, true);   // a self-test roar is ignored
                testNo = m.RoarBraces == b0 && !m.RoarBracing;
                MonsterAI.RoaredForTest(feet + right * 4f, Hold);
                hooked = m.RoarBraces == b0 + 1 && m.RoarBracing && m.RoarBraceSide == 1f;

                float len = Hold + Mathf.Max(0.01f, P.RoarBraceOut);
                float g = Time.time, r = Time.realtimeSinceStartup;
                while (m.RoarBracing && Time.time - g < len + 0.5f && Time.realtimeSinceStartup - r < len + 5f)
                {
                    yield return null;
                    lean = Mathf.Max(lean, m.RoarBraceLeanNow); tuck = Mathf.Max(tuck, m.RoarBraceTuckNow);
                    turn = Mathf.Min(turn, m.RoarBraceTurnNow); sh = Mathf.Max(sh, m.RoarBraceShoulderNow);
                    shiver = Mathf.Max(shiver, Mathf.Abs(m.RoarBraceShiverNow));
                }
                over = !m.RoarBracing && Time.time - g <= len + 0.2f && m.RoarBraceLeanNow == 0f;
            }
            finally { if (m != null) m.RoarBraceClearForTest(); }
            bool Near(float v, float full) => full <= 0.5f || (v > full * 0.85f && v <= full + 1e-3f);
            bool pose = Near(lean, P.RoarBraceLeanDeg) && Near(tuck, P.RoarBraceTuckDeg) && Near(-turn, P.RoarBraceTurnDeg)
                        && Near(sh, P.RoarBraceShoulderDeg) && (P.RoarBraceShiverDeg <= 0.5f || shiver > P.RoarBraceShiverDeg * 0.3f);
            bool ok = rule && hookOk && hooked && farNo && testNo && pose && over;
            results.Add($"HMOTION_ROARBRACE rule={rule} {hook} hooked={hooked} farNo={farNo} testNo={testNo} pose={pose}(lean {lean:0.#} tuck {tuck:0.#} turn {turn:0.#} sh {sh:0.#} shiver {shiver:0.#}) over={over} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
