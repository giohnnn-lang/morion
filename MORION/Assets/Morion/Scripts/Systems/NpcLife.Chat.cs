using UnityEngine;
using Morion.Data;

namespace Morion.Systems
{
    // NPC_CHAT: two villagers standing near each other, both left alone for a while, turn toward each other and chat:
    // the speaker gives quick little nods with a small bounce now and then, the listener nods slowly; every
    // NpcChatTurn seconds they swap. When she comes near either of them, or one dozes off, the chat breaks up and
    // they go back to their own facing. Numbers: LookProfile.NpcChat*.
    public partial class NpcLife
    {
        public partial class Npc
        {
            public Npc ChatWith;
            public bool ChatSpeaking;
            public float ChatTurnLeft, ChatW, ChatPitch, ChatT;
        }

        public int ChatsStarted { get; private set; }
        public int ChatSwaps { get; private set; }
        float _chatScan;

        // ---- pure rules ----
        // Can these two chat: close enough, both left alone long enough, neither nodding off?
        public static bool ChatPairOk(float dist, float range, bool nearA, bool nearB, float awayA, float awayB, float delay, bool dozyA, bool dozyB)
            => dist <= range && !nearA && !nearB && awayA >= delay && awayB >= delay && !dozyA && !dozyB;
        // The nod (deg) at t s: the speaker's quick nods (only ever forward), the listener's slow nod.
        public static float ChatNod(float t, bool speaking, float talkDeg, float talkHz, float listenDeg, float listenHz)
            => speaking ? talkDeg * Mathf.Abs(Mathf.Sin(t * Mathf.Max(0.1f, talkHz) * Mathf.PI))
                        : listenDeg * 0.5f * (1f - Mathf.Cos(t * Mathf.Max(0.05f, listenHz) * Mathf.PI * 2f));

        static float FlatDist(Npc a, Npc b)
        {
            Vector3 d = a.Root.position - b.Root.position; d.y = 0f;
            return d.magnitude;
        }

        bool ChatOk(Npc a, Npc b, LookProfile L)
            => a != b && a.Root != null && b.Root != null
               && a.BeckonW <= 0f && b.BeckonW <= 0f   // one waving her over isn't free to chat (NpcLife.Beckon)
               && ChatPairOk(FlatDist(a, b), L.NpcChatRange, a.Near, b.Near, a.AwayFor, b.AwayFor, L.NpcReturnDelay, DozingOff(a), DozingOff(b));

        void ChatPair(Npc a, Npc b, LookProfile L)
        {
            a.ChatWith = b; b.ChatWith = a;
            bool aFirst = Mathf.Repeat(a.Phase * 0.618034f, 1f) >= Mathf.Repeat(b.Phase * 0.618034f, 1f);
            a.ChatSpeaking = aFirst; b.ChatSpeaking = !aFirst;
            a.ChatTurnLeft = b.ChatTurnLeft = Mathf.Max(0.5f, L.NpcChatTurn);
            ChatsStarted++;
        }

        static void ChatUnpair(Npc a)
        {
            if (a.ChatWith != null && a.ChatWith.ChatWith == a) a.ChatWith.ChatWith = null;
            a.ChatWith = null;
        }

        // About once a second: break chats that no longer hold, and pair up free villagers that can chat.
        partial void StepChatWorld(LookProfile L, float dt)
        {
            if (!L.NpcChatEnabled) { foreach (var n in _npcs) ChatUnpair(n); return; }
            foreach (var n in _npcs) if (n.ChatWith != null && !ChatOk(n, n.ChatWith, L)) ChatUnpair(n);
            _chatScan -= dt;
            if (_chatScan > 0f) return;
            _chatScan = 1f;
            for (int i = 0; i < _npcs.Count; i++)
            {
                var a = _npcs[i];
                if (a.ChatWith != null || a.Owner == null) continue;
                Npc best = null; float bestD = float.MaxValue;
                for (int j = 0; j < _npcs.Count; j++)
                {
                    var b = _npcs[j];
                    if (b == a || b.ChatWith != null || b.Owner == null || !ChatOk(a, b, L)) continue;
                    float d = FlatDist(a, b);
                    if (d < bestD) { bestD = d; best = b; }
                }
                if (best != null) ChatPair(a, best, L);
            }
        }

        partial void StepChat(Npc n, LookProfile L, float dt, bool near, ref float want)
        {
            n.ChatPitch = 0f;
            if (!L.NpcChatEnabled) { ChatUnpair(n); n.ChatW = 0f; return; }
            if (n.ChatWith != null && (near || n.ChatWith.Root == null)) ChatUnpair(n);
            bool on = n.ChatWith != null;
            n.ChatW = Mathf.MoveTowards(n.ChatW, on ? 1f : 0f, Mathf.Max(0.05f, L.NpcChatRate) * dt);
            if (!on) return;
            float w = Mathf.SmoothStep(0f, 1f, n.ChatW);
            if (!near) want = Mathf.Lerp(want, FaceYaw(n.Root, n.ChatWith.Root.position, L.NpcMaxTurn), w);
            n.ChatT += dt;
            if (n.ChatSpeaking)
            {
                n.ChatTurnLeft -= dt;
                if (n.ChatTurnLeft <= 0f)
                {
                    n.ChatSpeaking = false; n.ChatWith.ChatSpeaking = true;
                    n.ChatWith.ChatTurnLeft = Mathf.Max(0.5f, L.NpcChatTurn);
                    n.ChatWith.ChatT = 0f;
                    ChatSwaps++;
                }
                else
                {
                    // a small bounce at the start of each burst of words
                    float hz = Mathf.Max(0.1f, L.NpcChatTalkHz);
                    if (Mathf.Floor((n.ChatT - dt) * hz * 0.5f) != Mathf.Floor(n.ChatT * hz * 0.5f)) Kick(n, L.NpcGreetBounce * Mathf.Max(0f, L.NpcChatTalkBounce) * w);
                }
            }
            n.ChatPitch = w * ChatNod(n.ChatT, n.ChatSpeaking, L.NpcChatTalkDeg, L.NpcChatTalkHz, L.NpcChatListenDeg, L.NpcChatListenHz);
        }

        internal void ChatPairForTest(Npc a, Npc b) => ChatPair(a, b, Look);
        internal bool ChatOkForTest(Npc a, Npc b) => ChatOk(a, b, Look);
    }
}
