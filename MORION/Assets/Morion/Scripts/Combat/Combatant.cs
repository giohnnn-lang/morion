using UnityEngine;
using Morion.Systems;

namespace Morion.Combat
{
    // HP / damage / knockback / death for player and monsters.
    public partial class Combatant : MonoBehaviour
    {
        public float MaxHP = 30f;
        public float DefenseStat;
        public bool IsPlayer;
        public float Shield; // absorbs damage first (Barrier skill)
        public bool IsDead { get; private set; }
        public float HP { get; private set; }

        private CharacterController _cc;
        private Vector3 _knockVelocity;
        public event System.Action<Combatant, float, bool> OnDamaged;
        public event System.Action<Combatant> OnDied;
        // Global feed for feel/FX systems: (target, damage dealt, crit, killed)
        public static event System.Action<Combatant, float, bool, bool> AnyDamaged;
        // Flat direction of the last hit (attacker -> target), set before the damage events fire. Feel systems
        // use it for directional recoil and camera kicks. Zero when the hit had no direction.
        public Vector3 LastHitDirection { get; private set; }

        void Awake()
        {
            HP = MaxHP;
            _cc = GetComponent<CharacterController>();
        }

        public void Init(float maxHP, float defense)
        {
            MaxHP = maxHP; DefenseStat = defense; HP = maxHP; IsDead = false; _evadeUntil = -1f;
        }

        // Evade window (the heroine's dodge): attacks that check TryEvade miss while it is open.
        float _evadeUntil = -1f;
        public bool Evading => !IsDead && Time.time < _evadeUntil;
        public int Evaded { get; private set; }
        public static event System.Action<Combatant> AnyEvaded;
        public void Evade(float seconds)
        {
            if (seconds <= 0f) return;
            if (!Evading) EvadeOpened();   // Combatant.JustDodge: a fresh window, timed for the perfect dodge
            _evadeUntil = Mathf.Max(_evadeUntil, Time.time + seconds);
        }
        public void EndEvade() { _evadeUntil = -1f; }

        // Called by an attack about to land: true (and the miss is shown) when the target is evading.
        public bool TryEvade()
        {
            if (!Evading) return false;
            Evaded++;
            var F = Feel;
            var hf = HitFeedback.Instance;
            Vector3 at = transform.position + Vector3.up * 0.9f;
            if (hf != null && F.EvadeBurstPuffs > 0) hf.Burst(at, F.EvadeBurstPuffs, F.EvadeBurstColor);
            bool perfect = false;
            JustEvaded(ref perfect);   // Combatant.JustDodge: dodged at the last moment shows its own word
            if (IsPlayer && !perfect && F.EvadeShowText && !string.IsNullOrEmpty(F.EvadeText))
                DamageNumber.Show(at + Vector3.up * 0.6f, F.EvadeText, DamageNumber.NumberKind.Guard);
            try { AnyEvaded?.Invoke(this); } catch (System.Exception e) { Debug.LogException(e); }
            return true;
        }

        partial void ModifyIncoming(ref float raw, ref bool crit);
        partial void EvadeOpened();
        partial void JustEvaded(ref bool perfect);
        partial void JustDodgeBonus(ref float raw, ref bool crit);
        partial void FrozenHit(ref float raw, ref bool crit);
        partial void ShieldTook(float absorbed, bool broke);
        partial void BreakHit(ref float raw, ref bool crit);
        partial void ComboPower(ref float raw);
        partial void KnockTaken(ref float knockback);
        partial void JellyKnock(ref float knockback);   // Combatant.JellyVest
        partial void HurtAfter(float dmg);   // Combatant.SporeRing
        partial void AirJuggle(ref float raw);
        partial void Execute(ref float raw, ref bool crit);
        partial void ShroomDuck(ref float raw);
        partial void GuardWard(ref float raw);   // Combatant.GuardianWard
        partial void Backstab(ref float raw, Vector3 from);   // Combatant.Backstab
        partial void NapCatch(ref float raw, Vector3 from);   // Combatant.NapCatch
        partial void SniffCatch(ref float raw, Vector3 from);   // Combatant.SniffCatch

        public float TakeDamage(float raw, Vector3 fromDirection, float knockback = 6f, bool crit = false)
        {
            if (IsDead) return 0f;
            ModifyIncoming(ref raw, ref crit);   // Combatant.Counter: a hit on a dizzy monster lands harder
            JustDodgeBonus(ref raw, ref crit);   // Combatant.JustDodge: her counter after a perfect dodge
            FrozenHit(ref raw, ref crit);        // Combatant.Freeze: a frozen creature's ice shatters
            ComboPower(ref raw);                 // Combatant.ComboPower: a long hit chain of hers lands harder
            BreakHit(ref raw, ref crit);         // Combatant.Break: the boss's break gauge fills, or groggy it takes more
            AirJuggle(ref raw);                  // Combatant.AirJuggle: a launched creature hit in the air takes more and is lifted
            Execute(ref raw, ref crit);          // Combatant.Execute: her finisher on a nearly beaten creature lands harder
            ShroomDuck(ref raw);                 // Combatant.ShroomDuck: a mushroom ducked under its cap takes less
            GuardWard(ref raw);                  // Combatant.GuardianWard: her guardian shield's ward softens the blow
            Backstab(ref raw, fromDirection);    // Combatant.Backstab: her blow from behind a creature lands harder
            NapCatch(ref raw, fromDirection);    // Combatant.NapCatch: a creature lazing in the sun is caught off guard
            SniffCatch(ref raw, fromDirection);  // Combatant.SniffCatch: a creature sniffing her potion's smell is caught off guard
            Vector3 hitDir = fromDirection; hitDir.y = 0f;
            LastHitDirection = hitDir.sqrMagnitude > 0.001f ? hitDir.normalized : Vector3.zero;
            float dmg = Mathf.Max(1f, raw - DefenseStat);
            if (Shield > 0f)
            {
                float absorbed = Mathf.Min(Shield, dmg);
                Shield -= absorbed; dmg -= absorbed;
                ShieldTook(absorbed, Shield <= 0.001f);   // Combatant.Barrier: ripple, or shatter when used up
                if (dmg <= 0.01f) { OnDamaged?.Invoke(this, 0f, crit); AnyDamaged?.Invoke(this, 0f, crit, false); return 0f; }
            }
            HP -= dmg;
            LastDamage = dmg;   // Combatant.Burn: a fireball's burn ticks a share of the hit that lit it
            KnockTaken(ref knockback);   // Combatant.Affix: an ironhide elite barely moves
            JellyKnock(ref knockback);   // Combatant.JellyVest: her jelly vest cushions the blow
            if (_cc != null && knockback > 0f)
            {
                Vector3 dir = fromDirection; dir.y = 0f;
                if (dir.sqrMagnitude > 0.001f) _knockVelocity = dir.normalized * knockback;
            }
            HurtAfter(dmg);   // Combatant.SporeRing: her mushroom ring answers a deep wound
            OnDamaged?.Invoke(this, dmg, crit);
            bool killed = false;
            if (HP <= 0f && !IsDead)
            {
                IsDead = true; LastOverkill = -HP; HP = 0f; killed = true;   // Combatant.Overkill: how far past zero the blow went
                OnDied?.Invoke(this);
            }
            AnyDamaged?.Invoke(this, dmg, crit, killed);
            return dmg;
        }

        // Any combatant gaining HP (skill, potion): the amount actually restored. Used by RestoreFx.
        public static event System.Action<Combatant, float> AnyHealed;

        public void Heal(float amount)
        {
            if (IsDead) return;
            float before = HP;
            HP = Mathf.Min(MaxHP, HP + amount);
            if (HP - before > 0.01f)
            {
                try { AnyHealed?.Invoke(this, HP - before); }
                catch (System.Exception e) { Debug.LogException(e); }
            }
        }

        // Used when MaxHP changes (level/job): set health directly without healing/damage events.
        public void SetHealth(float hp, float maxHP)
        {
            MaxHP = maxHP;
            HP = Mathf.Clamp(hp, 0f, maxHP);
        }

        // Knockback slide: eases out at a frame-rate independent rate; a fast slide along the ground kicks up
        // dust puffs at the feet (HitFeelData.Knock*).
        public Vector3 KnockVelocity => _knockVelocity;
        public int KnockDustPuffs { get; private set; }
        float _dustT;
        static Morion.Data.HitFeelData _feelFallback;
        static Morion.Data.HitFeelData Feel
        {
            get
            {
                var hf = HitFeedback.Instance;
                if (hf != null && hf.Data != null) return hf.Data;
                if (_feelFallback == null) _feelFallback = ScriptableObject.CreateInstance<Morion.Data.HitFeelData>();
                return _feelFallback;
            }
        }

        // Monsters move without gravity, so their controller never reports isGrounded (PC: COMBAT_KNOCK "not
        // grounded"); a short ray down from inside the body finds the ground (a ray ignores the collider it starts in).
        public bool OnGround()
        {
            if (_cc != null && _cc.isGrounded) return true;
            return Physics.Raycast(transform.position + Vector3.up * 0.3f, Vector3.down, 1.0f, ~0, QueryTriggerInteraction.Ignore);
        }

        // Speed left after dt of slide (also used by the self-test).
        public static float KnockSpeedAfter(Morion.Data.HitFeelData F, float speed, float dt) =>
            speed * Mathf.Exp(-Mathf.Max(0.1f, F.KnockDecay) * Mathf.Max(0f, dt));

        void Update()
        {
            var F = Feel;
            float stop = Mathf.Max(0.01f, F.KnockStopSpeed);
            if (_knockVelocity.sqrMagnitude > stop * stop)
            {
                float dt = Time.deltaTime;
                if (_cc != null) _cc.Move(_knockVelocity * dt);
                KnockBump(_knockVelocity.magnitude);   // Combatant.Bump: sliding into another creature knocks it too
                float sp = _knockVelocity.magnitude;
                if (F.KnockDustEnabled && sp > F.KnockDustMinSpeed && !IsDead && _cc != null && _cc.enabled && OnGround())
                {
                    _dustT -= dt;
                    if (_dustT <= 0f)
                    {
                        _dustT = Mathf.Max(0.02f, F.KnockDustInterval);
                        int n = Mathf.Max(1, Mathf.RoundToInt(F.KnockDustCount * Mathf.Clamp01(sp / Mathf.Max(F.KnockDustMinSpeed * 2f, 0.1f))));
                        KnockPuff(n);
                    }
                }
                _knockVelocity = _knockVelocity.normalized * KnockSpeedAfter(F, sp, dt);
                if (_knockVelocity.sqrMagnitude <= stop * stop) { _knockVelocity = Vector3.zero; _dustT = 0f; KnockSlideEnded(); }
            }
        }

        partial void KnockBump(float speed);    // Combatant.Bump
        partial void KnockSlideEnded();         // Combatant.Bump
    }
}
