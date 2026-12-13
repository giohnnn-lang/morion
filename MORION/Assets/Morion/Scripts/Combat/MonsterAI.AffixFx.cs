using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // Elite trait looks (ELITE_AFFIXFX): the trait shows in how the elite moves and takes hits, not only in its
    // name and aura. A swift elite trails thin wind streaks behind it while it runs; an ironhide elite sheds grey
    // stone chips when struck; a vampiric bite draws a stream of red motes from her into it. Particles go through
    // the shared hit-spark system (no new draw call). Presentation only. Numbers: CreatureMotionProfile.AffixFx.
    public partial class MonsterAI
    {
        Vector3 _afxLastPos;
        float _afxLastHp = -1f, _afxCarry;
        bool _afxPlaced;

        public int AffixStreaks { get; private set; }
        public int AffixChips { get; private set; }
        public int AffixDrainMotes { get; private set; }

        // ---- pure rules ---------------------------------------------------------------------------------------
        // Streaks due this frame at `rate` per second; the fraction carries over so low frame rates lose none.
        public static int StreaksDue(float rate, float dt, ref float carry)
        {
            carry += Mathf.Max(0f, rate) * Mathf.Max(0f, dt);
            int n = Mathf.FloorToInt(carry);
            carry -= n;
            return n;
        }

        public static bool StreaksOn(CreatureMotionProfile M, EliteAffix a, float speed)
            => M != null && M.AffixFxEnabled && a == EliteAffix.Swift && speed >= M.SwiftStreakMinSpeed;

        public static int ChipsFor(CreatureMotionProfile M, EliteAffix a, float hpDrop)
            => M != null && M.AffixFxEnabled && a == EliteAffix.Stone && hpDrop > 0f ? Mathf.Max(0, M.StoneChips) : 0;

        // A mote leaving `from` that reaches `to` at the end of its life.
        public static Vector3 DrainVelocity(Vector3 from, Vector3 to, float life) => (to - from) / Mathf.Max(0.05f, life);

        // ---- live -----------------------------------------------------------------------------------------------
        static ParticleSystem AffixSparks()
        {
            var hf = HitFeedback.Instance;
            if (hf == null) return null;
            hf.Burst(Vector3.zero, 0, Color.clear);   // makes sure the shared spark system exists and is playing
            return hf.Sparks;
        }

        void TickAffixFx()
        {
            float dt = Time.deltaTime;
            Vector3 pos = transform.position;
            float hp = _body != null ? _body.HP : 0f;
            if (!_afxPlaced || dt <= 0f) { _afxLastPos = pos; _afxLastHp = hp; _afxPlaced = true; return; }
            var M = Motion;
            var a = IsElite ? Affix : EliteAffix.None;

            Vector3 v = (pos - _afxLastPos) / dt; v.y = 0f;
            if (StreaksOn(M, a, v.magnitude)) EmitStreaks(pos, v, StreaksDue(M.SwiftStreakRate, dt, ref _afxCarry));
            else _afxCarry = 0f;

            if (_afxLastHp >= 0f) { int chips = ChipsFor(M, a, _afxLastHp - hp); if (chips > 0) EmitChips(chips); }
            _afxLastPos = pos; _afxLastHp = hp;
        }

        void EmitStreaks(Vector3 pos, Vector3 vel, int n)
        {
            if (n <= 0) return;
            var ps = AffixSparks();
            if (ps == null) return;
            var M = Motion;
            Vector3 back = -vel.normalized;
            Vector3 side = Vector3.Cross(Vector3.up, back);
            var ep = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            for (int i = 0; i < n; i++)
            {
                ep.position = pos + Vector3.up * Random.Range(0.15f, 0.6f) + side * Random.Range(-0.3f, 0.3f) + back * 0.25f;
                ep.velocity = back * M.SwiftStreakBack * Random.Range(0.8f, 1.2f) + Vector3.up * 0.1f;
                ep.startLifetime = Mathf.Max(0.05f, M.SwiftStreakLife) * Random.Range(0.8f, 1.15f);
                ep.startSize = M.SwiftStreakSize * Random.Range(0.7f, 1.2f);
                var c = M.SwiftColor; c.a *= 0.75f;
                ep.startColor = c;
                ps.Emit(ep, 1);
            }
            AffixStreaks += n;
        }

        void EmitChips(int n)
        {
            var ps = AffixSparks();
            if (ps == null) return;
            var M = Motion;
            Vector3 at = HitFeedback.HitPoint(_body);
            Vector3 push = _body.LastHitDirection;
            var ep = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            for (int i = 0; i < n; i++)
            {
                var dir = Random.onUnitSphere; dir.y = Mathf.Abs(dir.y) * 0.9f + 0.3f;
                ep.position = at;
                ep.velocity = (dir.normalized + push * 0.6f) * M.StoneChipSpeed * Random.Range(0.6f, 1.2f);
                ep.startLifetime = Mathf.Max(0.05f, M.StoneChipLife) * Random.Range(0.8f, 1.2f);
                ep.startSize = M.StoneChipSize * Random.Range(0.7f, 1.4f);
                ep.startColor = M.StoneChipColor;
                ps.Emit(ep, 1);
            }
            AffixChips += n;
        }

        // From AffixBite after a vampiric heal: red motes from her chest into its body.
        void EmitDrain(Vector3 from)
        {
            var M = Motion;
            if (M == null || !M.AffixFxEnabled || M.VampDrainMotes <= 0) return;
            var ps = AffixSparks();
            if (ps == null) return;
            Vector3 to = transform.position + Vector3.up * 0.6f;
            var ep = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            for (int i = 0; i < M.VampDrainMotes; i++)
            {
                float life = Mathf.Max(0.05f, M.VampDrainLife) * Random.Range(0.85f, 1.15f);
                Vector3 start = from + Random.insideUnitSphere * 0.25f;
                ep.position = start;
                ep.velocity = DrainVelocity(start, to, life);
                ep.startLifetime = life;
                ep.startSize = M.VampDrainSize * Random.Range(0.7f, 1.2f);
                ep.startColor = M.VampColor;
                ps.Emit(ep, 1);
            }
            AffixDrainMotes += M.VampDrainMotes;
        }

        Vector3 DrainFrom() => _target != null ? _target.position + Vector3.up * 0.9f : transform.position + transform.forward + Vector3.up * 0.9f;

        // Self-test: emit as a hit / a frame of running would, without either.
        internal void AffixChipsForTest(float hpDrop) { int n = ChipsFor(Motion, IsElite ? Affix : EliteAffix.None, hpDrop); if (n > 0) EmitChips(n); }
        internal void AffixStreaksForTest(Vector3 vel, float dt)
        {
            if (StreaksOn(Motion, IsElite ? Affix : EliteAffix.None, vel.magnitude)) EmitStreaks(transform.position, vel, StreaksDue(Motion.SwiftStreakRate, dt, ref _afxCarry));
        }
    }
}
