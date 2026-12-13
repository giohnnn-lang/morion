using UnityEngine;
using Morion.Data;

namespace Morion
{
    // Per-skill impact looks on top of the shared ring and flash, hooked from ExecuteSkill (OnSkillImpact).
    // Nova (ice nova): crystals burst out of the ground across its radius (Combat.FrostBurst).
    // AoE (whirlwind): ribbons of wind spiral up around her and sweep out to its edge (Combat.WindVortex).
    // Single (power slash): a glowing crescent flies forward from her blade over a ground scar (Combat.SlashWave).
    // Heal (holy light): a column of light drops onto her from the sky (Combat.LightPillar).
    // DashStrike (shadow strike), on reaching the creature: two blade strokes cut across it in an X (Combat.ShadowCross).
    // Projectile (fireball), on reaching a creature: a burst of flame tongues and embers (Combat.FireBlast), then it burns (Combat.Burning).
    // MultiProjectile (multi-shot), each arrow on reaching a creature: a streak through it and a punch ring (Combat.ArrowPierce).
    public partial class SkillCaster
    {
        public int FrostBursts { get; private set; }
        public int Vortices { get; private set; }
        public int Waves { get; private set; }
        public int FireBlasts { get; private set; }
        public int Pillars { get; private set; }
        public int Dazzled { get; private set; }   // creatures her holy light dazzled (MonsterAI.HolyDazzle)
        public int Crosses { get; private set; }
        public int Pierces { get; private set; }
        public int Burns { get; private set; }
        public int SteamBursts { get; private set; }
        public int Douses { get; private set; }

        // The ice nova reaches a creature: a burning one is put out in a hiss of steam (Combat.Steam).
        partial void OnNovaHit(Combat.Combatant c)
        {
            try { if (Combat.Steam.TryDouse(c)) Douses++; }
            catch (System.Exception e) { Debug.LogException(e); }
        }

        partial void OnSkillImpact(SkillData s)
        {
            if (s == null) return;
            try
            {
                if (s.Kind == SkillKind.Nova && Combat.FrostBurst.Spawn(transform.position, s.Radius, s.EffectColor) != null) FrostBursts++;
                if (s.Kind == SkillKind.Nova) TryIcePatch(s);   // SkillCaster.IcePatch: wet ground or a pond freezes over
                if (s.Kind == SkillKind.Projectile && _player != null) _player.BeginEmberEdge();   // PlayerController.EmberEdge: the blade keeps the fire a while
                if (s.Kind == SkillKind.Nova && _player != null) _player.BeginFrostEdge();   // PlayerController.FrostEdge: the blade stays frosted
                if (s.Kind == SkillKind.AoE)
                {
                    Color wc = s.EffectColor;
                    WhirlTint(ref wc);   // SkillCaster.FireWhirl: a whirl that caught a burning creature turns to fire
                    if (Combat.WindVortex.Spawn(transform, s.Radius, wc) != null) Vortices++;
                }
                if (s.Kind == SkillKind.Single && Combat.SlashWave.Spawn(transform.position, transform.forward, s.EffectColor) != null) Waves++;
                if (s.Kind == SkillKind.Heal && Combat.LightPillar.Spawn(transform, s.EffectColor) != null) Pillars++;
                if (s.Kind == SkillKind.Heal) Dazzled += Combat.MonsterAI.DazzleAround(transform.position);   // MonsterAI.HolyDazzle
            }
            catch (System.Exception e) { Debug.LogException(e); }   // a look must never stop the skill
        }

        // A projectile skill reaches a creature: the fireball (Projectile kind) bursts into flame (Combat.FireBlast).
        partial void OnProjectileHit(SkillData s, Vector3 at, Vector3 dir, Combat.Combatant hit)
        {
            if (s == null) return;
            try
            {
                if (s.Kind == SkillKind.Projectile && Combat.FireBlast.Spawn(at, s.EffectColor) != null) FireBlasts++;
                if (s.Kind == SkillKind.Projectile && hit != null)
                {
                    float fb = hit.LastDamage;   // the fireball's own hit, before a steam burst adds its own
                    if (Combat.Steam.TryBurst(hit, fb)) SteamBursts++;                  // fire on frost: steam
                    if (Combat.Burning.Ignite(hit, fb) != null) Burns++;                // and keeps it burning
                }
                if (s.Kind == SkillKind.MultiProjectile && Combat.ArrowPierce.Spawn(at, dir, s.EffectColor) != null) Pierces++;
                if (s.Kind == SkillKind.MultiProjectile) NoteVolleyHit(hit, dir);   // SkillCaster.VolleyPin: a quick run of arrows pins it
            }
            catch (System.Exception e) { Debug.LogException(e); }
        }

        // The shadow strike (DashStrike kind) reaches its creature: two strokes cut across it in an X.
        partial void OnDashArrive(SkillData s, Vector3 at)
        {
            if (s == null) return;
            try
            {
                if (s.Kind == SkillKind.DashStrike && Combat.ShadowCross.Spawn(at, transform.forward, s.EffectColor) != null) Crosses++;
            }
            catch (System.Exception e) { Debug.LogException(e); }
        }

        internal void DashArriveForTest(SkillData s, Vector3 at) => OnDashArrive(s, at);

        internal void ProjectileHitForTest(SkillData s, Vector3 at) => OnProjectileHit(s, at, Vector3.forward, null);
        internal void ProjectileHitForTest(SkillData s, Vector3 at, Vector3 dir) => OnProjectileHit(s, at, dir, null);

        // Self-test: the impact look for a skill, without its damage.
        internal void ImpactForTest(SkillData s) => OnSkillImpact(s);
    }
}
