using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Morion.Combat;
using Morion.Core;
using Morion.Data;
using Morion.Player;

namespace Morion
{
    // All-skills caster: 8 skills (hotkeys 1-8), level locks, MP cost, cooldowns, hotbar HUD.
    public class SkillCaster : MonoBehaviour
    {
        public SkillData[] Skills;
        public Text HotbarText;

        private PlayerController _player;
        private Combatant _body;
        private CharacterController _cc;
        private Animator _animator;
        private readonly Dictionary<string, float> _cdEnd = new();

        class Proj { public Transform T; public Vector3 Vel; public float Dmg; public float LifeEnd; public Color Col; public bool Crit; }
        class Fx { public Transform T; public float End; public Vector3 From; public Vector3 To; }
        private readonly List<Proj> _projs = new();
        private readonly List<Fx> _fxs = new();
        private static readonly Dictionary<Color, Material> MatCache = new();

        static Material Mat(Color c, bool transparent = false)
        {
            var key = transparent ? new Color(c.r, c.g, c.b, 0.35f) : c;
            if (MatCache.TryGetValue(key, out var m)) return m;
            m = new Material(Shader.Find("Standard"));
            m.color = key;
            m.SetColor("_EmissionColor", c * 0.55f);
            if (transparent)
            {
                m.SetFloat("_Mode", 3f);
                m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                m.SetInt("_ZWrite", 0);
                m.DisableKeyword("_ALPHATEST_ON");
                m.EnableKeyword("_ALPHABLEND_ON");
                m.renderQueue = 3000;
            }
            MatCache[key] = m;
            return m;
        }

        void Awake()
        {
            _player = GetComponent<PlayerController>();
            _body = GetComponent<Combatant>();
            _cc = GetComponent<CharacterController>();
            LoadSkills();
        }

        public void LoadSkills()
        {
            if (Skills == null || Skills.Length == 0)
            {
                var loaded = Resources.LoadAll<SkillData>("MorionSkills");
                Skills = loaded.Length > 0 ? loaded : SkillDefinitions.CreateAll();
            }
            System.Array.Sort(Skills, (a, b) => a.Slot.CompareTo(b.Slot));
        }

        public float CooldownRemaining(SkillData s)
            => _cdEnd.TryGetValue(s.Id, out var end) ? Mathf.Max(0f, end - Time.time) : 0f;

        void Update()
        {
            var st = _player != null ? _player.State : null;
            if (st != null) st.CurrentMP = Mathf.Min(st.ComputeStats().MaxMP, st.CurrentMP + 2f * Time.deltaTime);

            for (int i = 1; i <= 8; i++)
                if (!Morion.MenuState.AnyOpen && Input.GetKeyDown(KeyCode.Alpha1 + (i - 1))) TryCastBySlot(i);

            UpdateProjectiles();
            UpdateFx();
            UpdateHotbar();
        }

        public bool TryCastBySlot(int slot)
        {
            if (_player == null || _player.State == null) return false;
            SkillData s = null;
            foreach (var x in Skills) if (x.Slot == slot) { s = x; break; }
            if (s == null) return false;
            return TryCast(s);
        }

        public bool TryCast(SkillData s)
        {
            var st = _player.State;
            var loop = GetComponent<GameLoop>();
            if (!SkillData.IsUnlocked(s, st.Level)) { loop?.Log($"{s.DisplayName}: Lv.{s.RequiredLevel}에서 해금"); return false; }
            var job = st.CurrentJob;
            if (job != null && !job.AllowsSkill(s)) { loop?.Log($"{s.DisplayName}: {job.DisplayName} 스킬이 아님 (Tab으로 직업 전환)"); return false; }
            if (CooldownRemaining(s) > 0f) { loop?.Log($"{s.DisplayName}: 쿨다운 {CooldownRemaining(s):F1}초"); return false; }
            float mpCost = job != null ? job.GetEffectiveMPCost(s) : s.MPCost;
            if (st.CurrentMP < mpCost) { loop?.Log($"{s.DisplayName}: 마나 부족 ({Mathf.RoundToInt(st.CurrentMP)}/{Mathf.RoundToInt(mpCost)})"); return false; }

            st.CurrentMP -= mpCost;
            (_animator ??= GetComponentInChildren<Animator>())?.SetTrigger("Cast");
            Systems.Sfx.PlaySkill();
            _cdEnd[s.Id] = Time.time + (job != null ? job.GetEffectiveCooldown(s) : s.CooldownSeconds);
            var stats = st.ComputeStats();
            bool crit = Random.value < stats.CritChance;
            float dmg = SkillData.ComputeDamage(s, stats, crit) * (job != null ? job.GetDamageMultiplier(s) : 1f);
            string pfx = crit ? "CRIT " : "";

            switch (s.Kind)
            {
                case SkillKind.AoE:
                    HitSphere(transform.position, s.Radius, dmg, pfx, 7f, s);
                    SpawnFlash(transform.position + Vector3.up * 0.8f, s.Radius, s.EffectColor);
                    loop?.Log($"{s.DisplayName}!");
                    break;
                case SkillKind.Nova:
                    HitSphere(transform.position, s.Radius, dmg, pfx, 4f, s);
                    SpawnFlash(transform.position + Vector3.up * 0.8f, s.Radius, s.EffectColor);
                    loop?.Log($"{s.DisplayName}! (슬로우)");
                    break;
                case SkillKind.Single:
                    HitSphere(transform.position + transform.forward * 1.6f, s.Radius, dmg, pfx, 12f, s);
                    loop?.Log($"{s.DisplayName}!");
                    break;
                case SkillKind.Projectile:
                    SpawnProjectile(transform.forward, dmg, crit, s);
                    loop?.Log($"{s.DisplayName}!");
                    break;
                case SkillKind.MultiProjectile:
                    foreach (float a in new[] { -14f, 0f, 14f })
                        SpawnProjectile(Quaternion.Euler(0, a, 0) * transform.forward, dmg, crit, s);
                    loop?.Log($"{s.DisplayName}!");
                    break;
                case SkillKind.DashStrike:
                    if (!DashStrike(s, dmg, pfx)) { SpendRefund(s, mpCost); return false; }
                    loop?.Log($"{s.DisplayName}!");
                    break;
                case SkillKind.Heal:
                {
                    float amount = (s.HealBase + stats.Attack * 1.5f) * (job != null ? job.HealMultiplier : 1f);
                    float before = _body.HP;
                    _body.Heal(amount);
                    SpawnFlash(transform.position + Vector3.up * 1.2f, 1.2f, s.EffectColor);
                    loop?.Log($"{s.DisplayName} +{Mathf.RoundToInt(_body.HP - before)} HP");
                    break;
                }
                case SkillKind.Shield:
                {
                    float amount = (s.HealBase + stats.Attack * 1.0f) * (job != null ? job.ShieldMultiplier : 1f);
                    _body.Shield += amount;
                    SpawnShield(s);
                    loop?.Log($"{s.DisplayName}! 보호막 +{Mathf.RoundToInt(amount)} ({s.Duration:F0}초)");
                    break;
                }
            }
            return true;
        }

        void SpendRefund(SkillData s, float mpCost)
        {
            _player.State.CurrentMP += mpCost;
            _cdEnd.Remove(s.Id);
            GetComponent<GameLoop>()?.Log($"{s.DisplayName}: 사정거리 내 적 없음");
        }

        bool DashStrike(SkillData s, float dmg, string pfx)
        {
            Combatant best = null; float bestD = s.Range;
            foreach (var c in FindObjectsByType<Combatant>(FindObjectsInactive.Exclude))
            {
                if (c.IsPlayer || c.IsDead) continue;
                float d = Vector3.Distance(transform.position, c.transform.position);
                if (d < bestD) { bestD = d; best = c; }
            }
            if (best == null) return false;
            Vector3 dir = (transform.position - best.transform.position); dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) dir = -best.transform.forward;
            Vector3 dest = best.transform.position + dir.normalized * 1.6f;
            dest.y = transform.position.y;
            if (_cc != null) _cc.enabled = false;
            transform.position = dest;
            if (_cc != null) _cc.enabled = true;
            transform.rotation = Quaternion.LookRotation((best.transform.position - transform.position).normalized);
            SpawnFlash(transform.position + Vector3.up, 1.4f, s.EffectColor);
            float dealt = best.TakeDamage(dmg, best.transform.position - (dest + Vector3.up), 9f, pfx.Contains("CRIT"));
            GetComponent<GameLoop>()?.SpawnDamageNumber(best.transform.position + Vector3.up * 1.6f, pfx + Mathf.RoundToInt(dealt));
            return true;
        }

        void HitSphere(Vector3 center, float radius, float raw, string pfx, float knock, SkillData s)
        {
            var loop = GetComponent<GameLoop>();
            foreach (var hit in Physics.OverlapSphere(center, radius))
            {
                var c = hit.GetComponent<Combatant>();
                if (c == null || c.IsPlayer || c.IsDead) continue;
                float dealt = c.TakeDamage(raw, hit.transform.position - transform.position, knock, pfx.Contains("CRIT"));
                loop?.SpawnDamageNumber(hit.transform.position + Vector3.up * 1.6f, pfx + Mathf.RoundToInt(dealt));
                if (s.Kind == SkillKind.Nova)
                {
                    var ai = c.GetComponent<MonsterAI>();
                    if (ai != null) { ai.SlowFactor = s.SlowFactor; ai.SlowUntil = Time.time + s.Duration; }
                }
            }
        }

        void SpawnProjectile(Vector3 dir, float dmg, bool crit, SkillData s)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "SkillProj_" + s.Id;
            go.transform.position = transform.position + Vector3.up * 1.2f + dir.normalized * 0.8f;
            go.transform.localScale = Vector3.one * 0.35f;
            go.GetComponent<Renderer>().sharedMaterial = Mat(s.EffectColor);
            var col = go.GetComponent<Collider>(); if (col != null) Destroy(col);
            float speed = 18f;
            _projs.Add(new Proj { T = go.transform, Vel = dir.normalized * speed, Dmg = dmg, LifeEnd = Time.time + s.Range / speed, Col = s.EffectColor, Crit = crit });
        }

        void UpdateProjectiles()
        {
            for (int i = _projs.Count - 1; i >= 0; i--)
            {
                var p = _projs[i];
                if (p.T == null || Time.time > p.LifeEnd) { if (p.T != null) Destroy(p.T.gameObject); _projs.RemoveAt(i); continue; }
                p.T.position += p.Vel * Time.deltaTime;
                bool dead = false;
                foreach (var c in FindObjectsByType<Combatant>(FindObjectsInactive.Exclude))
                {
                    if (c.IsPlayer || c.IsDead) continue;
                    if (Vector3.Distance(p.T.position, c.transform.position + Vector3.up * 0.8f) < 1.1f)
                    {
                        float dealt = c.TakeDamage(p.Dmg, p.Vel, 5f, p.Crit);
                        GetComponent<GameLoop>()?.SpawnDamageNumber(c.transform.position + Vector3.up * 1.6f, (p.Crit ? "CRIT " : "") + Mathf.RoundToInt(dealt));
                        SpawnFlash(p.T.position, 1.0f, p.Col);
                        dead = true; break;
                    }
                }
                if (dead) { Destroy(p.T.gameObject); _projs.RemoveAt(i); }
            }
        }

        void SpawnFlash(Vector3 pos, float radius, Color col)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "SkillFx";
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * 0.2f;
            go.GetComponent<Renderer>().sharedMaterial = Mat(col);
            var col2 = go.GetComponent<Collider>(); if (col2 != null) Destroy(col2);
            _fxs.Add(new Fx { T = go.transform, End = Time.time + 0.3f, From = Vector3.one * 0.2f, To = new Vector3(radius * 2f, radius * 0.5f, radius * 2f) });
        }

        void SpawnShield(SkillData s)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "BarrierBubble";
            go.transform.SetParent(transform);
            go.transform.localPosition = Vector3.up * 1.0f;
            go.transform.localScale = Vector3.one * 2.3f;
            go.GetComponent<Renderer>().sharedMaterial = Mat(new Color(s.EffectColor.r, s.EffectColor.g, s.EffectColor.b, 0.35f), transparent: true);
            var col = go.GetComponent<Collider>(); if (col != null) Destroy(col);
            Destroy(go, s.Duration);
        }

        void UpdateFx()
        {
            for (int i = _fxs.Count - 1; i >= 0; i--)
            {
                var f = _fxs[i];
                if (f.T == null || Time.time > f.End) { if (f.T != null) Destroy(f.T.gameObject); _fxs.RemoveAt(i); continue; }
                float spawnT = f.End - 0.3f;
                float t = Mathf.Clamp01((Time.time - spawnT) / 0.3f);
                f.T.localScale = Vector3.Lerp(f.From, f.To, t);
            }
        }

        // Hotbar: a row of icon slots at the bottom center (key, cooldown shade, lock/mana state, name)
        // plus a one-line header in HotbarText. Built from code under the HUD canvas on first use.
        private IconSlot[] _slots;
        private Text[] _slotNames;
        public int HotbarSlotCount => _slots?.Length ?? 0;
        const float SlotSize = 62f, SlotStep = 72f;

        void EnsureHotbar()
        {
            if (_slots != null || HotbarText == null || Skills == null) return;
            var canvas = HotbarText.canvas != null ? HotbarText.canvas.transform : HotbarText.transform.parent;
            var row = IconSlot.Rect("SkillHotbarRow", canvas, new Vector2(0.5f, 0f), new Vector2(0, 128), new Vector2(SlotStep * Skills.Length, SlotSize + 22));
            _slots = new IconSlot[Skills.Length];
            _slotNames = new Text[Skills.Length];
            for (int i = 0; i < Skills.Length; i++)
            {
                float x = (i - (Skills.Length - 1) * 0.5f) * SlotStep;
                _slots[i] = IconSlot.Create($"Skill{i}", row, new Vector2(0.5f, 1f), new Vector2(x, 0), SlotSize);
                var nr = IconSlot.Rect($"Name{i}", row, new Vector2(0.5f, 0f), new Vector2(x, 0), new Vector2(SlotStep, 20));
                _slotNames[i] = IconSlot.Label("Text", nr, 12, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one);
            }
            var hr = HotbarText.rectTransform;
            hr.SetParent(row, false);
            hr.anchorMin = hr.anchorMax = hr.pivot = new Vector2(0.5f, 1f);
            hr.anchoredPosition = new Vector2(0, 24); hr.sizeDelta = new Vector2(SlotStep * Skills.Length, 22);
            HotbarText.alignment = TextAnchor.MiddleCenter;
            HotbarText.fontSize = 14;
            HotbarText.supportRichText = true;
        }

        public void RefreshHotbarNow() => UpdateHotbar();

        // Editor capture: draw the hotbar for a given state without a running player.
        private Morion.Systems.GameState _preview;
        Morion.Systems.GameState HotbarState => _player != null && _player.State != null ? _player.State : _preview;
        public void PreviewHotbar(Morion.Systems.GameState st, string cooldownId, float remaining)
        {
            _preview = st;
            if (Skills == null || Skills.Length == 0) LoadSkills();
            if (cooldownId != null) _cdEnd[cooldownId] = Time.time + remaining;
            UpdateHotbar();
        }

        void UpdateHotbar()
        {
            var st = HotbarState;
            if (HotbarText == null || st == null) return;
            EnsureHotbar();
            var job = st.CurrentJob;
            HotbarText.text = $"<b>{job?.DisplayName ?? "-"}</b> · 숫자키 1-8 · Tab 직업전환";
            for (int i = 0; _slots != null && i < Skills.Length; i++)
            {
                var s = Skills[i];
                var slot = _slots[i];
                float effMp = job != null ? job.GetEffectiveMPCost(s) : s.MPCost;
                float cd = CooldownRemaining(s);
                bool jobLock = job != null && !job.AllowsSkill(s);
                bool lvLock = !SkillData.IsUnlocked(s, st.Level);
                bool noMp = st.CurrentMP < effMp;
                Color frame, tint;
                string bottom = "";
                if (jobLock) { frame = new Color(0.25f, 0.24f, 0.3f); tint = new Color(0.32f, 0.32f, 0.36f); bottom = "<color=#9A94B0>직업</color>"; }
                else if (lvLock) { frame = new Color(0.3f, 0.28f, 0.34f); tint = new Color(0.4f, 0.38f, 0.42f); bottom = $"<color=#FF8A8A>Lv.{s.RequiredLevel}</color>"; }
                else if (cd > 0f) { frame = new Color(0.55f, 0.55f, 0.62f); tint = new Color(0.75f, 0.75f, 0.8f); bottom = $"{cd:F1}"; }
                else if (noMp) { frame = new Color(0.35f, 0.5f, 0.95f); tint = new Color(0.55f, 0.62f, 1f); bottom = "<color=#9CC0FF>MP</color>"; }
                else { frame = new Color(1f, 0.86f, 0.45f); tint = Color.white; }
                slot.Set(IconLibrary.Skill(s), frame, tint);
                slot.SetShade(cd > 0f && !jobLock && !lvLock ? cd / Mathf.Max(0.01f, s.CooldownSeconds) : 0f);
                slot.TopLeft.text = s.Slot.ToString();
                slot.TopRight.text = $"<size=11><color=#A8D0FF>{Mathf.RoundToInt(effMp)}</color></size>";
                slot.Bottom.text = bottom;
                _slotNames[i].text = jobLock || lvLock ? $"<color=#8A84A0>{s.DisplayName}</color>" : s.DisplayName;
            }
        }
    }
}
