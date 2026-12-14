using UnityEngine;
using Morion.Data;
using Morion.Player;

namespace Morion.Systems
{
    // NPC_LEVELCHEER: when the heroine levels up, villagers within range turn to her and give a double cheer hop,
    // each a moment apart, then keep facing her for a little while (through NpcLife.Watch's facing) before turning
    // back. Numbers: LookProfile.NpcLevelCheer*.
    public partial class NpcLife
    {
        public partial class Npc
        {
            public float LevelCheerIn = -1f;
            public Vector3 LevelCheerAt;
        }

        public int LevelCheers { get; private set; }
        HeroineMotion _hm;
        int _lvlSeen = -1;

        // ---- pure rules ----
        public static float LevelCheerDelay(float phase, float spread) => Mathf.Repeat(phase * 0.569840f + 0.31f, 1f) * Mathf.Max(0f, spread);

        // Once a frame: did she just level up? Queue a cheer on every villager in range of her.
        partial void StepLevelWorld(LookProfile L, Vector3? her)
        {
            if (_hm == null && _player != null) _hm = _player.GetComponentInChildren<HeroineMotion>();
            if (_hm == null) { _lvlSeen = -1; return; }
            int poses = _hm.LevelUpPoses;
            if (_lvlSeen < 0 || poses < _lvlSeen) { _lvlSeen = poses; return; }
            if (poses == _lvlSeen) return;
            _lvlSeen = poses;
            if (!L.NpcLevelCheerEnabled || !her.HasValue) return;
            foreach (var n in _npcs)
                if (n.Root != null && WatchInRange(n.Root.position, her.Value, L.NpcLevelCheerRange)) QueueLevelCheer(n, L, her.Value);
        }

        void QueueLevelCheer(Npc n, LookProfile L, Vector3 her)
        {
            n.LevelCheerAt = her;
            n.LevelCheerIn = LevelCheerDelay(n.Phase, L.NpcLevelCheerSpread);
        }

        partial void StepLevelCheer(Npc n, LookProfile L, float dt)
        {
            if (!L.NpcLevelCheerEnabled) { n.LevelCheerIn = -1f; return; }
            if (n.LevelCheerIn < 0f) return;
            n.LevelCheerIn -= dt;
            if (n.LevelCheerIn >= 0f) return;
            LevelCheers++;
            Cheer(n);
            n.WatchAt = n.LevelCheerAt;
            n.WatchLeft = Mathf.Max(n.WatchLeft, Mathf.Min(Mathf.Max(0.1f, L.NpcLevelCheerFace), Mathf.Max(0.1f, L.NpcWatchHold)));   // facing rides on NpcLife.Watch
        }

        partial void ClearLevelWorld() { _hm = null; _lvlSeen = -1; }

        internal void LevelCheerForTest(Npc n, Vector3 her) => QueueLevelCheer(n, Look, her);
    }
}
