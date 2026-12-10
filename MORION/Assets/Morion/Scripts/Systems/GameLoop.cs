using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Data;
using Morion.Player;
using Morion.Systems;
using Morion.Core;

namespace Morion
{
    // Connects combat outcomes to progression / inventory / save / HUD.
    public class GameLoop : MonoBehaviour
    {
        public JobData[] Jobs;
        public string[] StartingItemIds = { ItemDefinitions.NoviceSwordId, ItemDefinitions.NoviceShieldId };
        public int StartingItemQuality = 55;
        public ItemCatalog Catalog { get; private set; }
        private readonly System.Random _lootRng = new();
        private PlayerController _player;
        private HudController _hud;
        public int SlimeKills { get; private set; }
        private readonly List<GameObject> _damageTexts = new();

        public void Init(PlayerController player)
        {
            _player = player;
            _hud = FindFirstObjectByType<HudController>();
            Bgm.Ensure();
            BossBarUI.Ensure();
            WeatherSystem.Ensure();
            Catalog = ItemCatalog.Load();
            if (HitFeedback.Instance == null) new GameObject("HitFeedback").AddComponent<HitFeedback>();
            LoadJobs();
            _player.State.EnsureDefaultJob(Jobs);
            var body = GetComponent<Combatant>();
            if (body != null) body.OnDamaged += (c, dmg, crit) => Log($"피격 -{Mathf.RoundToInt(dmg)} HP {Mathf.RoundToInt(c.HP)}");

            foreach (var m in FindObjectsByType<MonsterAI>(FindObjectsSortMode.None))
            {
                var c = m.GetComponent<Combatant>();
                c.OnDied += HandleMonsterDeath;
            }
            // Load save if exists
            if (SaveSystem.TryLoad(out var save))
            {
                ApplySave(save);
                Log("저장 데이터 불러오기 완료");
            }
            else
            {
                foreach (var id in StartingItemIds)
                {
                    var it = Catalog.Create(id, StartingItemQuality);
                    if (it != null) _player.State.Equip(it, out _);
                }
                _player.State.RedPotions = 3;
                _player.State.BluePotions = 1;
                _player.ApplyEquipTint();
            }
            _player.ApplyJobVisual();
            _hud?.Refresh(_player);
        }

        public void LoadJobs()
        {
            if (Jobs != null && Jobs.Length > 0) return;
            var loaded = Resources.LoadAll<JobData>("MorionJobs");
            Jobs = loaded.Length > 0 ? loaded : JobDefinitions.CreateAll();
        }

        public JobData FindJob(string id) => JobDefinitions.FindById(Jobs, id);

        void HandleMonsterDeath(Combatant c)
        {
            var ai = c.GetComponent<MonsterAI>();
            if (ai == null || ai.Data == null) return;
            if (ai.Data.Id == "slime") SlimeKills++;
            var st = _player.State;
            st.Gold += ai.Data.GoldReward;
            bool leveled = st.GainXP(ai.Data.XPReward, out int lv);
            Log($"{ai.Data.DisplayName} 처치! +{ai.Data.XPReward} XP, +{ai.Data.GoldReward}골드");
            if (leveled)
            {
                Sfx.PlayLevelUp();
                Log($"레벨업! Lv.{st.Level} 공격력 {Mathf.RoundToInt(st.ComputeStats().Attack)}");
                var body = GetComponent<Combatant>();
                body?.Heal(st.ComputeStats().MaxHP);
            }
            int dropIndex = 0;
            foreach (var (id, q) in LootTable.Roll(ai.Data.Loot, _lootRng))
            {
                var drop = Catalog.Create(id, q);
                if (drop != null)
                {
                    GiveItem(drop, "드롭");
                    var offset = Quaternion.Euler(0f, dropIndex * 120f, 0f) * Vector3.forward * (dropIndex > 0 ? 0.8f : 0f);
                    LootFx.Spawn(c.transform.position + offset, drop, transform, dropIndex * 0.18f);
                    dropIndex++;
                }
                else Debug.LogWarning($"[MORION] loot item id not in catalog: {id}");
            }
        }

        // Every item reward goes through here so pickup rules and messages stay consistent.
        public void GiveItem(ItemInstance item, string source)
        {
            Sfx.PlayPickup();
            if (item.Data.Id == "potion_red") { _player.State.RedPotions++; Log("빨간 포션 획득! (R 키로 사용)"); return; }
            if (item.Data.Id == "potion_blue") { _player.State.BluePotions++; Log("파란 포션 획득! (F 키로 사용)"); return; }
            var st = _player.State;
            string label = $"[{ItemData.RarityName(item.Data.Rarity)}] {item.Data.DisplayName} Q{item.Quality}";
            switch (st.Pickup(item))
            {
                case GameState.PickupResult.Equipped: Log($"{source}: {label} 획득 — 빈 슬롯에 장착"); break;
                case GameState.PickupResult.Better: Log($"{source}: {label} 획득 ▲ 더 좋은 장비! (I키로 장착)"); break;
                case GameState.PickupResult.Sold: Log($"{source}: {label} — 가방이 가득 차 자동 판매 +{item.SellValue}G"); break;
                default: Log($"{source}: {label} 획득 (가방)"); break;
            }
            _player.ApplyEquipTint();
        }

        void ApplySave(SaveData save)
        {
            var st = _player.State;
            int skipped = st.ApplyItems(save, Catalog);
            if (skipped > 0) Debug.LogWarning($"[MORION] save had {skipped} unknown item ids (skipped)");

            LoadJobs();
            var savedJob = FindJob(save.JobId);
            if (savedJob != null) st.CurrentJob = savedJob;
            else st.EnsureDefaultJob(Jobs);

            var stats = st.ComputeStats();
            st.CurrentHP = Mathf.Clamp(save.HP, 0f, stats.MaxHP);
            st.CurrentMP = Mathf.Clamp(save.CurrentMP, 0f, stats.MaxMP);
            var body = GetComponent<Combatant>();
            body?.SetHealth(st.CurrentHP, stats.MaxHP);

            _player.ApplyEquipTint();
        }

        public void TryInteract()
        {
            var hits = Physics.OverlapSphere(transform.position, 2.6f);
            foreach (var h in hits)
            {
                var shop = h.GetComponentInParent<Shopkeeper>();
                if (shop != null) { shop.Open(this); return; }
                var npc = h.GetComponent<QuestGiver>();
                if (npc != null) { npc.Talk(); return; }
            }
            foreach (var h in hits)
            {
                var chest = h.GetComponent<Interactable>();
                if (chest != null && !chest.Consumed) { chest.Trigger(this); return; }
            }
        }

        public void GrantQuestReward(Morion.Data.QuestData quest)
        {
            var st = _player.State;
            st.Gold += quest.RewardGold;
            Log($"퀘스트 완료! {quest.Title} 보상: {quest.RewardGold}골드");
            var item = Catalog.Create(quest.RewardItemId, quest.RewardItemQuality);
            if (item != null) GiveItem(item, "퀘스트 보상");
        }

        public void GrantChestReward(Interactable chest)
        {
            _player.State.Gold += chest.RewardGold;
            Log($"보물상자! +{chest.RewardGold}골드");
            var item = Catalog.Create(chest.RewardItemId, chest.RewardQuality);
            if (item != null) GiveItem(item, "보물상자");
        }

        public void SwitchJobCycle()
        {
            if (_player == null || _player.State == null) return;
            LoadJobs();
            var st = _player.State;
            st.EnsureDefaultJob(Jobs);

            int idx = -1;
            for (int i = 0; i < Jobs.Length; i++)
                if (Jobs[i] != null && st.CurrentJob != null && Jobs[i].Id == st.CurrentJob.Id) { idx = i; break; }

            for (int n = 1; n <= Jobs.Length; n++)
            {
                var cand = Jobs[(idx + n) % Jobs.Length];
                if (cand == null) continue;
                if (st.SwitchJob(cand))
                {
                    var stats = st.ComputeStats();
                    var body = GetComponent<Combatant>();
                    body?.SetHealth(st.CurrentHP, stats.MaxHP);
                    _player.ApplyJobVisual();
                    Log($"직업 전환: {cand.DisplayName} (공격 {Mathf.RoundToInt(stats.Attack)} · HP {Mathf.RoundToInt(stats.MaxHP)} · MP {Mathf.RoundToInt(stats.MaxMP)})");
                    _hud?.Refresh(_player);
                    return;
                }
            }
            Log("전환 가능한 직업이 없습니다 (레벨/잠금 확인)");
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape) && !ShopUI.IsOpen && !InventoryUI.IsOpen) PauseMenu.Ensure().TogglePause();
            if (!MenuState.AnyOpen && Input.GetKeyDown(KeyCode.Tab)) SwitchJobCycle();
            if (!MenuState.AnyOpen && Input.GetKeyDown(KeyCode.E)) TryInteract();
            if (Input.GetKeyDown(KeyCode.F5)) SaveNow();
            if (Input.GetKeyDown(KeyCode.F9)) ReloadSave();
            _hud?.Refresh(_player);
        }

        public void SaveNow()
        {
            bool ok = SaveSystem.Save(_player.State.ToSave(transform.position));
            Log(ok ? "저장 완료 (F5)" : "저장 실패");
        }

        public void ReloadSave()
        {
            if (SaveSystem.TryLoad(out var s)) { ApplySave(s); Log("불러오기 완료 (F9)"); }
            else Log("저장 데이터 없음");
        }

        public void Log(string msg)
        {
            _hud?.PushLog(msg);
            Debug.Log($"[MORION] {msg}");
        }

        public void SpawnDamageNumber(Vector3 pos, string text)
        {
            var go = new GameObject("DmgNum");
            go.transform.position = pos;
            var tm = go.AddComponent<TextMesh>();
            tm.text = text; tm.fontSize = 48; tm.characterSize = 0.08f;
            tm.color = text.Contains("CRIT") ? new Color(1f, 0.75f, 0.2f) : Color.white;
            tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center;
            _damageTexts.Add(go);
            // face camera each frame in Update via simple lookat in coroutine-less way: store, billboard in LateUpdate
            Destroy(go, 0.9f);
        }

        void LateUpdate()
        {
            var cam = UnityEngine.Camera.main;
            if (cam == null) return;
            for (int i = _damageTexts.Count - 1; i >= 0; i--)
            {
                var go = _damageTexts[i];
                if (go == null) { _damageTexts.RemoveAt(i); continue; }
                go.transform.position += Vector3.up * Time.deltaTime * 1.2f;
                go.transform.rotation = cam.transform.rotation;
            }
        }
    }

    public class Interactable : MonoBehaviour
    {
        public string RewardItemId = "leaf_circlet";
        public int RewardQuality = 88;
        public int RewardGold = 30;
        public bool Consumed { get; private set; }
        public void Trigger(GameLoop loop)
        {
            if (Consumed) return;
            Consumed = true;
            var lid = transform.Find("Lid");
            if (lid != null) lid.localRotation = Quaternion.Euler(-100f, 0f, 0f);
            loop.GrantChestReward(this);
        }
    }
}
