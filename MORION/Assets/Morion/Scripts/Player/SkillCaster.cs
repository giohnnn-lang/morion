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
    public partial class SkillCaster : MonoBehaviour
    {
        public SkillData[] Skills;
        public Text HotbarText;

        private PlayerController _player;
        private Combatant _body;
        private CharacterController _cc;
        private Animator _animator;
        private readonly Dictionary<string, float> _cdEnd = new();

        class Proj { public Transform T; public Vector3 Vel; public float Dmg; public float LifeEnd; public float Born; public Color Col; public bool Crit; public SkillData Skill; public bool Fire; public Combatant FireFrom; public float Heat; public float Hiss; }   // Fire*: SkillCaster.FireArrow; Hiss: SkillCaster.ShotHiss
        class Fx { public Transform T; public float End; public float Life; public Vector3 From; public Vector3 To; public Material Mat; public Color Base; public bool Pulse; }
        class Pending { public float At; public System.Action Act; }
        private readonly List<Proj> _projs = new();
        private readonly List<Fx> _fxs = new();
        private readonly List<Pending> _pending = new();
        public int PendingCount => _pending.Count;
        private static readonly Dictionary<string, Material> MatCache = new();

        // HDR additive glow (URP Unlit): color values >1 so the bloom volume picks skills up.
        // (The old Standard material set _EmissionColor without the _EMISSION keyword, so nothing glowed.)
        static Material GlowMat(Color c, float intensity = 2.2f, float alpha = 1f)
        {
            string key = $"{c.r:F2},{c.g:F2},{c.b:F2}|{intensity:F1}|{alpha:F2}";
            if (MatCache.TryGetValue(key, out var m)) return m;
            m = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            m.SetFloat("_Surface", 1f); // transparent
            m.SetFloat("_Blend", 2f);   // additive
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
            m.SetInt("_ZWrite", 0);
            m.SetColor("_BaseColor", new Color(c.r * intensity, c.g * intensity, c.b * intensity, alpha));
            m.renderQueue = 3000;
            MatCache[key] = m;
            return m;
        }

        static Material TrailMat(Color c)
        {
            string key = $"trail|{c.r:F2},{c.g:F2},{c.b:F2}";
            if (MatCache.TryGetValue(key, out var m)) return m;
            m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            m.SetFloat("_Surface", 1f);
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
            m.SetInt("_ZWrite", 0);
            m.SetColor("_BaseColor", new Color(c.r * 0.9f, c.g * 0.9f, c.b * 0.9f, 0.5f));
            m.renderQueue = 3000;
            MatCache[key] = m;
            return m;
        }

        static Material Mat(Color c, bool transparent = false)
            => transparent ? GlowMat(c, 1.2f, 0.35f) : GlowMat(c);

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
            if (st != null && !RegenHoldForTest) st.CurrentMP = Mathf.Min(st.ComputeStats().MaxMP, st.CurrentMP + 2f * Time.deltaTime);

            for (int i = 1; i <= 8; i++)
                if (!Morion.MenuState.AnyOpen && Input.GetKeyDown(KeyCode.Alpha1 + (i - 1))) TryCastBySlot(i);

            for (int i = _pending.Count - 1; i >= 0; i--)
                if (Time.time >= _pending[i].At) { var act = _pending[i].Act; _pending.RemoveAt(i); act(); }

            UpdateProjectiles();
            UpdateFx();
            StepHealBloom(Time.deltaTime);   // SkillCaster.HealBloom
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
            int hb = SlotIndexOf(s);
            if (!SkillData.IsUnlocked(s, st.Level)) { loop?.Log($"{s.DisplayName}: Lv.{s.RequiredLevel}에서 해금"); HotbarDeny(hb); return false; }
            var job = st.CurrentJob;
            if (job != null && !job.AllowsSkill(s)) { loop?.Log($"{s.DisplayName}: {job.DisplayName} 스킬이 아님 (Tab으로 직업 전환)"); HotbarDeny(hb); return false; }
            if (CooldownRemaining(s) > 0f) { loop?.Log($"{s.DisplayName}: 쿨다운 {CooldownRemaining(s):F1}초"); HotbarDeny(hb); return false; }
            float mpCost = job != null ? job.GetEffectiveMPCost(s) : s.MPCost;
            if (st.CurrentMP < mpCost) { loop?.Log($"{s.DisplayName}: 마나 부족 ({Mathf.RoundToInt(st.CurrentMP)}/{Mathf.RoundToInt(mpCost)})"); HotbarDeny(hb); RaiseManaShort(st.CurrentMP, mpCost); return false; }   // SkillCaster.ManaShort

            // DashStrike validates its target now (refund if none); the actual effect lands
            // after the cast wind-up so visuals match the Cast animation release.
            Combatant dashTarget = null;
            if (s.Kind == SkillKind.DashStrike)
            {
                dashTarget = FindDashTarget(s);
                if (dashTarget == null) { SpendRefund(s, mpCost); return false; }
            }

            st.CurrentMP -= mpCost;
            StarStaffSpent(mpCost);   // SkillCaster.StarStaff: the star staff sends part of it back as falling stardust
            HotbarPress(hb);
            OnCastBegin(s, CastDelay(s.Kind));
            (_animator ??= GetComponentInChildren<Animator>())?.SetTrigger("Cast");
            Systems.Sfx.PlaySkill();
            _cdEnd[s.Id] = Time.time + (job != null ? job.GetEffectiveCooldown(s) : s.CooldownSeconds);
            var stats = st.ComputeStats();
            bool crit = Random.value < stats.CritChance;
            float dmg = SkillData.ComputeDamage(s, stats, crit) * (job != null ? job.GetDamageMultiplier(s) : 1f);
            LinkCast(s, ref dmg);   // SkillCaster.Link: a different skill soon after the last links to it
            string pfx = crit ? "CRIT " : "";
            var target = dashTarget;
            _pending.Add(new Pending { At = Time.time + CastDelay(s.Kind), Act = () => ExecuteSkill(s, dmg, crit, pfx, target) });
            return true;
        }

        partial void OnCastBegin(SkillData s, float delay);   // SkillCaster.Sigil.cs
        partial void StarStaffSpent(float mpCost);   // SkillCaster.StarStaff
        partial void HealBloomCast(Vector3 at, float amount);   // SkillCaster.HealBloom
        partial void StepHealBloom(float dt);                   // SkillCaster.HealBloom

        static float CastDelay(SkillKind k) => k switch
        {
            SkillKind.Projectile or SkillKind.MultiProjectile => 0.28f,
            SkillKind.Heal => 0.30f,
            SkillKind.Shield => 0.20f,
            SkillKind.AoE or SkillKind.Nova => 0.18f,
            SkillKind.DashStrike => 0.06f,
            _ => 0.14f
        };

        void ExecuteSkill(SkillData s, float dmg, bool crit, string pfx, Combatant dashTarget)
        {
            var st = _player.State;
            var loop = GetComponent<GameLoop>();
            var stats = st.ComputeStats();
            var job = st.CurrentJob;
            switch (s.Kind)
            {
                case SkillKind.AoE:
                    HitSphere(transform.position, s.Radius, dmg, pfx, 7f, s);
                    WhirlFollowUp(s, dmg, pfx);   // SkillCaster.WhirlTicks: a few more spins that gather the crowd
                    _player.BeginWhirlSpin(WhirlTickCount(UiSkin.Look, WhirlTicksLive), UiSkin.Look.WhirlTickGap);   // PlayerController.WhirlSpin
                    GrassReact(s.Kind, transform.position);
                    SpawnFlash(transform.position + Vector3.up * 0.8f, s.Radius, s.EffectColor);
                    Combat.CombatFx.Ring(transform.position, s.EffectColor, s.Radius);
                    Combat.CombatFx.ImpactLight(transform.position + Vector3.up * 0.8f, s.EffectColor, 5f);
                    loop?.Log($"{s.DisplayName}!");
                    break;
                case SkillKind.Nova:
                    HitSphere(transform.position, s.Radius, dmg, pfx, 4f, s);
                    GrassReact(s.Kind, transform.position);
                    SpawnFlash(transform.position + Vector3.up * 0.8f, s.Radius, s.EffectColor);
                    Combat.CombatFx.Ring(transform.position, s.EffectColor, s.Radius);
                    Combat.CombatFx.ImpactLight(transform.position + Vector3.up * 0.8f, s.EffectColor, 5f);
                    loop?.Log($"{s.DisplayName}! (슬로우)");
                    break;
                case SkillKind.Single:
                    HitSphere(transform.position + transform.forward * 1.6f, s.Radius, dmg, pfx, 12f, s);
                    GrassReact(s.Kind, transform.position + transform.forward * 1.6f);
                    Combat.CombatFx.Slash(transform, 2);
                    Combat.CombatFx.ImpactLight(transform.position + transform.forward * 1.6f + Vector3.up * 0.8f, s.EffectColor, 4f);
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
                    if (dashTarget != null && !dashTarget.IsDead) DashStrike(s, dmg, pfx, dashTarget);
                    loop?.Log($"{s.DisplayName}!");
                    break;
                case SkillKind.Heal:
                {
                    float amount = (s.HealBase + stats.Attack * 1.5f) * (job != null ? job.HealMultiplier : 1f);
                    float before = _body.HP;
                    _body.Heal(amount);
                    SpawnFlash(transform.position + Vector3.up * 1.2f, 1.2f, s.EffectColor);
                    if (Combat.HitFeedback.Instance != null)
                        Combat.HitFeedback.Instance.Burst(transform.position + Vector3.up * 0.9f, 14, s.EffectColor);
                    loop?.Log($"{s.DisplayName} +{Mathf.RoundToInt(_body.HP - before)} HP");
                    HealBloomCast(transform.position, amount);   // SkillCaster.HealBloom: the healing light soaks into the ground round her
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
            OnSkillImpact(s);
            OnSkillLinked(s);
        }

        partial void OnSkillImpact(SkillData s);   // SkillCaster.Impact.cs: per-skill impact looks
        partial void WhirlFollowUp(SkillData s, float dmg, string pfx);   // SkillCaster.WhirlTicks.cs
        partial void LinkCast(SkillData s, ref float dmg);   // SkillCaster.Link.cs
        partial void OnSkillLinked(SkillData s);              // SkillCaster.Link.cs: the link's look as it lands
        partial void OnProjectileHit(SkillData s, Vector3 at, Vector3 dir, Combatant hit);
        partial void HomeProjectile(Proj p);   // SkillCaster.Homing.cs
        partial void ArrowCatchFire(Proj p);   // SkillCaster.FireArrow.cs
        partial void ShotHiss(Proj p);         // SkillCaster.ShotHiss.cs
        partial void FireArrowHit(Proj p, Combatant c, float dealt);   // SkillCaster.FireArrow.cs
        partial void OnNovaHit(Combatant c);
        partial void WetFreeze(Combatant c, MonsterAI ai);   // SkillCaster.WetFreeze.cs
        partial void OnWhirlHits(List<Combatant> hits);   // SkillCaster.FireWhirl.cs
        partial void WhirlTint(ref Color c);               // SkillCaster.FireWhirl.cs
        partial void OnHeavyHit(Combatant c, SkillData s, bool crit);   // SkillCaster.Launch.cs

        void SpendRefund(SkillData s, float mpCost)
        {
            _player.State.CurrentMP += mpCost;
            _cdEnd.Remove(s.Id);
            GetComponent<GameLoop>()?.Log($"{s.DisplayName}: 사정거리 내 적 없음");
        }

        Combatant FindDashTarget(SkillData s)
        {
            Combatant best = null; float bestD = s.Range;
            foreach (var c in FindObjectsByType<Combatant>(FindObjectsInactive.Exclude))
            {
                if (c.IsPlayer || c.IsDead) continue;
                float d = Vector3.Distance(transform.position, c.transform.position);
                if (d < bestD) { bestD = d; best = c; }
            }
            return best;
        }

        bool DashStrike(SkillData s, float dmg, string pfx, Combatant best)
        {
            if (best == null) return false;
            StartCoroutine(DashStrikeRoutine(s, dmg, pfx, best));
            return true;
        }

        HeroineMotionProfile _dashProfile;
        public bool Dashing { get; private set; }
        public float LastDashSeconds { get; private set; }

        // Travel to the target over a few frames through the CharacterController (collisions kept, the camera
        // follows smoothly) instead of setting the position in one frame, which read as a teleport.
        System.Collections.IEnumerator DashStrikeRoutine(SkillData s, float dmg, string pfx, Combatant best)
        {
            if (_dashProfile == null) _dashProfile = HeroineMotionProfile.LoadOrDefault();
            var P = _dashProfile;
            Vector3 dir = (transform.position - best.transform.position); dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) dir = -best.transform.forward;
            Vector3 start = transform.position;
            Vector3 dest = best.transform.position + dir.normalized * 1.6f;
            dest.y = start.y;
            float dist = Vector3.Distance(start, dest);
            float dur = Mathf.Clamp(dist / Mathf.Max(1f, P.DashStrikeSpeed), P.DashStrikeSeconds.x, P.DashStrikeSeconds.y);
            Vector3 face = best.transform.position - start; face.y = 0f;
            if (face.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(face.normalized);
            Dashing = true; LastDashSeconds = dur;
            Combat.CombatFx.Ring(start, s.EffectColor, 0.9f);
            for (float t = 0f; t < dur; )
            {
                t = Mathf.Min(dur, t + Time.deltaTime);
                float k = t / dur, ease = 1f - (1f - k) * (1f - k);
                Vector3 want = Vector3.Lerp(start, dest, ease);
                Vector3 step = want - transform.position; step.y = 0f;
                if (_cc != null && _cc.enabled) _cc.Move(step); else transform.position += step;
                yield return null;
                if (best == null || best.IsDead) break;
            }
            Dashing = false;
            if (best == null || best.IsDead) yield break;
            Vector3 look = best.transform.position - transform.position; look.y = 0f;
            if (look.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(look.normalized);
            SpawnFlash(transform.position + Vector3.up, 1.4f, s.EffectColor);
            Combat.CombatFx.Ring(transform.position, s.EffectColor, 1.6f);
            Combat.CombatFx.ImpactLight(best.transform.position + Vector3.up * 0.8f, s.EffectColor, 5f);
            float dealt = best.TakeDamage(dmg, best.transform.position - (transform.position + Vector3.up), 9f, pfx.Contains("CRIT"));
            OnHeavyHit(best, s, pfx.Contains("CRIT"));   // SkillCaster.Launch: a critical shadow strike pops it up
            GetComponent<GameLoop>()?.SpawnDamageNumber(best.transform.position + Vector3.up * 1.6f, pfx + Mathf.RoundToInt(dealt));
            OnDashArrive(s, best.transform.position);
            OnDashReel(best);   // SkillCaster.ShadowReel: the creature it cut reels round
        }

        partial void OnDashArrive(SkillData s, Vector3 at);   // SkillCaster.Impact.cs: the shadow strike's landing look
        partial void OnDashReel(Combatant c);

        void HitSphere(Vector3 center, float radius, float raw, string pfx, float knock, SkillData s)
        {
            var loop = GetComponent<GameLoop>();
            var caught = s.Kind == SkillKind.AoE ? new List<Combatant>() : null;   // the whirlwind's catch (SkillCaster.FireWhirl)
            foreach (var hit in Physics.OverlapSphere(center, radius))
            {
                var c = hit.GetComponent<Combatant>();
                if (c == null || c.IsPlayer || c.IsDead) continue;
                float dealt = c.TakeDamage(raw, hit.transform.position - transform.position, knock, pfx.Contains("CRIT"));
                if (caught != null && !caught.Contains(c)) caught.Add(c);
                if (s.Kind == SkillKind.Single) OnHeavyHit(c, s, pfx.Contains("CRIT"));   // SkillCaster.Launch: the power slash pops it up
                loop?.SpawnDamageNumber(hit.transform.position + Vector3.up * 1.6f, pfx + Mathf.RoundToInt(dealt));
                if (s.Kind == SkillKind.Nova)
                {
                    var ai = c.GetComponent<MonsterAI>();
                    if (ai != null)
                    {
                        bool chilled = ai.ChillShare > 0f;   // still cold from the last nova: this one freezes it (Combat/Frozen)
                        ai.SlowFactor = s.SlowFactor; ai.SlowUntil = Time.time + s.Duration;
                        if (chilled) Frozen.TryFreeze(c, true);
                        else WetFreeze(c, ai);   // SkillCaster.WetFreeze: rain- or pond-wet, the first nova freezes it
                    }
                    OnNovaHit(c);   // SkillCaster.Impact.cs: frost on fire puts it out
                }
            }
            if (caught != null && caught.Count > 0) OnWhirlHits(caught);   // SkillCaster.FireWhirl: a burning one kindles the whirl
        }

        // What the last projectile looked like when it was made: a point-blank shot can hit and vanish in the
        // frame it spawns, so checks read these instead of hoping to catch the object in the scene.
        public int ProjectilesSpawned { get; private set; }
        public int PointBlankHits { get; private set; }
        public string LastProjShader { get; private set; } = "";
        public float LastProjLum { get; private set; }
        public bool LastProjTrail { get; private set; }

        void SpawnProjectile(Vector3 dir, float dmg, bool crit, SkillData s)
        {
            // Glowing comet: stretched HDR core + halo + fading trail, aligned to velocity.
            var go = new GameObject("SkillProj_" + s.Id);
            Vector3 spawn = transform.position + Vector3.up * 1.2f + dir.normalized * 0.8f;
            go.transform.position = spawn;
            go.transform.LookAt(spawn + dir.normalized);
            var core = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            core.name = "Core";
            core.transform.SetParent(go.transform, false);
            core.transform.localScale = new Vector3(0.24f, 0.24f, 0.70f);
            core.GetComponent<Renderer>().sharedMaterial = GlowMat(s.EffectColor, 1.7f);
            var halo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            halo.name = "Halo";
            halo.transform.SetParent(go.transform, false);
            halo.transform.localScale = Vector3.one * 0.40f;
            halo.GetComponent<Renderer>().sharedMaterial = GlowMat(s.EffectColor, 0.55f, 0.35f);
            foreach (var col in go.GetComponentsInChildren<Collider>()) Destroy(col);
            var trail = go.AddComponent<TrailRenderer>();
            trail.time = 0.08f;
            trail.startWidth = 0.14f; trail.endWidth = 0f;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0.55f, 0f), new GradientAlphaKey(0f, 1f) });
            trail.colorGradient = grad;
            trail.material = TrailMat(s.EffectColor);
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.AddComponent<ProjectileEmbers>().Tint = s.EffectColor;   // embers along the flight + core flicker
            float speed = 18f;
            ProjectilesSpawned++;
            MonsterAI.ShotLaunched(spawn, dir.normalized, speed);   // MonsterAI.ShotDodge: nimble creatures may hop out of its path
            LastProjTrail = trail != null;
            LastProjShader = ""; LastProjLum = 0f;
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                var m = r.sharedMaterial;
                if (m == null || m.shader == null || !m.HasProperty("_BaseColor")) continue;
                var c = m.GetColor("_BaseColor");
                float lum = Mathf.Max(c.r, c.g, c.b);
                if (lum > LastProjLum) { LastProjLum = lum; LastProjShader = m.shader.name; }
            }
            _projs.Add(new Proj { T = go.transform, Vel = dir.normalized * speed, Dmg = dmg, LifeEnd = Time.time + s.Range / speed, Born = Time.time, Col = s.EffectColor, Crit = crit, Skill = s });
        }

        void UpdateProjectiles()
        {
            for (int i = _projs.Count - 1; i >= 0; i--)
            {
                var p = _projs[i];
                if (p.T == null || Time.time > p.LifeEnd) { if (p.T != null) Destroy(p.T.gameObject); _projs.RemoveAt(i); continue; }
                HomeProjectile(p);   // SkillCaster.Homing.cs
                p.T.position += p.Vel * Time.deltaTime;
                ArrowCatchFire(p);   // SkillCaster.FireArrow: flying past a burning creature lights it
                ShotHiss(p);         // SkillCaster.ShotHiss: a fire shot hisses steam in the rain
                bool dead = false;
                foreach (var c in FindObjectsByType<Combatant>(FindObjectsInactive.Exclude))
                {
                    if (c.IsPlayer || c.IsDead || c.Evading) continue;   // a creature hopping clear (MonsterAI.ShotDodge) lets it pass
                    if (Vector3.Distance(p.T.position, c.transform.position + Vector3.up * 0.8f) < 1.1f)
                    {
                        float dealt = c.TakeDamage(p.Dmg, p.Vel, 5f, p.Crit);
                        GetComponent<GameLoop>()?.SpawnDamageNumber(c.transform.position + Vector3.up * 1.6f, (p.Crit ? "CRIT " : "") + Mathf.RoundToInt(dealt));
                        SpawnFlash(p.T.position, 1.0f, p.Col);
                        OnProjectileHit(p.Skill, p.T.position, p.Vel, c);   // SkillCaster.Impact.cs
                        FireArrowHit(p, c, dealt);   // SkillCaster.FireArrow: a flaming arrow lights what it strikes
                        dead = true; break;
                    }
                }
                if (dead)
                {
                    if (Time.time - p.Born < 0.02f) PointBlankHits++;
                    Destroy(p.T.gameObject); _projs.RemoveAt(i);
                }
            }
        }

        void SpawnFlash(Vector3 pos, float radius, Color col)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "SkillFx";
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * 0.2f;
            // Per-flash cloned material so the glow can fade out instead of popping off.
            var mat = new Material(GlowMat(col, 2.0f));
            go.GetComponent<Renderer>().sharedMaterial = mat;
            var col2 = go.GetComponent<Collider>(); if (col2 != null) Destroy(col2);
            _fxs.Add(new Fx
            {
                T = go.transform, Life = 0.32f, End = Time.time + 0.32f, Mat = mat,
                Base = new Color(col.r * 2f, col.g * 2f, col.b * 2f, 1f),
                From = Vector3.one * 0.2f, To = new Vector3(radius * 2f, radius * 0.5f, radius * 2f)
            });
        }

        void SpawnShield(SkillData s)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "BarrierBubble";
            go.transform.SetParent(transform);
            go.transform.localPosition = Vector3.up * 1.0f;
            go.transform.localScale = Vector3.one * 2.3f;
            go.GetComponent<Renderer>().sharedMaterial = GlowMat(s.EffectColor, 1.3f, 0.32f);
            var col = go.GetComponent<Collider>(); if (col != null) Destroy(col);
            _fxs.Add(new Fx
            {
                T = go.transform, Life = s.Duration, End = Time.time + s.Duration, Pulse = true,
                From = Vector3.one * 2.3f, To = Vector3.one * 2.3f
            });
        }

        void UpdateFx()
        {
            for (int i = _fxs.Count - 1; i >= 0; i--)
            {
                var f = _fxs[i];
                if (f.T == null || Time.time > f.End)
                {
                    if (f.T != null) Destroy(f.T.gameObject);
                    if (f.Mat != null) Destroy(f.Mat);
                    _fxs.RemoveAt(i);
                    continue;
                }
                float t = Mathf.Clamp01(1f - (f.End - Time.time) / Mathf.Max(0.01f, f.Life));
                if (f.Pulse)
                {
                    float pulse = 1f + 0.06f * Mathf.Sin(Time.time * 6f);
                    f.T.localScale = f.From * pulse;
                }
                else
                {
                    float ease = 1f - (1f - t) * (1f - t);
                    f.T.localScale = Vector3.Lerp(f.From, f.To, ease);
                    if (f.Mat != null) f.Mat.SetColor("_BaseColor", f.Base * (1f - t));
                }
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
            var row = IconSlot.Rect("SkillHotbarRow", canvas, new Vector2(0.5f, 0f), new Vector2(0, 16), new Vector2(SlotStep * Skills.Length, SlotSize + 22));
            _slots = new IconSlot[Skills.Length];
            _slotNames = new Text[Skills.Length];
            for (int i = 0; i < Skills.Length; i++)
            {
                float x = (i - (Skills.Length - 1) * 0.5f) * SlotStep;
                _slots[i] = IconSlot.Create($"Skill{i}", row, new Vector2(0.5f, 1f), new Vector2(x, 0), SlotSize);
                _slots[i].CardCrop = true;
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
                if (jobLock) { frame = new Color(0.36f, 0.28f, 0.26f); tint = new Color(0.42f, 0.37f, 0.35f); bottom = UiSkin.WarmText("<color=#9A94B0>직업</color>"); }
                else if (lvLock) { frame = new Color(0.42f, 0.32f, 0.29f); tint = new Color(0.5f, 0.44f, 0.41f); bottom = $"<color=#FF8A8A>Lv.{s.RequiredLevel}</color>"; }
                else if (cd > 0f) { frame = new Color(0.55f, 0.55f, 0.62f); tint = new Color(0.75f, 0.75f, 0.8f); bottom = $"{cd:F1}"; }
                else if (noMp) { frame = new Color(0.35f, 0.5f, 0.95f); tint = new Color(0.55f, 0.62f, 1f); bottom = "<color=#9CC0FF>MP</color>"; }
                else { frame = new Color(1f, 0.86f, 0.45f); tint = Color.white; }
                slot.Set(IconLibrary.Skill(s), frame, tint);
                slot.SetShade(cd > 0f && !jobLock && !lvLock ? cd / Mathf.Max(0.01f, s.CooldownSeconds) : 0f);
                JuiceSlot(i, cd > 0f, !jobLock && !lvLock);
                slot.TopLeft.text = s.Slot.ToString();
                slot.TopRight.text = $"<size=11><color=#A8D0FF>{Mathf.RoundToInt(effMp)}</color></size>";
                slot.Bottom.text = bottom;
                _slotNames[i].text = jobLock || lvLock ? UiSkin.WarmText($"<color=#8A84A0>{s.DisplayName}</color>") : s.DisplayName;
            }
            AnimateHotbar();
        }
    }
}
