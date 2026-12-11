using System.Collections.Generic;
using UnityEngine;
using Morion.Data;

namespace Morion.Systems
{
    // Finds quests by Id for the quest line (QuestData.NextQuestId). Quest-line assets live in
    // Resources/MorionQuests; the first quest stays in Resources/Quests (the QUEST self-test counts that folder).
    public static class QuestCatalog
    {
        static Dictionary<string, QuestData> _byId;
        static readonly Dictionary<string, QuestData> _extra = new Dictionary<string, QuestData>();

        public static QuestData Find(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (_extra.TryGetValue(id, out var x) && x != null) return x;
            if (_byId == null)
            {
                _byId = new Dictionary<string, QuestData>();
                foreach (var folder in new[] { "Quests", "MorionQuests" })
                    foreach (var q in Resources.LoadAll<QuestData>(folder))
                        if (q != null && !string.IsNullOrEmpty(q.Id) && !_byId.ContainsKey(q.Id)) _byId[q.Id] = q;
            }
            return _byId.TryGetValue(id, out var d) ? d : null;
        }

        // Runtime-made quests (self-tests).
        public static void Register(QuestData q) { if (q != null && !string.IsNullOrEmpty(q.Id)) _extra[q.Id] = q; }
        public static void Unregister(string id) { if (id != null) _extra.Remove(id); }

        // Follows NextQuestId from the given quest; stops on a loop.
        public static List<QuestData> Line(QuestData first)
        {
            var list = new List<QuestData>();
            var seen = new HashSet<string>();
            for (var q = first; q != null && seen.Add(q.Id ?? ""); q = Find(q.NextQuestId)) list.Add(q);
            return list;
        }
    }
}
