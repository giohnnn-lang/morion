using System.IO;
using UnityEngine;

namespace Morion
{
    // Headless smoke test: runs core loop logic without visible window.
    // Player build args: -batchmode -nographics -morionSelfTest
    public class PrototypeAutoTest : MonoBehaviour
    {
        System.Collections.IEnumerator Start()
        {
            bool selfTest = false;
            string shotsDir = null;
            string playDir = null;
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "-morionSelfTest") selfTest = true;
                if (args[i] == "-morionShots" && i + 1 < args.Length) shotsDir = args[i + 1];
                if (args[i] == "-morionPlaytest" && i + 1 < args.Length) playDir = args[i + 1];
            }
            if (playDir != null) { yield return null; yield return Playtest(playDir); Application.Quit(0); yield break; }
            if (System.Array.IndexOf(args, "-morionBench") >= 0) { yield return null; yield return RuntimeShots.Benchmark(); Application.Quit(0); yield break; }
            if (shotsDir != null) { yield return null; yield return RuntimeShots.DeathSequence(shotsDir); Application.Quit(0); yield break; }
            if (!selfTest) yield break;
            yield return null; // let PlayerController.Start -> GameLoop.Init run first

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
            var archerDef = Morion.Data.JobDefinitions.FindById(jobDefs, Morion.Data.JobDefinitions.ArcherId);
            bool jobDefsOk = swordDef != null && mageDef != null && archerDef != null
                && swordDef.AllowsSkill("whirlwind") && swordDef.AllowsSkill("power_slash") && !swordDef.AllowsSkill("fireball")
                && mageDef.AllowsSkill("fireball") && mageDef.AllowsSkill("holy_light") && !mageDef.AllowsSkill("power_slash")
                && archerDef.AllowsSkill("multi_shot") && archerDef.AllowsSkill("shadow_strike") && !archerDef.AllowsSkill("whirlwind") && !archerDef.AllowsSkill("holy_light")
                && swordDef.MeleeDamageMultiplier > mageDef.MeleeDamageMultiplier
                && mageDef.MagicDamageMultiplier > swordDef.MagicDamageMultiplier
                && archerDef.BasicAttackMultiplier > swordDef.BasicAttackMultiplier
                && archerDef.BaseStats.AttackSpeed > swordDef.BaseStats.AttackSpeed
                && archerDef.RequiredLevel == 3;
            var jobState = new Systems.GameState();
            jobState.EnsureDefaultJob(jobDefs);
            jobState.CurrentHP = 65f; // 50% of swordfighter base HP (130)
            bool archerLocked = !jobState.SwitchJob(archerDef); // Lv.1: required level not met
            bool toMage = jobState.SwitchJob(mageDef);
            bool fracOk = toMage && Mathf.Approximately(jobState.CurrentHP, mageDef.BaseStats.MaxHP * 0.5f);
            var mageStats = jobState.ComputeStats();
            bool mageSave = jobState.ToSave(Vector3.zero).JobId == mageDef.Id;
            bool toSword = jobState.SwitchJob(swordDef);
            jobState.Level = 3;
            bool toArcher = jobState.SwitchJob(archerDef);
            bool archerSave = toArcher && jobState.ToSave(Vector3.zero).JobId == archerDef.Id;
            bool archerFast = toArcher && jobState.ComputeStats().AttackSpeed > swordDef.BaseStats.AttackSpeed;
            results.Add($"JOBS assets={jobAssets.Length} defsOk={jobDefsOk} lockLv3={archerLocked} switchMage={toMage} fracOk={fracOk} mageSave={mageSave} back={toSword} toArcher={toArcher} archerSave={archerSave} archerFast={archerFast} mageMP={Mathf.RoundToInt(mageStats.MaxMP)} {(jobAssets.Length == 3 && jobDefsOk && archerLocked && toMage && fracOk && mageSave && toSword && toArcher && archerSave && archerFast ? "PASS" : "FAIL")}");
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
            VisualAlignTest(results);
            ItemTests(results);
            KillRewardTest(results);
            yield return FeelTest(results);
            yield return DeathTest(results);
            yield return CombatTimingTest(results);
            yield return PlayerDeathTest(results);
            yield return NpcIdleTest(results);
            IconTest(results);
            PartTintTest(results);
            ShopTest(results);
            LootFxTest(results);
            AnimTest(results);
            SfxTest(results);
            PauseTest(results);
            BgmTest(results);
            yield return MinimapTest(results);
            yield return BossBarTest(results);
            DustTest(results);
            yield return MotionTest(results);
            yield return MonsterMotionTest(results);
            yield return SkillFxTest(results);
            WindTest(results);
            SkyTest(results);
            PotionTest(results);
            EnhanceTest(results);
            CodexTest(results);
            DayNightTest(results);
            WeatherTest(results);
            WestZoneTest(results);
            VolumeTest(results);
            yield return Systems.AddonSelfTests.RunAll(results); // feature-local tests ([AddonSelfTest])
            foreach (var r in results) Debug.Log($"[MORION-SELFTEST] {r}");
            bool allPass = results.TrueForAll(r => r.EndsWith("PASS"));
            Debug.Log($"[MORION-SELFTEST] OVERALL {(allPass ? "PASS" : "FAIL")}");
            if (Application.isBatchMode) Application.Quit(allPass ? 0 : 1);
        }

        static string Verdict(bool ok) => ok ? "PASS" : "FAIL";

        // Automated playtest (-morionPlaytest <dir>): drives the real controller with virtual input,
        // captures world + HUD frames for feel/layout review. Run: player -batchmode (no window).
        static System.Collections.IEnumerator Playtest(string dir)
        {
            var ctl = FindAnyObjectByType<Player.PlayerController>();
            var caster = FindAnyObjectByType<SkillCaster>();
            if (ctl == null) { Debug.LogError("[PLAY] no player"); yield break; }
            Directory.CreateDirectory(dir);
            ShotUI(dir, "hud_1080", 1920, 1080);
            ShotUI(dir, "hud_720", 1280, 720);

            yield return new WaitForSeconds(0.5f);
            Debug.Log(Morion.Systems.GroundingProbe.Report("idle", ctl.transform));
            // Walk forward 2s (measured speed), then sprint 1s.
            ctl.VirtualMoveActive = true;
            ctl.VirtualMoveDir = Vector3.forward;
            Vector3 p0 = ctl.transform.position;
            float t0 = Time.realtimeSinceStartup;
            yield return new WaitForSeconds(1f);
            RuntimeShots.Shot(dir, "walk_a");
            for (int i = 0; i < 6; i++)
            {
                yield return new WaitForSeconds(0.18f);
                RuntimeShots.Shot(dir, $"walk_f{i}");
                Debug.Log(Morion.Systems.GroundingProbe.Report($"walk_f{i}", ctl.transform));
            }
            foreach (var ai in FindObjectsByType<Combat.MonsterAI>(FindObjectsInactive.Exclude))
                Debug.Log(Morion.Systems.GroundingProbe.Report("monster_" + ai.name, ai.transform));
            RuntimeShots.Shot(dir, "walk_b");
            Vector3 p1 = ctl.transform.position;
            float walkElapsed = Time.realtimeSinceStartup - t0;
            float walkSpeed = new Vector2(p1.x - p0.x, p1.z - p0.z).magnitude / Mathf.Max(0.01f, walkElapsed);
            ctl.VirtualSprint = true;
            Vector3 p2 = ctl.transform.position; float t2 = Time.realtimeSinceStartup;
            yield return new WaitForSeconds(1f);
            RuntimeShots.Shot(dir, "sprint_a");
            Vector3 p3 = ctl.transform.position;
            float sprintSpeed = new Vector2(p3.x - p2.x, p3.z - p2.z).magnitude / Mathf.Max(0.01f, Time.realtimeSinceStartup - t2);
            ctl.VirtualSprint = false;
            ctl.VirtualMoveDir = Vector3.zero;
            ctl.VirtualMoveActive = false;
            yield return new WaitForSeconds(0.6f);

            ctl.TryStartDodge(ctl.transform.forward);
            yield return null;
            RuntimeShots.Shot(dir, "dodge");
            yield return new WaitForSeconds(0.5f);
            ctl.DebugJump();
            yield return new WaitForSeconds(0.3f);
            RuntimeShots.Shot(dir, "jump");
            // R1 double jump: midair second jump with the cyan wind ring under her feet.
            if (ctl.State != null)
            {
                bool hadDj = ctl.State.HasAbility(Morion.Systems.MovementAbility.DoubleJump);
                ctl.State.LearnAbility(Morion.Systems.MovementAbility.DoubleJump);
                ctl.TryDoubleJump();
                yield return new WaitForSeconds(0.08f);
                ShotUI(dir, "double_jump", 1280, 720);
                if (!hadDj) ctl.State.UnlockedAbilities.Remove(Morion.Systems.MovementAbility.DoubleJump);
                // R1 wall run on a temporary slab: photographed mid-run (lean into the wall + sparks)
                yield return new WaitForSeconds(0.9f);
                var wl = new Morion.Player.PlayerAbilitiesTests.WallLive { OnRunning = () => ShotUI(dir, "wall_run", 1280, 720) };
                var wr = Morion.Player.PlayerAbilitiesTests.LiveWallRun(ctl, wl);
                while (wr.MoveNext()) yield return wr.Current;
                Debug.Log($"[PLAY] wallrun {wl.Text} ok={wl.Ok}");
            }
            yield return new WaitForSeconds(0.7f);
            ctl.DebugAttack();
            yield return new WaitForSeconds(0.16f);
            RuntimeShots.Shot(dir, "attack");

            // Fireball as mage.
            var st = ctl.State;
            foreach (var j in Resources.LoadAll<Morion.Data.JobData>("MorionJobs"))
                if (j.Id == "mage") st.CurrentJob = j;
            st.Level = 5; st.CurrentMP = st.ComputeStats().MaxMP;
            if (caster != null) caster.TryCastBySlot(3);
            yield return new WaitForSeconds(0.5f);
            RuntimeShots.Shot(dir, "fireball");
            yield return new WaitForSeconds(0.8f);
            foreach (var j in Resources.LoadAll<Morion.Data.JobData>("MorionJobs"))
                if (j.Id == "swordfighter") st.CurrentJob = j;

            // UI panels.
            var inv = FindAnyObjectByType<InventoryUI>(FindObjectsInactive.Include);
            if (inv != null) { inv.SetOpen(true); yield return null; ShotUI(dir, "inventory", 1280, 720); inv.SetOpen(false); }
            var codex = CodexUI.Ensure();
            codex.Open();
            yield return null;
            ShotUI(dir, "codex", 1280, 720);
            codex.Close();
            var book = SkillBookUI.Ensure();
            book.Open();
            yield return null; yield return null;
            ShotUI(dir, "skillbook", 1280, 720);
            book.Close();
            var abil = AbilityChoiceUI.Ensure();
            abil.Open();
            for (int f = 0; f < 10; f++) yield return null;
            ShotUI(dir, "ability_choice", 1280, 720);
            abil.Close();
            var pause = PauseMenu.Ensure();
            pause.TogglePause();
            yield return null;
            ShotUI(dir, "pause", 1280, 720);
            pause.TogglePause();

            // Side-view walk/run bursts: follow camera off, fixed side camera tracking the player,
            // to judge foot contact/slide.
            var follow = FindAnyObjectByType<Morion.Camera.QuarterViewCamera>();
            var mainCam = UnityEngine.Camera.main;
            if (follow != null && mainCam != null)
            {
                var pcc = ctl.GetComponent<CharacterController>();
                if (pcc != null) pcc.enabled = false;
                // Side test starts where the player stands (a fixed point fell off the island and the shots showed
                // the heroine in the sky under an upside-down world).
                Vector3 sideStart = ctl.transform.position;
                if (Morion.Systems.GroundingProbe.GroundY(ctl.transform, out float sgy)) sideStart.y = sgy + 0.05f;
                ctl.transform.position = sideStart;
                ctl.transform.rotation = Quaternion.LookRotation(Vector3.right);
                if (pcc != null) pcc.enabled = true;
                follow.enabled = false;
                // Close-ups of the heroine standing (gear scale / placement review).
                yield return new WaitForSeconds(0.6f);
                foreach (var (nm, off) in new[] { ("hero_front", new Vector3(2.0f, 0.75f, 0f)), ("hero_34", new Vector3(1.5f, 0.9f, -1.5f)) })
                {
                    var hp = ctl.transform.position;
                    mainCam.transform.position = hp + ctl.transform.rotation * new Vector3(off.z, off.y, off.x);
                    mainCam.transform.LookAt(hp + Vector3.up * 0.55f);
                    yield return null;
                    RuntimeShots.Shot(dir, nm);
                }
                foreach (var t in ctl.GetComponentsInChildren<Transform>(true))
                    if (t.name == "EquipSwordHD" || t.name == "EquipShieldHD" || t.name == "EquipLook_Circlet" || t.name == "Head")
                    {
                        Bounds bb = default; bool any = false;
                        foreach (var r in t.GetComponentsInChildren<Renderer>(true)) { if (!any) { bb = r.bounds; any = true; } else bb.Encapsulate(r.bounds); }
                        Debug.Log($"[GEAR] {t.name} active={t.gameObject.activeInHierarchy} pos={t.position - ctl.transform.position} lossy={t.lossyScale} bounds={(any ? bb.size.ToString("F3") : "none")} renderers={t.GetComponentsInChildren<Renderer>(true).Length}");
                    }
                ctl.VirtualMoveActive = true;
                ctl.VirtualMoveDir = new Vector3(1f, 0f, 0f);
                ctl.VirtualSprint = false;
                yield return new WaitForSeconds(0.5f);
                Debug.Log($"[PLAY] side cam={mainCam.gameObject.name} tag={mainCam.tag} ortho={mainCam.orthographic}");
                for (int i = 0; i < 8; i++)
                {
                    var pp = ctl.transform.position;
                    mainCam.transform.position = pp + new Vector3(0f, 1.35f, 4.6f);
                    mainCam.transform.rotation = Quaternion.LookRotation(new Vector3(0f, -0.55f, -4.6f).normalized, Vector3.up);
                    yield return null;
                    RuntimeShots.Shot(dir, $"side_walk_{i}");
                    Debug.Log(Morion.Systems.GroundingProbe.Report($"side_walk_{i}", ctl.transform));
                    yield return new WaitForSeconds(0.12f);
                }
                ctl.VirtualSprint = true;
                yield return new WaitForSeconds(0.4f);
                for (int i = 0; i < 4; i++)
                {
                    var pp = ctl.transform.position;
                    mainCam.transform.position = pp + new Vector3(0f, 1.35f, 4.6f);
                    mainCam.transform.rotation = Quaternion.LookRotation(new Vector3(0f, -0.55f, -4.6f).normalized, Vector3.up);
                    yield return null;
                    RuntimeShots.Shot(dir, $"side_run_{i}");
                    yield return new WaitForSeconds(0.12f);
                }
                ctl.VirtualSprint = false;
                ctl.VirtualMoveActive = false;
                follow.enabled = true;
                follow.Snap();
            }

            // Monster chase: stand in front of a fox and let it come.
            Combat.MonsterAI fox = null;
            foreach (var ai in FindObjectsByType<Combat.MonsterAI>(FindObjectsInactive.Exclude))
                if (ai.Data != null && ai.Data.Id == "fox") { fox = ai; break; }
            if (fox != null)
            {
                var cc = ctl.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                ctl.transform.position = fox.transform.position + new Vector3(3.5f, 0f, 3.5f);
                if (cc != null) cc.enabled = true;
                Vector3 toFox = fox.transform.position - ctl.transform.position; toFox.y = 0f;
                if (toFox.sqrMagnitude > 0.01f) ctl.transform.rotation = Quaternion.LookRotation(toFox);
                yield return new WaitForSeconds(1.2f);
                RuntimeShots.Shot(dir, "monster_a");
                yield return new WaitForSeconds(1.3f);
                RuntimeShots.Shot(dir, "monster_b");
            }
            ShotUI(dir, "hud_final", 1920, 1080);
            Debug.Log($"[PLAY] walkSpeed={walkSpeed:F2} sprintSpeed={sprintSpeed:F2} pos0={p0} pos1={p1} pos3={p3} done");
        }

        static void ShotUI(string dir, string name, int w, int h)
        {
            var cam = UnityEngine.Camera.main;
            var canvasGo = GameObject.Find("HUDCanvas");
            var canvas = canvasGo != null ? canvasGo.GetComponent<Canvas>() : null;
            if (cam == null || canvas == null) { RuntimeShots.Shot(dir, name); return; }
            var prevMode = canvas.renderMode;
            var prevCam = canvas.worldCamera;
            var prevPlane = canvas.planeDistance;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 1f;
            // Other root overlay canvases (ability modal, element bar, combo ribbon...) are not in the camera's
            // render; switch them onto the camera too so the shot shows what the player sees.
            var extras = new System.Collections.Generic.List<Canvas>();
            foreach (var c in FindObjectsByType<Canvas>(FindObjectsInactive.Exclude))
                if (c != canvas && c.isRootCanvas && c.enabled && c.renderMode == RenderMode.ScreenSpaceOverlay) extras.Add(c);
            foreach (var c in extras) { c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = 0.9f; }
            var rt = new RenderTexture(w, h, 24);
            var prevTex = cam.targetTexture;
            cam.targetTexture = rt;
            Canvas.ForceUpdateCanvases();
            for (int i = 0; i < 3; i++) cam.Render();
            var active = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
            RenderTexture.active = active; cam.targetTexture = prevTex;
            Directory.CreateDirectory(dir);
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
            Object.Destroy(tex); rt.Release(); Object.Destroy(rt);
            canvas.renderMode = prevMode; canvas.worldCamera = prevCam; canvas.planeDistance = prevPlane;
            foreach (var c in extras) { if (c != null) { c.renderMode = RenderMode.ScreenSpaceOverlay; c.worldCamera = null; } }
            Debug.Log($"[PLAY] shot {name} (+{extras.Count} overlay canvases)");
        }

        // Heroine animator: Jump/Dodge/Hurt triggers + IsDead bool wired, clips present in controller.
        static void AnimTest(System.Collections.Generic.List<string> results)
        {
            var player = GameObject.Find("Player");
            var anim = player != null ? player.GetComponentInChildren<Animator>(true) : null;
            bool hasAnimator = anim != null && anim.runtimeAnimatorController != null;
            string Param(string n) => hasAnimator && System.Array.Exists(anim.parameters, p => p.name == n) ? "y" : "n";
            string Clip(string n) => hasAnimator && System.Array.Exists(anim.runtimeAnimatorController.animationClips,
                c => c != null && c.name.ToLowerInvariant().Contains(n)) ? "y" : "n";
            bool ok = hasAnimator
                && Param("Jump") == "y" && Param("Dodge") == "y" && Param("Hurt") == "y" && Param("IsDead") == "y"
                && Param("Cast") == "y" && Param("Attack2") == "y" && Param("Victory") == "y"
                && Clip("jump") == "y" && Clip("hurt") == "y" && Clip("dodge") == "y" && Clip("death") == "y"
                && Clip("cast") == "y" && Clip("slash_fast") == "y" && Clip("victory") == "y";
            // round 6 regressions: locomotion must loop (else pose freezes -> foot slide) and swings stay short
            bool Loops(string n) => hasAnimator && System.Array.Exists(anim.runtimeAnimatorController.animationClips,
                c => c != null && c.name == n && c.isLooping);
            float ClipLen(string n) { if (!hasAnimator) return 99f; foreach (var c in anim.runtimeAnimatorController.animationClips) if (c != null && c.name == n) return c.length; return 99f; }
            bool loops = Loops("idle") && Loops("walk") && Loops("run");
            float swing = ClipLen("slash_fast") / Morion.Player.PlayerController.SlashPlaybackRate;
            ok &= loops && swing < 0.4f;
            results.Add($"ANIM animator={(hasAnimator ? "y" : "n")} jump={Param("Jump")}/{Clip("jump")} dodge={Param("Dodge")}/{Clip("dodge")} hurt={Param("Hurt")}/{Clip("hurt")} dead={Param("IsDead")}/{Clip("death")} cast={Param("Cast")}/{Clip("cast")} atk2={Param("Attack2")}/{Clip("slash_fast")} victory={Param("Victory")}/{Clip("victory")} loops={loops} swing={swing:F2}s {Verdict(ok)}");
        }

        // Esc pause: open freezes time + registers in MenuState; close restores.
        static void PauseTest(System.Collections.Generic.List<string> results)
        {
            var pm = PauseMenu.Ensure();
            pm.TogglePause();
            bool opened = PauseMenu.IsOpen && Mathf.Approximately(Time.timeScale, 0f) && Morion.MenuState.AnyOpen;
            float volBefore = AudioListener.volume;
            bool volOk = pm.VolumeSlider != null;
            if (volOk)
            {
                pm.VolumeSlider.value = 0.3f;
                volOk = Mathf.Approximately(AudioListener.volume, 0.3f);
                pm.VolumeSlider.value = volBefore;
            }
            string resBefore = pm.ResolutionText, fsBefore = pm.FullscreenText;
            pm.Activate(2);
            bool resOk = pm.ResolutionText.Contains("해상도") && pm.ResolutionText != resBefore;
            pm.Activate(3);
            bool fsOk = pm.FullscreenText.Contains("전체화면") && pm.FullscreenText != fsBefore;
            pm.Activate(3); // toggle back
            int qBefore = QualitySettings.GetQualityLevel();
            string qTextBefore = pm.QualityText;
            pm.Activate(4);
            bool qOk = QualitySettings.GetQualityLevel() != qBefore && pm.QualityText.Contains("품질") && pm.QualityText != qTextBefore;
            QualitySettings.SetQualityLevel(qBefore, true);
            pm.RefreshSettingLabels();
            volOk = volOk && resOk && fsOk && qOk;
            pm.TogglePause();
            bool closed = !PauseMenu.IsOpen && Mathf.Approximately(Time.timeScale, 1f) && !Morion.MenuState.AnyOpen;
            bool ok = opened && closed && volOk;
            results.Add($"PAUSE open={opened} vol={volOk} close={closed} {Verdict(ok)}");
        }

        // Minimap: ortho camera with RT follows the player (teleport check), HUD RawImage bound.
        static System.Collections.IEnumerator MinimapTest(System.Collections.Generic.List<string> results)
        {
            var camGo = GameObject.Find("MinimapCam");
            var cam = camGo != null ? camGo.GetComponent<UnityEngine.Camera>() : null;
            var raw = GameObject.Find("HUDCanvas/MinimapFrame/Minimap");
            var player = GameObject.Find("Player");
            bool wired = cam != null && cam.orthographic && cam.targetTexture != null
                && raw != null && raw.GetComponent<UnityEngine.UI.RawImage>()?.texture == cam.targetTexture;
            bool follows = false;
            if (cam != null && player != null)
            {
                var cc = player.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                player.transform.position = new Vector3(7f, 0.1f, 3f);
                if (cc != null) cc.enabled = true;
                yield return null; yield return null;
                var cp = camGo.transform.position;
                follows = Mathf.Abs(cp.x - 7f) < 0.5f && Mathf.Abs(cp.z - 3f) < 0.5f;
                if (cc != null) cc.enabled = false;
                player.transform.position = new Vector3(0f, 0.1f, -4f);
                if (cc != null) cc.enabled = true;
                yield return null;
            }
            bool arrowOk = false;
            var arrow = GameObject.Find("HUDCanvas/MinimapFrame/PlayerArrow");
            if (arrow != null && player != null)
            {
                var savedRot = player.transform.rotation;
                player.transform.rotation = Quaternion.LookRotation(Vector3.right);
                yield return null; yield return null;
                float z = arrow.GetComponent<RectTransform>().eulerAngles.z;
                float diff = Mathf.Abs(Mathf.DeltaAngle(z, 270f));
                arrowOk = diff < 6f;
                player.transform.rotation = savedRot;
                yield return null;
            }
            bool markersOk = false;
            var mq = GameObject.Find("HUDCanvas/MinimapFrame/MarkerQuest");
            var ms = GameObject.Find("HUDCanvas/MinimapFrame/MarkerShop");
            var md = GameObject.Find("HUDCanvas/MinimapFrame/MarkerDungeon");
            if (mq != null && ms != null && md != null)
            {
                var qp = mq.GetComponent<RectTransform>().anchoredPosition;
                var mp2 = ms.GetComponent<RectTransform>().anchoredPosition;
                var dp = md.GetComponent<RectTransform>().anchoredPosition;
                markersOk = qp.magnitude <= 66f && mp2.magnitude <= 66f && dp.magnitude <= 66f;
            }
            bool ok = wired && follows && arrowOk && markersOk;
            results.Add($"MINIMAP wired={wired} follows={follows} arrowEast={arrowOk} markers={markersOk} {Verdict(ok)}");
        }

        // Post volume: global volume present with an active bloom override in its profile.
        static void VolumeTest(System.Collections.Generic.List<string> results)
        {
            var vol = FindFirstObjectByType<UnityEngine.Rendering.Volume>();
            int compCount = vol != null && vol.sharedProfile != null ? vol.sharedProfile.components.Count : -1;
            bool hasBloom = vol != null && vol.sharedProfile != null && vol.sharedProfile.TryGet(out UnityEngine.Rendering.Universal.Bloom bloom) && bloom.active;
            bool ok = vol != null && vol.isGlobal && vol.sharedProfile != null && hasBloom;
            results.Add($"VOLUME present={(vol != null ? "y" : "n")} profile={(vol != null && vol.sharedProfile != null ? "y" : "n")} comps={compCount} bloom={(hasBloom ? "y" : "n")} {Verdict(ok)}");
        }

        // Day/night: noon sun bright, night sun dim + torch boost higher; restore morning after.
        static void DayNightTest(System.Collections.Generic.List<string> results)
        {
            var cycle = FindAnyObjectByType<Systems.DayNightCycle>();
            if (cycle == null) { results.Add("DAYNIGHT missing FAIL"); return; }
            var sun = GameObject.Find("Sun")?.GetComponent<Light>();
            Light torch = null;
            foreach (var l in FindObjectsByType<Light>(FindObjectsInactive.Exclude))
                if (l.type == LightType.Point && l.gameObject.name == "TorchLight") { torch = l; break; }
            cycle.Apply(0.25f);
            float noonSun = sun != null ? sun.intensity : 0f;
            float noonTorch = torch != null ? torch.intensity : 0f;
            cycle.Apply(0.75f);
            float nightSun = sun != null ? sun.intensity : 9f;
            float nightTorchBoost = torch != null ? torch.intensity : 0f; // Update flicker applies next frame; compare via re-apply same frame
            cycle.Apply(0.25f);
            float noonTorch2 = torch != null ? torch.intensity : 0f;
            bool ok = noonSun > 0.8f && nightSun < 0.35f && nightTorchBoost >= noonTorch2;
            results.Add($"DAYNIGHT noonSun={noonSun:F2} nightSun={nightSun:F2} torchNoon={noonTorch2:F1} torchNight={nightTorchBoost:F1} {Verdict(ok)}");
            cycle.Apply(0.08f);
        }

        // Weather: ForceState(Rain) starts particles+audio clip; ForceState(Clear) stops emission.
        static void WeatherTest(System.Collections.Generic.List<string> results)
        {
            var w = Systems.WeatherSystem.Ensure();
            w.ForceState(Systems.WeatherSystem.WeatherState.Rain);
            bool rainOk = w.State == Systems.WeatherSystem.WeatherState.Rain
                && w.RainParticles != null && w.RainParticles.isPlaying
                && w.RainParticles.emission.rateOverTime.constant > 0f
                && w.RainAudio != null && w.RainAudio.clip != null && w.RainAudio.loop
                && w.RainAudio.clip.length > 1.5f;
            w.ForceState(Systems.WeatherSystem.WeatherState.Clear);
            bool clearOk = w.State == Systems.WeatherSystem.WeatherState.Clear && !w.RainParticles.isEmitting;
            bool ok = rainOk && clearOk;
            results.Add($"WEATHER rain={rainOk} clear={clearOk} {Verdict(ok)}");
        }

        // Boss HP bar: hidden far away, shown (mostly full) near the boss, hidden again after returning.
        static System.Collections.IEnumerator BossBarTest(System.Collections.Generic.List<string> results)
        {
            var bar = FindAnyObjectByType<BossBarUI>();
            var player = GameObject.Find("Player");
            Combat.MonsterAI boss = null;
            foreach (var ai in FindObjectsByType<Combat.MonsterAI>(FindObjectsInactive.Exclude))
                if (ai.Data != null && ai.Data.XPReward >= 100) { boss = ai; break; }
            if (bar == null || boss == null || player == null) { results.Add($"BOSSBAR missing bar={(bar != null ? "y" : "n")} boss={(boss != null ? "y" : "n")} FAIL"); yield break; }
            if (boss.GetComponent<Combat.Combatant>().IsDead) boss.Respawn(); // earlier KILL_LOOT test killed it
            yield return null;
            var cc = player.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            player.transform.position = boss.transform.position + new Vector3(0f, 0f, -6f);
            if (cc != null) cc.enabled = true;
            yield return null; yield return null; yield return null;
            bool shownNear = bar.BarVisible && bar.FillAmount > 0.4f;
            if (cc != null) cc.enabled = false;
            player.transform.position = new Vector3(0f, 0.1f, -4f);
            if (cc != null) cc.enabled = true;
            yield return null; yield return null;
            bool hiddenFar = !bar.BarVisible;
            bool ok = shownNear && hiddenFar;
            results.Add($"BOSSBAR shownNear={shownNear} fill={bar.FillAmount:F2} hiddenFar={hiddenFar} {Verdict(ok)}");
        }

        // Footstep/landing dust: EmitDust increments the counter and bursts via HitFeedback.
        static void DustTest(System.Collections.Generic.List<string> results)
        {
            var ctl = FindAnyObjectByType<Player.PlayerController>();
            bool ok = false;
            if (ctl != null)
            {
                int before = ctl.DustPuffs;
                ctl.EmitDust(3);
                ctl.EmitDust(2);
                ok = ctl.DustPuffs == before + 5 && Combat.HitFeedback.Instance != null;
            }
            results.Add($"DUST counter={(ctl != null ? ctl.DustPuffs.ToString() : "missing")} {Verdict(ok)}");
        }

        // GOAL 14 motion: locomotion state speeds matched to move speed, landing squash spring, dodge pitch.
        static System.Collections.IEnumerator MotionTest(System.Collections.Generic.List<string> results)
        {
            var ctl = FindAnyObjectByType<Player.PlayerController>();
            if (ctl == null) { results.Add("MOTION no player FAIL"); yield break; }
            var visual = ctl.transform.Find("Visual");
            var anim = ctl.GetComponentInChildren<Animator>(true);
            float restY = visual.localScale.y;
            // Locomotion state speeds (drive Speed param directly with the controller disabled)
            float walkSpeed = -1f, runSpeed = -1f;
            if (anim != null)
            {
                ctl.enabled = false;
                // Let any Victory celebration (boss kill in KILL_LOOT) finish back to Idle first.
                anim.SetFloat("Speed", 0f);
                float idleDeadline = Time.realtimeSinceStartup + 8f;
                while (Time.realtimeSinceStartup < idleDeadline && !anim.GetCurrentAnimatorStateInfo(0).IsName("Idle")) yield return null;
                anim.SetFloat("Speed", 0.5f);
                float deadline = Time.realtimeSinceStartup + 2f;
                while (Time.realtimeSinceStartup < deadline && !anim.GetCurrentAnimatorStateInfo(0).IsName("Walk")) yield return null;
                if (anim.GetCurrentAnimatorStateInfo(0).IsName("Walk")) walkSpeed = anim.GetCurrentAnimatorStateInfo(0).speed;
                anim.SetFloat("Speed", 1.5f);
                deadline = Time.realtimeSinceStartup + 2f;
                while (Time.realtimeSinceStartup < deadline && !anim.GetCurrentAnimatorStateInfo(0).IsName("Run")) yield return null;
                if (anim.GetCurrentAnimatorStateInfo(0).IsName("Run")) runSpeed = anim.GetCurrentAnimatorStateInfo(0).speed;
                anim.SetFloat("Speed", 0f);
                ctl.enabled = true;
            }
            bool locoOk = Mathf.Approximately(walkSpeed, Player.PlayerController.WalkPlaybackRate)
                && Mathf.Approximately(runSpeed, Player.PlayerController.RunPlaybackRate);
            // Landing squash: dips, then springs back to rest (poll: batchmode frames run fast).
            ctl.ApplyLandingSquash(1f);
            float minY = restY;
            float deadline2 = Time.realtimeSinceStartup + 2f;
            while (Time.realtimeSinceStartup < deadline2)
            {
                minY = Mathf.Min(minY, visual.localScale.y);
                if (minY < restY * 0.97f && Mathf.Abs(visual.localScale.y - restY) <= restY * 0.02f) break;
                yield return null;
            }
            minY = Mathf.Min(minY, visual.localScale.y);
            bool squashDip = minY < restY * 0.97f;
            bool squashSettled = Mathf.Abs(visual.localScale.y - restY) <= restY * 0.02f;
            // Dodge: starts once, pitches the visual, refuses a second start during the timer.
            bool started = ctl.TryStartDodge(Vector3.forward);
            bool again = ctl.TryStartDodge(Vector3.forward);
            float maxPitch = 0f;
            float deadlineP = Time.realtimeSinceStartup + 1.5f;
            while (Time.realtimeSinceStartup < deadlineP && ctl.IsDodging)
            {
                maxPitch = Mathf.Max(maxPitch, ctl.DodgePitchAmount);
                yield return null;
            }
            maxPitch = Mathf.Max(maxPitch, ctl.DodgePitchAmount);
            bool pitchOk = started && !again && maxPitch > 5f;
            float deadline3 = Time.realtimeSinceStartup + 1.5f;
            while (Time.realtimeSinceStartup < deadline3 && ctl.IsDodging) yield return null;
            bool dodgeDone = !ctl.IsDodging;
            bool ok = locoOk && squashDip && squashSettled && pitchOk && dodgeDone;
            results.Add($"MOTION walkSpeed={walkSpeed:F2} runSpeed={runSpeed:F2} loco={locoOk} squashDip={squashDip}({minY:F3}/{restY:F3}) settled={squashSettled} dodge={started}/{again} pitch={pitchOk}(max{maxPitch:F1}) done={dodgeDone} {Verdict(ok)}");
        }

        // GOAL 14 monster gait: distance-driven phase, touchdown dust counter, fox pitch / shroom roll.
        static System.Collections.IEnumerator MonsterMotionTest(System.Collections.Generic.List<string> results)
        {
            Combat.MonsterBounce FindBounce(string id)
            {
                foreach (var b in FindObjectsByType<Combat.MonsterBounce>(FindObjectsInactive.Exclude))
                {
                    var ai = b.GetComponent<Combat.MonsterAI>();
                    if (ai != null && ai.Data != null && ai.Data.Id == id) return b;
                }
                return null;
            }
            var fox = FindBounce("fox");
            var shroom = FindBounce("shroom");
            bool foxPhase = false, foxRock = false, shroomRock = false;
            float foxPitchMax = 0f, shroomRollMax = 0f;
            if (fox != null)
            {
                int t0 = fox.Touchdowns;
                float p0 = fox.PhaseForTest;
                for (int i = 0; i < 35; i++) fox.SimulateTravel(0.1f); // 3.5m in per-frame steps
                foxPhase = fox.PhaseForTest - p0 > 5f && fox.Touchdowns > t0 + 1;
                for (int i = 0; i < 40; i++)
                {
                    fox.SimulateTravel(0.15f);
                    yield return null;
                    if (fox.Visual != null)
                    {
                        var e = fox.Visual.localEulerAngles;
                        foxPitchMax = Mathf.Max(foxPitchMax, Mathf.Abs(Mathf.DeltaAngle(0f, e.x)));
                    }
                }
                foxRock = foxPitchMax > 4f;
            }
            if (shroom != null)
            {
                for (int i = 0; i < 40; i++)
                {
                    shroom.SimulateTravel(0.12f);
                    yield return null;
                    if (shroom.Visual != null)
                    {
                        var e = shroom.Visual.localEulerAngles;
                        shroomRollMax = Mathf.Max(shroomRollMax, Mathf.Abs(Mathf.DeltaAngle(0f, e.z)));
                    }
                }
                shroomRock = shroomRollMax > 5f;
            }
            bool ok = fox != null && shroom != null && foxPhase && foxRock && shroomRock;
            results.Add($"MMOTION fox={(fox != null)} phase={foxPhase} pitchMax={foxPitchMax:F1} foxRock={foxRock} shroomRollMax={shroomRollMax:F1} shroomRock={shroomRock} {Verdict(ok)}");
        }

        // GOAL 14 skill FX: cast wind-up delay, HDR glow material, flash spawn+fade lifecycle.
        static System.Collections.IEnumerator SkillFxTest(System.Collections.Generic.List<string> results)
        {
            var caster = FindAnyObjectByType<SkillCaster>();
            var ctl = FindAnyObjectByType<Player.PlayerController>();
            if (caster == null || ctl == null || caster.Skills == null) { results.Add("SKILLFX missing FAIL"); yield break; }
            int ProjCount()
            {
                int n = 0;
                foreach (var t in FindObjectsByType<Transform>(FindObjectsInactive.Exclude))
                    if (t.name.StartsWith("SkillProj_")) n++;
                return n;
            }
            int FxCount()
            {
                int n = 0;
                foreach (var t in FindObjectsByType<Transform>(FindObjectsInactive.Exclude))
                    if (t.name == "SkillFx") n++;
                return n;
            }
            Morion.Data.SkillData FindSkill(string id)
            {
                foreach (var s in caster.Skills) if (s.Id == id) return s;
                return null;
            }
            Morion.Data.JobData FindJob(string id)
            {
                foreach (var j in Resources.LoadAll<Morion.Data.JobData>("MorionJobs")) if (j.Id == id) return j;
                return null;
            }
            var st = ctl.State;
            var fireball = FindSkill("fireball");
            var whirlwind = FindSkill("whirlwind");
            var mage = FindJob("mage");
            var sword = FindJob("swordfighter");
            // Fireball as mage: cast starts anim/cooldown now, projectile only after wind-up.
            st.Level = 5; st.CurrentJob = mage; st.CurrentMP = st.ComputeStats().MaxMP;
            int proj0 = ProjCount();
            int spawned0 = caster.ProjectilesSpawned, blank0 = caster.PointBlankHits;
            bool cast = fireball != null && caster.TryCast(fireball);
            bool delayed = cast && ProjCount() == proj0 && caster.PendingCount == 1;
            bool seenProj = false; string projShader = ""; float projLum = 0f; bool hasTrail = false;
            float deadline = Time.realtimeSinceStartup + 1.5f;
            while (Time.realtimeSinceStartup < deadline && !seenProj)
            {
                foreach (var t in FindObjectsByType<Transform>(FindObjectsInactive.Exclude))
                    if (t.name.StartsWith("SkillProj_"))
                    {
                        seenProj = true;
                        hasTrail = t.GetComponent<TrailRenderer>() != null;
                        // brightest child renderer = glowing core (trail/halo are dimmer by design)
                        foreach (var r in t.GetComponentsInChildren<Renderer>())
                        {
                            if (r.sharedMaterial == null || r.sharedMaterial.shader == null) continue;
                            if (r.sharedMaterial.HasProperty("_BaseColor"))
                            {
                                var c = r.sharedMaterial.GetColor("_BaseColor");
                                float lum = Mathf.Max(c.r, c.g, c.b);
                                if (lum > projLum) { projLum = lum; projShader = r.sharedMaterial.shader.name; }
                            }
                        }
                        break;
                    }
                // a point-blank shot hits and is gone in its spawn frame: judge it by what it looked like when made
                if (!seenProj && caster.ProjectilesSpawned > spawned0)
                {
                    seenProj = true; projShader = caster.LastProjShader; projLum = caster.LastProjLum; hasTrail = caster.LastProjTrail;
                }
                yield return null;
            }
            int pending = caster.PendingCount; bool pointBlank = caster.PointBlankHits > blank0;
            bool glowOk = projShader.Contains("Unlit") && projLum > 1.2f && hasTrail;
            // Whirlwind flash: appears after wind-up, then fades away (count returns to baseline).
            st.CurrentJob = sword; st.CurrentMP = st.ComputeStats().MaxMP;
            int fx0 = FxCount();
            bool cast2 = whirlwind != null && caster.TryCast(whirlwind);
            bool delayed2 = cast2 && FxCount() == fx0;
            bool seenFx = false;
            deadline = Time.realtimeSinceStartup + 1.2f;
            while (Time.realtimeSinceStartup < deadline && !seenFx)
            {
                if (FxCount() > fx0) seenFx = true;
                yield return null;
            }
            deadline = Time.realtimeSinceStartup + 1.5f;
            while (Time.realtimeSinceStartup < deadline && FxCount() > fx0) yield return null;
            bool faded = FxCount() == fx0;
            st.CurrentJob = sword; // leave the player as a swordfighter for later tests
            bool ok = cast && delayed && seenProj && glowOk && cast2 && delayed2 && seenFx && faded;
            results.Add($"SKILLFX cast={cast} delayed={delayed} pending={pending} ts={Time.timeScale:F2} pointBlank={pointBlank} proj={seenProj} glow={projShader} lum={projLum:F2} trail={hasTrail} whirl={cast2} delayed2={delayed2} fxSeen={seenFx} faded={faded} {Verdict(ok)}");
        }

        // GOAL 14 wind: grass/bush/tree materials use Morion/WindLit with sway params + textures intact.
        static void WindTest(System.Collections.Generic.List<string> results)
        {
            string Check(string rootPrefix)
            {
                var root = GameObject.Find(rootPrefix);
                if (root == null) return "missing";
                var r = root.GetComponentInChildren<Renderer>();
                if (r == null || r.sharedMaterial == null) return "norender";
                var m = r.sharedMaterial;
                bool shaderOk = m.shader != null && m.shader.name == "Morion/WindLit";
                // NOTE: Material.HasProperty returns false for these in built players even though the
                // shader declares them (verified: shader prop list contains _SwayAmp/_SwayHeight).
                // Judge by shader prop list + actual float values instead.
                string found = "";
                if (m.shader != null)
                    for (int vi = 0; vi < m.shader.GetPropertyCount(); vi++)
                    {
                        string pn = m.shader.GetPropertyName(vi);
                        if (pn.Contains("Sway")) found += pn + ",";
                    }
                bool swayOk = found.Contains("_SwayAmp") && found.Contains("_SwayHeight")
                    && m.GetFloat("_SwayAmp") > 0.001f && m.GetFloat("_SwayHeight") > 0.1f;
                string detail = $"({m.name} props={(m.shader != null ? m.shader.GetPropertyCount().ToString() : "?")} sway=[{found}] amp={m.GetFloat("_SwayAmp"):F3} h={m.GetFloat("_SwayHeight"):F2} tex={(m.mainTexture != null)})";
                return shaderOk && swayOk && m.mainTexture != null ? "ok" : $"bad({m.shader?.name}){detail}";
            }
            string g = Check("FieldGrassHD"), b = Check("FieldBushHD"), t = Check("TreeHD");
            bool ok = g == "ok" && b == "ok" && t == "ok";
            results.Add($"WIND grass={g} bush={b} tree={t} {Verdict(ok)}");
        }

        // GOAL 14 sky: gradient skybox assigned; DayNightCycle drives zenith/stars per time of day.
        static void SkyTest(System.Collections.Generic.List<string> results)
        {
            var sky = RenderSettings.skybox;
            var cycle = FindAnyObjectByType<Systems.DayNightCycle>();
            bool assigned = sky != null && sky.shader != null && sky.shader.name == "Morion/GradientSky" && cycle != null;
            bool differs = false, starsOk = false;
            if (assigned)
            {
                cycle.Apply(0.25f);
                sky = RenderSettings.skybox;   // the cycle swaps in a runtime copy of the sky material
                var noonZen = sky.GetColor("_ZenithColor");
                float noonStars = sky.GetFloat("_StarFade");
                cycle.Apply(0.75f);
                var nightZen = sky.GetColor("_ZenithColor");
                float nightStars = sky.GetFloat("_StarFade");
                differs = noonZen != nightZen && noonZen.b > nightZen.b;
                starsOk = nightStars > noonStars + 0.3f;
                cycle.Apply(0.08f);
            }
            bool ok = assigned && differs && starsOk;
            results.Add($"SKY assigned={assigned} zenithDiffers={differs} starsNight={starsOk} {Verdict(ok)}");
        }

        // Potions: heal/refuse-at-full + counts survive a save round-trip.
        static void PotionTest(System.Collections.Generic.List<string> results)
        {
            var ctl = FindAnyObjectByType<Player.PlayerController>();
            if (ctl == null) { results.Add("POTION no player FAIL"); return; }
            var body = ctl.GetComponent<Combat.Combatant>();
            ctl.State.RedPotions = 2; ctl.State.BluePotions = 1;
            body.SetHealth(10f, body.MaxHP);
            float hp0 = body.HP;
            bool used = ctl.UsePotion(true);
            bool healed = used && body.HP > hp0 && ctl.State.RedPotions == 1;
            body.SetHealth(body.MaxHP, body.MaxHP);
            bool refused = !ctl.UsePotion(true) && ctl.State.RedPotions == 1;
            var data = ctl.State.ToSave(ctl.transform.position);
            var st2 = new Systems.GameState();
            st2.ApplyItems(data, Systems.ItemCatalog.Load());
            bool saved = st2.RedPotions == 1 && st2.BluePotions == 1;
            bool ok = used && healed && refused && saved;
            results.Add($"POTION used={used} healed={healed} refusedFull={refused} saveRoundtrip={saved} {Verdict(ok)}");
        }

        // Enhancement (GOAL 13): guaranteed early levels, bonus scaling, fail-safe, refuses, save v3 + v2 migration.
        static void EnhanceTest(System.Collections.Generic.List<string> results)
        {
            var catalog = Systems.ItemCatalog.Load();
            var st = new Systems.GameState();
            st.EnsureDefaultJob(Morion.Data.JobDefinitions.CreateAll());
            st.Gold = 100000;
            var sword = catalog.Create("novice_sword", 80); // Lv.1 weapon: Pickup equips into the empty slot
            var plain = catalog.Create("novice_sword", 80);
            st.Pickup(sword); // empty weapon slot -> equipped
            float atk0 = st.ComputeStats().Attack;
            var rng = new System.Random(7);
            int gold0 = st.Gold;
            var o1 = st.TryEnhance(sword, rng, out _);
            var o2 = st.TryEnhance(sword, rng, out _);
            var o3 = st.TryEnhance(sword, rng, out _);
            bool earlyOk = o1 == Systems.GameState.EnhanceOutcome.Success && o2 == Systems.GameState.EnhanceOutcome.Success
                && o3 == Systems.GameState.EnhanceOutcome.Success && sword.Enhance == 3 && st.Gold < gold0;
            bool scaleOk = sword.Bonus.Attack > plain.Bonus.Attack * 1.3f && st.ComputeStats().Attack > atk0;
            // Fail-safe sampling at +9 (18%): failures must occur sometimes and never destroy the item.
            sword.Enhance = 9;
            int fails = 0;
            for (int s = 0; s < 50; s++)
                if (st.TryEnhance(sword, new System.Random(s), out _) == Systems.GameState.EnhanceOutcome.Failed) fails++;
            bool failSafe = fails >= 1 && st.GetEquipped(Morion.Data.ItemSlot.Weapon) == sword && sword.Enhance >= 9;
            // Refusals: max level, and not enough gold.
            sword.Enhance = 10;
            int gold1 = st.Gold;
            var oMax = st.TryEnhance(sword, rng, out var maxReason);
            bool maxGoldOk = st.Gold == gold1; // captured before Gold is lowered for the poor check below
            var charm = catalog.Create("fox_charm", 70); charm.Enhance = 4;
            st.Inventory.Add(charm);
            st.Gold = 1;
            var oPoor = st.TryEnhance(charm, rng, out var poorReason);
            bool refuseOk = oMax == Systems.GameState.EnhanceOutcome.Refused && maxGoldOk && sword.Enhance == 10
                && oPoor == Systems.GameState.EnhanceOutcome.Refused && poorReason != null && poorReason.Contains("골드");
            // Save v3 roundtrip (enhance arrays) in memory.
            st.Gold = 500;
            var back = new Systems.GameState();
            back.EnsureDefaultJob(Morion.Data.JobDefinitions.CreateAll());
            back.ApplyItems(st.ToSave(Vector3.zero), catalog);
            var backSword = back.GetEquipped(Morion.Data.ItemSlot.Weapon);
            var backCharm = back.Inventory.Find(i => i.Data.Id == "fox_charm");
            bool saveOk = backSword != null && backSword.Enhance == 10 && backCharm != null && backCharm.Enhance == 4;
            // v2 save without enhance arrays migrates to +0.
            string v2 = "{\"Version\":2,\"Level\":2,\"XP\":0,\"Gold\":77,\"EquippedIds\":[\"novice_sword\"],\"EquippedQualities\":[88]," +
                        "\"InventoryItemIds\":[\"fox_charm\"],\"InventoryItemQualities\":[70]}";
            var mig = new Systems.GameState();
            mig.EnsureDefaultJob(Morion.Data.JobDefinitions.CreateAll());
            mig.ApplyItems(Morion.Core.SaveSystem.Parse(v2), catalog);
            bool migOk = mig.GetEquipped(Morion.Data.ItemSlot.Weapon)?.Enhance == 0
                && mig.Inventory.Count == 1 && mig.Inventory[0].Enhance == 0 && mig.Inventory[0].Quality == 70;
            bool ok = earlyOk && scaleOk && failSafe && refuseOk && saveOk && migOk;
            results.Add($"ENHANCE e={sword.Enhance} early={earlyOk} scale={scaleOk} atk{atk0:0}->{st.ComputeStats().Attack:0} fails50={fails} failSafe={failSafe} maxRefused={oMax}({maxReason}) poorRefused={oPoor} saveV3={saveOk} migV2={migOk} {Verdict(ok)}");
        }

        // Monster codex (GOAL 13): kill recording, C-panel content, input block, save round-trip.
        static void CodexTest(System.Collections.Generic.List<string> results)
        {
            var st = new Systems.GameState();
            st.RecordKill("slime"); st.RecordKill("slime");
            st.RecordKill("slime");
            st.RecordKill("slime_king");
            st.RecordKill("");
            bool countsOk = st.GetKills("slime") == 3 && st.GetKills("slime_king") == 1
                && st.GetKills("fox") == 0 && st.TotalKills == 4;

            var ui = CodexUI.Ensure();
            ui.Open(st);
            string slimeName = null;
            foreach (var m in Resources.FindObjectsOfTypeAll<Morion.Data.MonsterData>())
                if (m.Id == "slime") slimeName = m.DisplayName;
            string body = ui.BodyText;
            bool openOk = CodexUI.IsOpen && ui.PanelActive && Morion.MenuState.AnyOpen
                && slimeName != null && body.Contains(slimeName) && body.Contains("처치 3회") && body.Contains("???");

            var back = new Systems.GameState();
            back.ApplyItems(Morion.Core.SaveSystem.Parse(JsonUtility.ToJson(st.ToSave(Vector3.zero))), Systems.ItemCatalog.Load());
            bool saveOk = back.GetKills("slime") == 3 && back.GetKills("slime_king") == 1 && back.TotalKills == 4;

            ui.Close();
            bool closeOk = !CodexUI.IsOpen && !ui.PanelActive && !Morion.MenuState.AnyOpen;
            bool ok = countsOk && openOk && saveOk && closeOk;
            results.Add($"CODEX species={ui.SpeciesCount} counts={countsOk} open={openOk} save={saveOk} close={closeOk} total={st.TotalKills} {Verdict(ok)}");
        }

        // West zone: >=3 monsters west of x=-18, fence run + signpost under WestZone.
        static void WestZoneTest(System.Collections.Generic.List<string> results)
        {
            int westMonsters = 0;
            foreach (var ai in FindObjectsByType<Combat.MonsterAI>(FindObjectsInactive.Exclude))
                if (ai.transform.position.x < -18f) westMonsters++;
            var zone = GameObject.Find("WestZone");
            int fences = 0;
            if (zone != null) foreach (Transform c in zone.transform) if (c.name.StartsWith("FenceW_")) fences++;
            bool sign = zone != null && zone.transform.Find("WestSignpost") != null;
            bool ok = westMonsters >= 3 && fences >= 20 && sign;
            results.Add($"WESTZONE monsters={westMonsters} fences={fences} signpost={sign} {Verdict(ok)}");
        }

        // BGM: procedural loop clip generated, source wired with loop on.
        static void BgmTest(System.Collections.Generic.List<string> results)
        {
            var src = Systems.Bgm.Ensure();
            bool ok = src != null && Systems.Bgm.Clip != null && Systems.Bgm.Clip.length > 15f && src.loop && src.clip == Systems.Bgm.Clip;
            results.Add($"BGM len={(Systems.Bgm.Clip != null ? Systems.Bgm.Clip.length.ToString("F1") : "0")} loop={src.loop} {Verdict(ok)}");
        }

        // Procedural SFX: clips synthesize non-silent and playback calls do not throw headless.
        static void SfxTest(System.Collections.Generic.List<string> results)
        {
            int n = Systems.Sfx.EnsureClips();
            bool peaks = Systems.Sfx.Peak("hit") > 0.05f && Systems.Sfx.Peak("crit") > 0.05f && Systems.Sfx.Peak("pickup") > 0.05f
                && Systems.Sfx.Peak("levelup") > 0.05f && Systems.Sfx.Peak("skill") > 0.05f && Systems.Sfx.Peak("death") > 0.05f
                && Systems.Sfx.Peak("kill") > 0.05f;
            Systems.Sfx.PlayHit(false, false); Systems.Sfx.PlayHit(true, false); Systems.Sfx.PlayHit(false, true);
            Systems.Sfx.PlayPickup(); Systems.Sfx.PlayLevelUp(); Systems.Sfx.PlaySkill(); Systems.Sfx.PlayDeath();
            bool ok = n >= 7 && peaks;
            results.Add($"SFX clips={n} peaksOk={peaks} {Verdict(ok)}");
        }

        // Player death: fall-down (IsDead) -> respawn at spawn with full HP, 10% gold lost, animator cleared.
        static System.Collections.IEnumerator PlayerDeathTest(System.Collections.Generic.List<string> results)
        {
            var player = GameObject.Find("Player");
            if (player == null) { results.Add("PLAYERDEATH no player FAIL"); yield break; }
            var body = player.GetComponent<Combat.Combatant>();
            var ctl = player.GetComponent<Player.PlayerController>();
            var anim = player.GetComponentInChildren<Animator>(true);
            var cc = player.GetComponent<CharacterController>();
            ctl.State.Gold = 200;
            if (cc != null) cc.enabled = false;
            player.transform.position = new Vector3(5f, 0.1f, 5f);
            if (cc != null) cc.enabled = true;
            body.TakeDamage(99999f, Vector3.forward, 0f);
            bool died = body.IsDead;
            float t0 = Time.realtimeSinceStartup;
            while (body.IsDead && Time.realtimeSinceStartup - t0 < 8f) yield return null;
            float took = Time.realtimeSinceStartup - t0;
            bool alive = !body.IsDead && body.HP > 0f;
            var flat = player.transform.position; flat.y = 0f;
            bool atSpawn = Vector2.Distance(new Vector2(flat.x, flat.z), new Vector2(0f, -4f)) < 1.5f; // spawn (0,0.1,-4)
            bool goldOk = ctl.State.Gold == 180;
            bool animOk = anim != null && !anim.GetBool("IsDead");
            bool ok = died && alive && atSpawn && goldOk && animOk;
            results.Add($"PLAYERDEATH died={died} respawned={alive} in {took:F2}s atSpawn={atSpawn} gold 200->{ctl.State.Gold} animCleared={animOk} {Verdict(ok)}");
        }

        // NPC idle bob: villager + shopkeeper meshes breathe (local Y oscillates over ~2s).
        static System.Collections.IEnumerator NpcIdleTest(System.Collections.Generic.List<string> results)
        {
            var vil = GameObject.Find("Villager/Visual/MorionVillager_HD_v1");
            var popo = GameObject.Find("ShopStall/PopoHD");
            if (vil == null || popo == null) { results.Add($"NPCIDLE vil={(vil != null ? "y" : "n")} popo={(popo != null ? "y" : "n")} FAIL"); yield break; }
            float vMin = vil.transform.localPosition.y, vMax = vMin, pMin = popo.transform.localPosition.y, pMax = pMin;
            float t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 1.6f)
            {
                vMin = Mathf.Min(vMin, vil.transform.localPosition.y); vMax = Mathf.Max(vMax, vil.transform.localPosition.y);
                pMin = Mathf.Min(pMin, popo.transform.localPosition.y); pMax = Mathf.Max(pMax, popo.transform.localPosition.y);
                yield return null;
            }
            float vRange = vMax - vMin, pRange = pMax - pMin;
            bool ok = vRange > 0.01f && pRange > 0.01f;
            results.Add($"NPCIDLE vilRange={vRange:F3} popoRange={pRange:F3} {Verdict(ok)}");
        }

        // Monster death: hop/squash/puff then hidden (renderers + controller off); field monsters respawn alive at home.
        static System.Collections.IEnumerator DeathTest(System.Collections.Generic.List<string> results)
        {
            Combat.MonsterAI slime = null;
            foreach (var ai in FindObjectsByType<Combat.MonsterAI>(FindObjectsInactive.Exclude))
                if (ai.Data != null && ai.Data.Id == "slime" && !ai.GetComponent<Combat.Combatant>().IsDead) { slime = ai; break; }
            if (slime == null) { results.Add("DEATH no live slime FAIL"); yield break; }
            var body = slime.GetComponent<Combat.Combatant>();
            var home = slime.transform.position;
            body.TakeDamage(99999f, Vector3.forward, 0f);
            float t0 = Time.realtimeSinceStartup;
            while (!slime.Vanished && Time.realtimeSinceStartup - t0 < 3f) yield return null;
            float took = Time.realtimeSinceStartup - t0;
            bool hidden = slime.Vanished;
            foreach (var r in slime.GetComponentsInChildren<Renderer>()) hidden &= !r.enabled;
            bool respawnData = slime.Data.RespawnSeconds > 0f;
            slime.Respawn();
            yield return new WaitForSeconds(0.5f);
            bool alive = !body.IsDead && Mathf.Approximately(body.HP, body.MaxHP) && !slime.Vanished && slime.Respawns == 1;
            bool visible = true;
            foreach (var r in slime.GetComponentsInChildren<Renderer>()) visible &= r.enabled;
            bool scaleOk = slime.transform.localScale.y > 0.5f; // pop-in finished (not left squashed)
            bool ok = hidden && took < 2f && respawnData && alive && visible && scaleOk;
            results.Add($"DEATH vanished={hidden} in {took:F2}s respawnData={respawnData} respawned={alive} visible={visible} scale={scaleOk} {Verdict(ok)}");
        }

        // A monster in reach warns before it hurts, and a player swing lands shortly after the input.
        static System.Collections.IEnumerator CombatTimingTest(System.Collections.Generic.List<string> results)
        {
            yield return new WaitForSecondsRealtime(0.4f);
            var player = FindAnyObjectByType<Player.PlayerController>();
            Combat.MonsterAI slime = null;
            foreach (var ai in FindObjectsByType<Combat.MonsterAI>(FindObjectsInactive.Exclude))
                if (ai.Data != null && ai.Data.Id == "slime" && !ai.GetComponent<Combat.Combatant>().IsDead) { slime = ai; break; }
            if (player == null || slime == null) { results.Add("COMBAT_TIMING setup FAIL"); yield break; }
            var me = player.GetComponent<Combat.Combatant>();
            var foe = slime.GetComponent<Combat.Combatant>();
            var cc = player.GetComponent<CharacterController>();
            var back = player.transform.position;
            cc.enabled = false;
            player.transform.position = slime.transform.position + new Vector3(0f, 0f, -1.4f);
            cc.enabled = true;
            slime.Bind(player.transform);
            var full = player.State.ComputeStats();
            me.Init(full.MaxHP, full.Defense);
            yield return null;
            float hp0 = me.HP;
            // wait for the crouch to start (the monster may still be on cooldown), health must be untouched then
            float t0 = Time.time;
            while (slime.PoseScale.y > 0.95f && Time.time - t0 < 3f) yield return null;
            float crouchAt = Time.time;
            bool warned = slime.PoseScale.y <= 0.95f && Mathf.Approximately(me.HP, hp0);
            while (me.HP >= hp0 && Time.time - crouchAt < 1.5f) yield return null;
            float delay = Time.time - crouchAt;
            bool bit = me.HP < hp0;
            Debug.Log($"[MORION-COMBAT] crouchAfter={crouchAt - t0:F2}s hitAfterCrouch={delay:F2}s");

            // the bite's knockback may have pushed her out of reach (PC: swingHit=False once, rerun PASS):
            // stand her back in front of the slime, facing it, before the swing; give the strike up to 0.8 s
            cc.enabled = false;
            Vector3 toSlime = slime.transform.position - player.transform.position; toSlime.y = 0f;
            Vector3 face = toSlime.sqrMagnitude > 1e-4f ? toSlime.normalized : Vector3.forward;
            player.transform.SetPositionAndRotation(slime.transform.position - face * 1.2f, Quaternion.LookRotation(face));
            cc.enabled = true;
            yield return null;
            float foe0 = foe.HP;
            typeof(Player.PlayerController).GetMethod("DoAttack", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Invoke(player, new object[] { player.State.ComputeStats() });
            float ts = Time.realtimeSinceStartup;
            while (foe.HP >= foe0 && !foe.IsDead && Time.realtimeSinceStartup - ts < 0.8f) yield return null;
            bool landed = foe.HP < foe0 || foe.IsDead;

            cc.enabled = false;
            player.transform.position = back;
            cc.enabled = true;
            var stats = player.State.ComputeStats();
            me.Init(stats.MaxHP, stats.Defense);
            slime.Respawn();
            yield return new WaitForSeconds(0.5f);
            results.Add($"COMBAT_TIMING windup={warned} reaction={delay:F2}s monsterHit={bit} swingHit={landed} {Verdict(warned && bit && landed)}");
        }

        // B-009: every character's drawn body must sit on its controller (horizontal distance of render bounds center).
        static void VisualAlignTest(System.Collections.Generic.List<string> results)
        {
            var bad = new System.Collections.Generic.List<string>();
            int n = 0;
            void Check(Transform root, float tol)
            {
                Bounds? b = null;
                foreach (var r in root.GetComponentsInChildren<Renderer>())
                {
                    if (!r.enabled || r is ParticleSystemRenderer || r.name.StartsWith("Equip")) continue;
                    if (b == null) b = r.bounds; else { var bb = b.Value; bb.Encapsulate(r.bounds); b = bb; }
                }
                if (b == null) return;
                n++;
                var d = b.Value.center - root.position; d.y = 0f;
                if (d.magnitude > tol) bad.Add($"{root.name}:{d.magnitude:F1}m");
            }
            var player = FindAnyObjectByType<Morion.Player.PlayerController>();
            if (player != null)
            {
                var vis = player.transform.Find("Visual");
                if (vis != null) vis.localPosition = new Vector3(0f, 0.03f, 0f); // what the walk bob does
                Check(player.transform, 0.8f);
            }
            foreach (var ai in FindObjectsByType<Combat.MonsterAI>(FindObjectsInactive.Exclude)) Check(ai.transform, 1.5f);
            var villager = GameObject.Find("Villager");
            if (villager != null) Check(villager.transform, 0.8f);
            results.Add($"VISUAL_ALIGN checked={n} off=[{string.Join(",", bad)}] {Verdict(bad.Count == 0 && n >= 7)}");
        }

        // Shop: purchase rules on a fresh state, merchant + stock in the scene, window opens and blocks input.
        static void ShopTest(System.Collections.Generic.List<string> results)
        {
            var cat = Systems.ItemCatalog.Load();
            var st = new Systems.GameState { Level = 3, Gold = 100 };
            bool poor = !st.Buy(cat.Create("iron_longsword", 70), 120, out _, out var why1);
            bool bought = st.Buy(cat.Create("leaf_circlet", 70), 90, out var res, out _);
            bool paid = st.Gold == 10 && res == Systems.GameState.PickupResult.Equipped && st.GetEquipped(Morion.Data.ItemSlot.Head) != null;
            st.Gold = 1000;
            while (st.Inventory.Count < Systems.GameState.InventoryCapacity) st.Inventory.Add(cat.Create("traveler_tunic", 10));
            st.Equip(cat.Create("novice_sword", 50), out _);
            int before = st.Gold;
            bool fullRefused = !st.Buy(cat.Create("iron_longsword", 70), 120, out _, out var why2) && st.Gold == before;
            var keeper = FindAnyObjectByType<Systems.Shopkeeper>();
            int entries = keeper != null && keeper.Shop != null ? keeper.Shop.Entries.Length : 0;
            int wares = 0; bool blocked = false, closed = false;
            if (keeper != null)
            {
                var ui = ShopUI.Ensure();
                ui.Open(keeper.Shop, cat);
                wares = ui.WareCount; blocked = MenuState.AnyOpen;
                ui.Close(); closed = !MenuState.AnyOpen;
            }
            bool ok = poor && bought && paid && fullRefused && entries == 8 && wares == 8 && blocked && closed;
            results.Add($"SHOP poorRefused={poor}({why1}) buy={bought} paidEquipped={paid} fullRefused={fullRefused}({why2}) entries={entries} wares={wares} blocksInput={blocked} closed={closed} {Verdict(ok)}");
        }

        // Drop presentation: beam + icon spawn, run their course and clean up.
        static void LootFxTest(System.Collections.Generic.List<string> results)
        {
            var player = FindAnyObjectByType<Morion.Player.PlayerController>();
            var cat = Systems.ItemCatalog.Load();
            var fx = player != null ? Morion.Combat.LootFx.Spawn(player.transform.position + Vector3.right * 2f, cat.Create("moonlit_blade", 80), player.transform) : null;
            bool spawned = fx != null && Morion.Combat.LootFx.Active.Contains(fx);
            for (int i = 0; i < 200 && fx != null && !fx.Finished; i++) fx.Step(0.02f);
            bool finished = fx != null && fx.Finished && !Morion.Combat.LootFx.Active.Contains(fx);
            results.Add($"LOOTFX spawned={spawned} finished={finished} {Verdict(spawned && finished)}");
        }

        // Heroine parts: cape/hair clip/pouch submeshes switch to the tinted material only while their slot is worn.
        static void PartTintTest(System.Collections.Generic.List<string> results)
        {
            var tint = FindAnyObjectByType<Morion.Player.EquipPartTint>();
            var player = FindAnyObjectByType<Morion.Player.PlayerController>();
            var smr = tint != null ? tint.Target as SkinnedMeshRenderer : null;
            int subs = smr != null && smr.sharedMesh != null ? smr.sharedMesh.subMeshCount : 0;
            if (tint == null || player == null || subs != 4) { results.Add($"PARTS tint={tint != null} subMeshes={subs} FAIL"); return; }
            var cat = Systems.ItemCatalog.Load();
            var plain = new Systems.GameState();
            tint.Apply(plain);
            bool plainOk = !tint.IsTinted(1) && !tint.IsTinted(2) && !tint.IsTinted(3);
            var worn = new Systems.GameState { Level = 10 };
            worn.Equip(cat.Create("kings_mantle", 80), out _);
            worn.Equip(cat.Create("fox_charm", 80), out _);
            tint.Apply(worn);
            bool wornOk = tint.IsTinted(1) && !tint.IsTinted(2) && tint.IsTinted(3);
            var mpb = new MaterialPropertyBlock();
            smr.GetPropertyBlock(mpb, 1);
            var c = mpb.GetColor("_BaseColor");
            bool colorOk = c.g > c.r && c.g > c.b; // mantle tint is green
            player.ApplyEquipTint(); // back to the live state
            bool ok = plainOk && wornOk && colorOk;
            results.Add($"PARTS subMeshes={subs} plain={plainOk} worn={wornOk} capeColor={colorOk} {Verdict(ok)}");
        }

        // Icons: every item/skill asset has an icon; inventory grid (24 cells) and hotbar (8 slots) build in the player.
        static void IconTest(System.Collections.Generic.List<string> results)
        {
            int items = 0, itemIcons = 0, skills = 0, skillIcons = 0;
            foreach (var d in Resources.LoadAll<Morion.Data.ItemData>("MorionItems")) { if (d.Id.StartsWith("potion_")) continue; items++; if (IconLibrary.Item(d) != null) itemIcons++; }
            foreach (var s in Resources.LoadAll<Morion.Data.SkillData>("MorionSkills")) { skills++; if (IconLibrary.Skill(s) != null) skillIcons++; }
            var inv = FindAnyObjectByType<InventoryUI>(FindObjectsInactive.Include);
            int cells = 0;
            if (inv != null) { inv.SetOpen(true); cells = inv.CellCount; inv.SetOpen(false); }
            var caster = FindAnyObjectByType<SkillCaster>();
            if (caster != null) caster.RefreshHotbarNow();
            int slots = caster != null ? caster.HotbarSlotCount : 0;
            bool ok = items == 12 && itemIcons == items && skills == 8 && skillIcons == skills && cells == InventoryUI.Cols * InventoryUI.Rows && slots == 8;
            results.Add($"ICONS items={itemIcons}/{items} skills={skillIcons}/{skills} invCells={cells} hotbar={slots} {Verdict(ok)}");
        }

        // Hit feel: a crit on a live slime triggers hit stop, shake, flash, sparks, punch; all recover in real time.
        static System.Collections.IEnumerator FeelTest(System.Collections.Generic.List<string> results)
        {
            yield return new WaitForSecondsRealtime(0.4f); // let the boss-kill hit stop from KILL_LOOT finish
            var fb = Combat.HitFeedback.Instance;
            Combat.Combatant slime = null;
            foreach (var ai in FindObjectsByType<Combat.MonsterAI>(FindObjectsInactive.Exclude))
                if (ai.Data != null && ai.Data.Id == "slime" && !ai.GetComponent<Combat.Combatant>().IsDead) { slime = ai.GetComponent<Combat.Combatant>(); break; }
            var cam = UnityEngine.Camera.main != null ? UnityEngine.Camera.main.GetComponent<Camera.QuarterViewCamera>() : null;
            if (fb == null || slime == null || cam == null) { results.Add($"FEEL setup fb={fb != null} slime={slime != null} cam={cam != null} FAIL"); yield break; }
            bool dataOk = fb.Data != null && fb.Data.FlashMaterial != null && fb.Data.SparkMaterial != null;
            float ts0 = Time.timeScale;
            slime.TakeDamage(1f, Vector3.forward, 0f, crit: true);
            bool stop = Time.timeScale < 0.5f, shake = cam.Shaking, flash = fb.ActiveFlashes > 0, sparks = fb.Sparks.particleCount > 0;
            var punch = slime.GetComponent<Combat.HitPunch>();
            bool punched = punch != null && punch.Active;
            yield return new WaitForSecondsRealtime(0.4f);
            bool recovered = Mathf.Approximately(Time.timeScale, 1f) && fb.ActiveFlashes == 0 && !cam.Shaking && !punch.Active;
            bool ok = dataOk && Mathf.Approximately(ts0, 1f) && stop && shake && flash && sparks && punched && recovered;
            results.Add($"FEEL data={dataOk} hitStop={stop} shake={shake} flash={flash} sparks={sparks} punch={punched} recovered={recovered} {Verdict(ok)}");
        }

        // End-to-end in the real scene: starting kit worn, then killing the boss pays out its 100% loot entry.
        static void KillRewardTest(System.Collections.Generic.List<string> results)
        {
            var player = FindAnyObjectByType<Player.PlayerController>();
            var st = player != null ? player.State : null;
            if (st == null) { results.Add("KILL_LOOT player state missing FAIL"); return; }
            bool kitOk = st.EquippedWeapon?.Data.Id == Morion.Data.ItemDefinitions.NoviceSwordId
                && st.GetEquipped(Morion.Data.ItemSlot.Shield)?.Data.Id == Morion.Data.ItemDefinitions.NoviceShieldId;
            bool shieldShown = false;
            foreach (var t in player.GetComponentsInChildren<Transform>(true))
                if (t.name == "EquipShieldHD") shieldShown = t.gameObject.activeInHierarchy;

            Combat.Combatant boss = null;
            foreach (var ai in FindObjectsByType<Combat.MonsterAI>(FindObjectsInactive.Exclude))
                if (ai.Data != null && ai.Data.Id == "slime_king") boss = ai.GetComponent<Combat.Combatant>();
            if (boss == null) { results.Add("KILL_LOOT boss missing FAIL"); return; }
            int gold0 = st.Gold;
            boss.TakeDamage(99999f, Vector3.forward, 0f);
            bool mantle = st.Inventory.Exists(i => i.Data.Id == "kings_mantle") || st.GetEquipped(Morion.Data.ItemSlot.Torso)?.Data.Id == "kings_mantle";
            bool ok = kitOk && shieldShown && boss.IsDead && mantle && st.Gold > gold0;
            results.Add($"KILL_LOOT kit={kitOk} shieldShown={shieldShown} bossDead={boss.IsDead} mantle={mantle} gold {gold0}->{st.Gold} bag={st.Inventory.Count} {Verdict(ok)}");
        }

        // GOAL 3: catalog, equip rules, loot tables, save v2 + v1 migration.
        static void ItemTests(System.Collections.Generic.List<string> results)
        {
            var catalog = Systems.ItemCatalog.Load();
            var slots = new System.Collections.Generic.HashSet<Morion.Data.ItemSlot>();
            foreach (var d in catalog.All) slots.Add(d.Slot);
            results.Add($"ITEMS assets={catalog.FromAssets} count={catalog.All.Count} slots={slots.Count} {Verdict(catalog.FromAssets && catalog.All.Count == 14 && slots.Count == 5)}");

            // Equip rules
            var st = new Systems.GameState();
            st.EnsureDefaultJob(Morion.Data.JobDefinitions.CreateAll());
            float atk0 = st.ComputeStats().Attack;
            var r1 = st.Pickup(catalog.Create("novice_sword", 55));                 // empty slot -> equip
            float atk1 = st.ComputeStats().Attack;
            var r2 = st.Pickup(catalog.Create("iron_longsword", 80));               // better -> bag, flagged
            bool lockedRefused = !st.Equip(catalog.Create("moonlit_blade", 90), out var why); // Lv.4 needed
            var iron = st.Inventory.Find(i => i.Data.Id == "iron_longsword");
            st.Level = 2;
            bool swapped = st.Equip(iron, out _);
            bool oldInBag = st.Inventory.Exists(i => i.Data.Id == "novice_sword") && !st.Inventory.Contains(iron);
            float atk2 = st.ComputeStats().Attack;
            int gold0 = st.Gold;
            bool sold = st.Sell(st.Inventory.Find(i => i.Data.Id == "novice_sword")) && st.Gold > gold0;
            bool equipOk = r1 == Systems.GameState.PickupResult.Equipped && atk1 > atk0
                && r2 == Systems.GameState.PickupResult.Better && lockedRefused && swapped && oldInBag && atk2 > atk1 && sold;
            results.Add($"EQUIP pickup={r1}/{r2} lockRefused={lockedRefused}({why}) swap={swapped} oldToBag={oldInBag} atk {atk0:0}->{atk1:0}->{atk2:0} sold={sold} {Verdict(equipOk)}");

            // Loot: every monster has a table with known ids; seeded rates match the table
            var monsters = Resources.FindObjectsOfTypeAll<Morion.Data.MonsterData>(); // the 4 assets the scene references
            bool lootOk = monsters.Length == 4; string lootInfo = "";
            foreach (var m in monsters)
            {
                if (m.Loot == null || m.Loot.Length == 0) { lootOk = false; lootInfo += $" {m.Id}:none"; continue; }
                foreach (var e in m.Loot) if (catalog.Find(e.ItemId) == null) { lootOk = false; lootInfo += $" {m.Id}:bad({e.ItemId})"; }
            }
            var probe = new[] { new Morion.Data.LootEntry { ItemId = "fox_charm", Chance = 0.2f, QualityMin = 45, QualityMax = 90 } };
            var rng = new System.Random(1234);
            int hits = 0; bool qOk = true;
            for (int i = 0; i < 5000; i++)
                foreach (var (_, q) in Morion.Data.LootTable.Roll(probe, rng)) { hits++; qOk &= q >= 45 && q <= 90; }
            float rate = hits / 5000f;
            lootOk &= Mathf.Abs(rate - 0.2f) < 0.02f && qOk;
            results.Add($"LOOT monsters={monsters.Length}{lootInfo} rate={rate:0.000} qRange={qOk} {Verdict(lootOk)}");

            // Save v2 roundtrip (in memory, does not touch the player's save file)
            st.Pickup(catalog.Create("fox_charm", 70));
            st.Pickup(catalog.Create("leaf_circlet", 66));
            st.Pickup(catalog.Create("moonlit_blade", 91)); // Lv.4 item -> stays in the bag
            var json = JsonUtility.ToJson(st.ToSave(Vector3.zero));
            var back = new Systems.GameState();
            back.EnsureDefaultJob(Morion.Data.JobDefinitions.CreateAll());
            int skipped = back.ApplyItems(Morion.Core.SaveSystem.Parse(json), catalog);
            bool v2Ok = skipped == 0 && back.Inventory.Count >= 1 && back.Inventory.Exists(i => i.Data.Id == "moonlit_blade" && i.Quality == 91) && back.Equipped.Count == st.Equipped.Count && back.Inventory.Count == st.Inventory.Count
                && back.EquippedWeapon?.Data.Id == "iron_longsword" && back.EquippedWeapon.Quality == 80
                && Mathf.Approximately(back.ComputeStats().Attack, st.ComputeStats().Attack);
            results.Add($"SAVE2 equipped={back.Equipped.Count}/{st.Equipped.Count} bag={back.Inventory.Count}/{st.Inventory.Count} skipped={skipped} {Verdict(v2Ok)}");

            // v1 migration: weapon listed in both EquippedWeaponId and the inventory
            string v1 = "{\"Version\":1,\"Level\":3,\"XP\":5,\"Gold\":99,\"EquippedWeaponId\":\"novice_sword\",\"EquippedWeaponQuality\":88," +
                        "\"InventoryItemIds\":[\"novice_sword\",\"novice_sword\"],\"InventoryItemQualities\":[55,88]}";
            var mig = new Systems.GameState();
            var parsed = Morion.Core.SaveSystem.Parse(v1);
            mig.ApplyItems(parsed, catalog);
            bool migOk = parsed != null && parsed.Version == 1 && mig.Level == 3 && mig.Gold == 99
                && mig.EquippedWeapon?.Quality == 88 && mig.Inventory.Count == 1 && mig.Inventory[0].Quality == 55;
            results.Add($"MIGRATE v1 weaponQ={mig.EquippedWeapon?.Quality} bag={mig.Inventory.Count} {Verdict(migOk)}");
        }
    }
}
