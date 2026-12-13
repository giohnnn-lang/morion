using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // Elite monsters: a new kind of encounter from the existing species. Each time a monster spawns or respawns it
    // may come out as an elite (EliteChance): its body is bigger, its health and defence higher, its bites,
    // charges and slams hit harder (AttackMul), it is worth more XP and gold (RewardMul, GameLoop), and it carries
    // a golden aura (EliteAura: a turning ring on the ground and rising motes). Never the boss; no rolls in the
    // automated runs (a test makes one itself). Numbers: CreatureMotionProfile.Elite.
    public partial class MonsterAI
    {
        public bool IsElite { get; private set; }
        public float AttackMul => IsElite ? Mathf.Max(0f, Motion.EliteAttackMul) : 1f;
        public float RewardMul => IsElite ? Mathf.Max(0f, Motion.EliteRewardMul) : 1f;
        public string ShownName => Data == null ? "" : IsElite && !string.IsNullOrEmpty(Motion.ElitePrefix) ? $"{Motion.ElitePrefix} {AffixWord}{Data.DisplayName}" : Data.DisplayName;
        string AffixWord { get { string w = AffixName(Motion, Affix); return string.IsNullOrEmpty(w) ? "" : w + " "; } }
        public static int ElitesMade { get; private set; }

        int _eliteLife = -1;
        Vector3 _plainScale;
        bool _plainScaleKept;
        EliteAura _aura;

        // Pure rule: does a spawn with this roll (0..1) come out elite?
        public static bool RollElite(CreatureMotionProfile M, bool boss, float roll)
            => M != null && M.EliteEnabled && !boss && roll < Mathf.Clamp01(M.EliteChance);

        partial void OnSpawned()
        {
            if (Data == null || _body == null) return;
            if (_eliteLife != Respawns)   // one roll per life, however often the body is (re)bound
            {
                _eliteLife = Respawns;
                bool boss = Data.XPReward >= 100 || GetComponent<BossPulse>() != null;
                IsElite = AutoCharge && RollElite(Motion, boss, Random.value);
                RollEliteAffix();   // MonsterAI.EliteAffix: an elite also carries one trait
            }
            ApplyElite();
        }

        // Self-test: make it an elite (or plain again) now.
        public void MakeEliteForTest(bool on)
        {
            IsElite = on;
            _eliteLife = Respawns;
            if (!on) Affix = EliteAffix.None;
            ApplyElite();
        }

        void ApplyElite()
        {
            if (!_plainScaleKept) { _plainScale = _baseScale; _plainScaleKept = true; }
            var M = Motion;
            float size = IsElite ? Mathf.Max(0.1f, M.EliteScale) : 1f;
            _baseScale = _plainScale * size;
            if (!Vanished) transform.localScale = _baseScale;
            ApplyEliteBody();
            if (IsElite)
            {
                ElitesMade++;
                if (_aura == null) _aura = EliteAura.For(this);
            }
        }

        // Health and defence for its kind, as an elite (and its trait: MonsterAI.EliteAffix) or plain.
        void ApplyEliteBody()
        {
            var M = Motion;
            if (Data == null || _body == null || _body.IsDead || M == null) return;
            float hp = Data.MaxHP * (IsElite ? Mathf.Max(0.1f, M.EliteHpMul) : 1f);
            float def = Data.Defense + (IsElite ? M.EliteDefenseAdd + AffixDefenseOf(M, Affix) : 0f);
            _body.Init(hp, def);
        }
    }
}
