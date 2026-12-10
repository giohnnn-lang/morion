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
        public ItemData NoviceSword;
        private PlayerController _player;
        private HudController _hud;
        public int SlimeKills { get; private set; }
        private readonly List<GameObject> _damageTexts = new();

        public void Init(PlayerController player)
        {
            _player = player;
            _hud = FindFirstObjectByType<HudController>();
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
            else if (NoviceSword != null)
            {
                _player.State.EquipWeapon(new ItemInstance(NoviceSword, 55));
                _player.ApplyEquipTint();
            }
            _hud?.Refresh(_player);
        }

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
                Log($"레벨업! Lv.{st.Level} 공격력 {Mathf.RoundToInt(st.ComputeStats().Attack)}");
                var body = GetComponent<Combatant>();
                body?.Heal(st.ComputeStats().MaxHP);
            }
            // Rare drop: better sword from monsters (40%)
            if (NoviceSword != null && Random.value < 0.4f)
            {
                var drop = new ItemInstance(NoviceSword, Random.Range(60, 96));
                st.Inventory.Add(drop);
                Log($"아이템 획득: {drop.Data.DisplayName} (품질 {drop.Quality}) — 자동 장착");
                st.EquipWeapon(drop);
                _player.ApplyEquipTint();
            }
        }

        void ApplySave(SaveData save)
        {
            var st = _player.State;
            st.Level = Mathf.Max(1, save.Level); st.XP = save.XP; st.Gold = save.Gold;
            if (save.InventoryItemIds != null && NoviceSword != null)
            {
                for (int i = 0; i < save.InventoryItemIds.Length; i++)
                {
                    if (save.InventoryItemIds[i] == NoviceSword.Id)
                        st.Inventory.Add(new ItemInstance(NoviceSword, save.InventoryItemQualities[i]));
                }
            }
            string eqId = save.EquippedWeaponId;
            if (!string.IsNullOrEmpty(eqId) && NoviceSword != null && eqId == NoviceSword.Id)
                st.EquipWeapon(new ItemInstance(NoviceSword, save.EquippedWeaponQuality));
            _player.ApplyEquipTint();
        }

        public void TryInteract()
        {
            var hits = Physics.OverlapSphere(transform.position, 2.6f);
            foreach (var h in hits)
            {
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
            if (NoviceSword != null)
            {
                var item = new ItemInstance(NoviceSword, quest.RewardItemQuality);
                st.Inventory.Add(item);
                st.EquipWeapon(item);
                _player.ApplyEquipTint();
            }
            Log($"퀘스트 완료! {quest.Title} 보상: {quest.RewardGold}골드 + 강화 장비(품질 {quest.RewardItemQuality})");
        }

        public void GrantChestReward()
        {
            if (NoviceSword == null) { Log("상자: (아이템 데이터 없음)"); return; }
            var item = new ItemInstance(NoviceSword, 88);
            _player.State.Inventory.Add(item);
            _player.State.EquipWeapon(item);
            _player.State.Gold += 30;
            _player.ApplyEquipTint();
            Log("보물상자! 전설급 목검(품질88) 장착 +30골드");
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.E)) TryInteract();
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
        public bool Consumed { get; private set; }
        public void Trigger(GameLoop loop)
        {
            if (Consumed) return;
            Consumed = true;
            var lid = transform.Find("Lid");
            if (lid != null) lid.localRotation = Quaternion.Euler(-100f, 0f, 0f);
            loop.GrantChestReward();
        }
    }
}
