using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion
{
    public static class SkillHotbarTests
    {
        // LOOK_HOTBAR: casting a skill on cooldown is refused and its slot shakes; when the cooldown ends the
        // slot pops bigger and glows, then both settle; a press dips the slot below its size and it springs
        // back. Uses a skill her current job can use at her level; the cooldown is set directly (no cast).
        [AddonSelfTest]
        static IEnumerator HotbarTest(List<string> results)
        {
            var L = UiSkin.Look;
            if (!L.HotbarJuice) { results.Add("LOOK_HOTBAR off in profile PASS"); yield break; }
            var caster = Object.FindAnyObjectByType<SkillCaster>();
            var ctl = Object.FindAnyObjectByType<Morion.Player.PlayerController>();
            if (caster == null || ctl == null || ctl.State == null || caster.Skills == null || caster.HotbarSlotCount == 0)
            { results.Add("LOOK_HOTBAR no hotbar (skipped) PASS"); yield break; }

            var st = ctl.State;
            int idx = -1;
            for (int i = 0; i < caster.Skills.Length; i++)
            {
                var s = caster.Skills[i];
                if (SkillData.IsUnlocked(s, st.Level) && (st.CurrentJob == null || st.CurrentJob.AllowsSkill(s)) && caster.CooldownRemaining(s) <= 0f) { idx = i; break; }
            }
            if (idx < 0) { results.Add("LOOK_HOTBAR no usable skill (skipped) PASS"); yield break; }
            var skill = caster.Skills[idx];

            caster.SetCooldownForTest(skill, 0.5f);
            yield return null; yield return null;   // the bar sees the cooldown start
            int pops0 = caster.ReadyPops;
            bool refused = !caster.TryCast(skill);
            yield return null;
            bool shook = caster.HotbarShaking(idx);

            float t0 = Time.realtimeSinceStartup;
            while (caster.ReadyPops == pops0 && Time.realtimeSinceStartup - t0 < 1.5f) yield return null;
            bool popped = caster.ReadyPops == pops0 + 1;
            yield return null;
            bool big = caster.HotbarScale(idx) > 1.03f, glow = caster.HotbarGlowing(idx);
            t0 = Time.realtimeSinceStartup;
            while ((caster.HotbarGlowing(idx) || Mathf.Abs(caster.HotbarScale(idx) - 1f) > 0.01f) && Time.realtimeSinceStartup - t0 < 1.5f) yield return null;
            bool settled = !caster.HotbarGlowing(idx) && Mathf.Abs(caster.HotbarScale(idx) - 1f) <= 0.01f;

            caster.HotbarPress(idx);
            yield return null;
            bool dipped = caster.HotbarScale(idx) < 0.97f;
            t0 = Time.realtimeSinceStartup;
            while (Mathf.Abs(caster.HotbarScale(idx) - 1f) > 0.01f && Time.realtimeSinceStartup - t0 < 1f) yield return null;
            bool back = Mathf.Abs(caster.HotbarScale(idx) - 1f) <= 0.01f;

            bool ok = refused && shook && popped && big && glow && settled && dipped && back;
            results.Add($"LOOK_HOTBAR refused={refused} shake={shook} pop={popped} big={big} glow={glow} settled={settled} press={dipped} back={back} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
