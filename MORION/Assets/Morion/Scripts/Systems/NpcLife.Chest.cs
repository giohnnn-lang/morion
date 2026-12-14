using UnityEngine;
using Morion.Data;

namespace Morion.Systems
{
    // NPC_CHESTPEEK: when a treasure chest pops open near a villager (Interactable.Opened), it turns to look (unless
    // she is right beside it), rises up on tiptoe and leans toward it to see, gives a small impressed hop part-way,
    // then settles back. Numbers: LookProfile.NpcChest*.
    public partial class NpcLife
    {
        public partial class Npc
        {
            public float ChestT = -1f, ChestPitch, ChestSag;
            public Vector3 ChestAt;
            public bool ChestHopped;
        }

        public int ChestPeeks { get; private set; }

        // ---- pure rules ----
        // The tiptoe over the look's progress k: up by 0.2, held to 0.7, down by the end; 0 at both ends.
        public static float ChestTiptoeCurve(float k)
        {
            if (k <= 0f || k >= 1f) return 0f;
            if (k < 0.2f) return Mathf.SmoothStep(0f, 1f, k / 0.2f);
            if (k < 0.7f) return 1f;
            return Mathf.SmoothStep(1f, 0f, (k - 0.7f) / 0.3f);
        }

        partial void EnableChest() { Interactable.Opened -= OnChestOpened; Interactable.Opened += OnChestOpened; }
        partial void DisableChest() { Interactable.Opened -= OnChestOpened; }

        void OnChestOpened(Interactable chest)
        {
            var L = Look;
            if (chest == null || L == null || !L.NpcLifeEnabled || !L.NpcChestEnabled) return;
            Vector3 at = chest.transform.position;
            foreach (var n in _npcs)
                if (n.Root != null && WatchInRange(n.Root.position, at, L.NpcChestRange)) ChestPeek(n, L, at);
        }

        void ChestPeek(Npc n, LookProfile L, Vector3 at)
        {
            n.ChestAt = at; n.ChestT = 0f; n.ChestHopped = false;
            ChestPeeks++;
        }

        partial void StepChest(Npc n, LookProfile L, float dt, bool near, ref float want)
        {
            n.ChestPitch = 0f; n.ChestSag = 0f;
            if (!L.NpcChestEnabled) { n.ChestT = -1f; return; }
            if (n.ChestT < 0f) return;
            n.ChestT += dt;
            float k = n.ChestT / Mathf.Max(0.3f, L.NpcChestSeconds);
            if (k >= 1f) { n.ChestT = -1f; return; }
            float w = ChestTiptoeCurve(k);
            if (!near) want = Mathf.Lerp(want, FaceYaw(n.Root, n.ChestAt, L.NpcMaxTurn), w);
            n.ChestPitch = L.NpcChestLeanDeg * w;
            n.ChestSag = -Mathf.Max(0f, L.NpcChestTiptoe) * w;   // negative sag: stretched up on tiptoe
            if (!n.ChestHopped && k >= Mathf.Clamp01(L.NpcChestHopAt)) { n.ChestHopped = true; Kick(n, L.NpcGreetBounce * Mathf.Max(0f, L.NpcChestHop)); }
        }

        internal void ChestPeekForTest(Npc n, Vector3 at) => ChestPeek(n, Look, at);
    }
}
