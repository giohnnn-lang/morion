using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion
{
    public static class QuestBannerTests
    {
        // LOOK_QUEST: a quest moment drops a ribbon banner that fades in and springs to size, a second one waits
        // its turn and then shows, a counted kill pops the quest tracker, a quest waiting to be turned in makes
        // the tracker glow, the turn-in banner carries a reward line, and the chimes play.
        // Uses the real villager's quest events; its quest state is put back at the end.
        [AddonSelfTest]
        static IEnumerator QuestBannerTest(List<string> results)
        {
            var L = UiSkin.Look;
            if (!L.QuestFxEnabled) { results.Add("LOOK_QUEST off in profile PASS"); yield break; }
            if (QuestBanner.Instance == null) new GameObject("QuestBanner").AddComponent<QuestBanner>();
            yield return null;
            var qb = QuestBanner.Instance;
            if (qb == null) { results.Add("LOOK_QUEST no banner system FAIL"); yield break; }
            qb.ResetForTest();

            var g = Object.FindAnyObjectByType<QuestGiver>();
            bool hasGiver = g != null && g.Quest != null;
            string origId = hasGiver ? g.CurrentQuestId : "", origState = hasGiver ? g.QuestState : "";
            int origBase = hasGiver ? g.Baseline : 0;
            int pops0 = QuestBanner.TrackerPops;
            int ready0 = Sfx.PlayCount("quest_ready"), done0 = Sfx.PlayCount("quest_done");

            // 1) accept banner
            if (hasGiver) g.NoteForTest(QuestGiver.QuestNote.Accepted);
            else qb.Enqueue(new QuestBanner.Entry { Note = QuestGiver.QuestNote.Accepted, Label = "새 퀘스트", Title = "테스트 퀘스트", Reward = "슬라임 3마리 처치" });
            yield return null;
            bool shows = qb.Showing && qb.LabelText == "새 퀘스트" && qb.TitleText.Length > 0;
            float popStart = qb.BannerScale;
            float t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 0.6f) yield return null;
            bool settled = qb.BannerAlpha > 0.9f && Mathf.Abs(qb.BannerScale - 1f) < 0.06f;
            bool popped = popStart > 1.02f || L.QuestBannerPop <= 1.02f;

            // 2) a kill counted: the tracker pops (only when the villager has a tracker line)
            bool trackerPop = true;
            if (hasGiver && g.QuestText != null)
            {
                g.NoteForTest(QuestGiver.QuestNote.Progress);
                yield return null;
                trackerPop = QuestBanner.TrackerPops > pops0 && qb.TrackerScale > 1.03f;
            }

            // 3) goal reached while the accept banner still shows: it waits, then shows with the ready chime
            bool glow = true;
            if (hasGiver)
            {
                g.Restore(origId, "Ready", origBase);
                g.NoteForTest(QuestGiver.QuestNote.Ready);
            }
            else qb.Enqueue(new QuestBanner.Entry { Note = QuestGiver.QuestNote.Ready, Label = "목표 달성", Title = "테스트 퀘스트", Reward = "보고하세요" });
            bool queued = qb.Queued == 1 && qb.LabelText == "새 퀘스트";
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < L.QuestBannerSeconds + 0.4f && qb.LabelText != "목표 달성") yield return null;
            yield return null;
            bool next = qb.Showing && qb.LabelText == "목표 달성";
            if (hasGiver && g.QuestText != null) glow = qb.TrackerGlowing;
            bool readyChime = Sfx.PlayCount("quest_ready") > ready0;

            // 4) turn-in banner with its reward line
            qb.ResetForTest();
            qb.Enqueue(new QuestBanner.Entry { Note = QuestGiver.QuestNote.Completed, Label = "퀘스트 완료", Title = "테스트 퀘스트", Reward = "+150 골드" });
            yield return null;
            bool reward = qb.Showing && qb.RewardText == "+150 골드";
            bool doneChime = Sfx.PlayCount("quest_done") > done0;
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < L.QuestBannerSeconds + 0.4f && qb.Showing) yield return null;
            bool gone = !qb.Showing;

            qb.ResetForTest();
            if (hasGiver) g.Restore(origId, origState, origBase);

            bool ok = shows && settled && popped && trackerPop && queued && next && glow && readyChime && reward && doneChime && gone;
            results.Add($"LOOK_QUEST giver={hasGiver} shows={shows} pop={popStart:0.00} settled={settled} tracker={trackerPop} queued={queued} next={next} glow={glow} chime={readyChime}/{doneChime} reward={reward} gone={gone} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
