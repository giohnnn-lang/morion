using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Villagers chat (NpcLife.Chat): two villagers near each other, left alone, turn and chat in turns")]
        public bool NpcChatEnabled = true;
        [Tooltip("Two villagers within this distance (m) of each other, both left alone at least NpcReturnDelay, pair up to chat.")]
        public float NpcChatRange = 9f;
        [Tooltip("How fast (per s) they turn into the chat and out of it; how long (s) one speaks before the other answers.")]
        public float NpcChatRate = 1.2f;
        public float NpcChatTurn = 2.6f;
        [Tooltip("The speaker: quick little nods (deg, Hz) with a small bounce now and then (share of NpcGreetBounce). The listener: a slow nod (deg, Hz).")]
        public float NpcChatTalkDeg = 3.5f;
        public float NpcChatTalkHz = 2.6f;
        public float NpcChatTalkBounce = 0.25f;
        public float NpcChatListenDeg = 2f;
        public float NpcChatListenHz = 0.6f;
    }
}
