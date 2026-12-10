using UnityEngine;

namespace Morion
{
    // Headless smoke test: runs core loop logic without visible window.
    // Player build args: -batchmode -nographics -morionSelfTest
    public class PrototypeAutoTest : MonoBehaviour
    {
        void Start()
        {
            bool selfTest = false;
            foreach (var a in System.Environment.GetCommandLineArgs())
                if (a == "-morionSelfTest") selfTest = true;
            if (!selfTest) return;

            var results = new System.Collections.Generic.List<string>();
            var state = new Systems.GameState();
            var startStats = state.ComputeStats();
            // Level up check
            state.GainXP(Morion.Core.LevelCurve.XPToNext(1) + 5, out int lv);
            var afterStats = state.ComputeStats();
            results.Add($"LEVELUP lv={state.Level} gained={lv} atk {Mathf.RoundToInt(startStats.Attack)}->{Mathf.RoundToInt(afterStats.Attack)} {(lv >= 1 && afterStats.Attack > startStats.Attack ? "PASS" : "FAIL")}");
            // Save roundtrip
            bool saved = Morion.Core.SaveSystem.Save(state.ToSave(Vector3.zero));
            bool loaded = Morion.Core.SaveSystem.TryLoad(out var data);
            results.Add($"SAVE saved={saved} loaded={loaded} lvlMatch={(loaded && data.Level == state.Level)} {(saved && loaded && data.Level == state.Level ? "PASS" : "FAIL")}");
            // Skill catalog: 8 assets + unlock/damage logic
            var catalog = Resources.LoadAll<Morion.Data.SkillData>("MorionSkills");
            var caster = FindAnyObjectByType<SkillCaster>();
            int casterCount = 0;
            if (caster != null && caster.Skills != null)
                foreach (var s in caster.Skills) if (s != null) casterCount++;
            results.Add($"SKILL_ASSETS resources={catalog.Length} caster={casterCount} {(casterCount == 8 ? "PASS" : "FAIL")}");
            var defs = Morion.Data.SkillDefinitions.CreateAll();
            bool skillOk = defs.Length == 8;
            var probeStats = new Systems.GameState().ComputeStats();
            foreach (var d in defs)
            {
                bool unlockOk = Morion.Data.SkillData.IsUnlocked(d, d.RequiredLevel)
                    && (d.RequiredLevel <= 1 || !Morion.Data.SkillData.IsUnlocked(d, d.RequiredLevel - 1));
                bool dmgOk = d.Kind == Morion.Data.SkillKind.Heal || d.Kind == Morion.Data.SkillKind.Shield
                    || Morion.Data.SkillData.ComputeDamage(d, probeStats, false) > 0f;
                bool fieldsOk = d.CooldownSeconds > 0f && d.MPCost >= 0f && !string.IsNullOrEmpty(d.Id);
                Debug.Log($"[MORION-SKILLTEST] id={d.Id} slot={d.Slot} lv={d.RequiredLevel} unlock={unlockOk} dmg={dmgOk} fields={fieldsOk}");
                skillOk = skillOk && unlockOk && dmgOk && fieldsOk;
            }
            results.Add($"SKILL_DEFS all8={(skillOk ? "PASS" : "FAIL")}");
            // Job system: assets, definitions, switching (HP fraction preserved), save JobId
            var jobAssets = Resources.LoadAll<Morion.Data.JobData>("MorionJobs");
            var jobDefs = Morion.Data.JobDefinitions.CreateAll();
            var swordDef = Morion.Data.JobDefinitions.FindById(jobDefs, Morion.Data.JobDefinitions.SwordfighterId);
            var mageDef = Morion.Data.JobDefinitions.FindById(jobDefs, Morion.Data.JobDefinitions.MageId);
            bool jobDefsOk = swordDef != null && mageDef != null
                && swordDef.AllowsSkill("whirlwind") && swordDef.AllowsSkill("power_slash") && !swordDef.AllowsSkill("fireball")
                && mageDef.AllowsSkill("fireball") && mageDef.AllowsSkill("holy_light") && !mageDef.AllowsSkill("power_slash")
                && swordDef.MeleeDamageMultiplier > mageDef.MeleeDamageMultiplier
                && mageDef.MagicDamageMultiplier > swordDef.MagicDamageMultiplier;
            var jobState = new Systems.GameState();
            jobState.EnsureDefaultJob(jobDefs);
            jobState.CurrentHP = 65f; // 50% of swordfighter base HP (130)
            bool toMage = jobState.SwitchJob(mageDef);
            bool fracOk = toMage && Mathf.Approximately(jobState.CurrentHP, mageDef.BaseStats.MaxHP * 0.5f);
            var mageStats = jobState.ComputeStats();
            bool mageSave = jobState.ToSave(Vector3.zero).JobId == mageDef.Id;
            bool toSword = jobState.SwitchJob(swordDef);
            results.Add($"JOBS assets={jobAssets.Length} defsOk={jobDefsOk} switchMage={toMage} fracOk={fracOk} mageSave={mageSave} back={toSword} mageMP={Mathf.RoundToInt(mageStats.MaxMP)} {(jobAssets.Length == 2 && jobDefsOk && toMage && fracOk && mageSave && toSword ? "PASS" : "FAIL")}");
            // Boss presence (dungeon vertical slice)
            var ais = FindObjectsByType<Morion.Combat.MonsterAI>(FindObjectsInactive.Exclude);
            bool hasBoss = false;
            foreach (var ai in ais) if (ai.Data != null && ai.Data.XPReward >= 100) hasBoss = true;
            results.Add($"BOSS monsters={ais.Length} hasBoss={hasBoss} {(ais.Length >= 6 && hasBoss ? "PASS" : "FAIL")}");
            var quests = Resources.LoadAll<Morion.Data.QuestData>("Quests");
            var giver = FindAnyObjectByType<Systems.QuestGiver>();
            results.Add($"QUEST assets={quests.Length} giver={(giver != null ? "yes" : "no")} {(quests.Length == 1 && giver != null ? "PASS" : "FAIL")}");
            bool swordOk = false;
            foreach (var t in FindObjectsByType<Transform>(FindObjectsInactive.Include))
                if (t.name == "EquipSwordHD") { swordOk = t.gameObject.activeInHierarchy; break; }
            results.Add($"SWORD attached={(swordOk ? "yes" : "no")} {(swordOk ? "PASS" : "FAIL")}");
            foreach (var r in results) Debug.Log($"[MORION-SELFTEST] {r}");
            bool allPass = results.TrueForAll(r => r.EndsWith("PASS"));
            Debug.Log($"[MORION-SELFTEST] OVERALL {(allPass ? "PASS" : "FAIL")}");
            if (Application.isBatchMode) Application.Quit(allPass ? 0 : 1);
        }
    }
}
