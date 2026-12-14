using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Player;
using Morion.Systems;

namespace Morion.Systems
{
    public static class NpcHumTests
    {
        // NPC_HUM: the rules (who may hum, how many notes), then a real tune from a villager she has left alone:
        // the notes go up one after another and the tune ends by itself.
        [AddonSelfTest]
        static IEnumerator NpcHumTune(List<string> results)
        {
            bool rules =
                NpcHum.NpcHumAllowed(false, 0.2f, 0.6f, 0.1f, 0.3f, 10f, 26f)
                && !NpcHum.NpcHumAllowed(true, 0.2f, 0.6f, 0.1f, 0.3f, 10f, 26f)     // she is with them
                && !NpcHum.NpcHumAllowed(false, 0.9f, 0.6f, 0.1f, 0.3f, 10f, 26f)    // deep night
                && !NpcHum.NpcHumAllowed(false, 0.2f, 0.6f, 0.8f, 0.3f, 10f, 26f)    // rain
                && !NpcHum.NpcHumAllowed(false, 0.2f, 0.6f, 0.1f, 0.3f, 40f, 26f)    // too far to see
                && NpcHum.NpcHumNoteCount(0f, 2, 4) == 2
                && NpcHum.NpcHumNoteCount(0.99f, 2, 4) == 4
                && NpcHum.NpcHumNoteCount(1f, 2, 4) == 4
                && NpcHum.NpcHumNoteCount(0.5f, 3, 1) == 3;                          // max below min: min
            var hum = NpcHum.Instance; var life = NpcLife.Instance; var notes = HumNotes.Instance;
            if (hum == null || life == null || notes == null || !UiSkin.Look.NpcHumEnabled || !UiSkin.Look.HumEnabled)
            {
                results.Add($"NPC_HUM rules={rules} live=not judged (no villagers or hum off) {(rules ? "PASS" : "FAIL")}");
                yield break;
            }
            NpcLife.Npc pick = null;
            foreach (var n in life.Npcs) if (n != null && n.Root != null && !n.Near && n.AwayFor >= UiSkin.Look.NpcReturnDelay) { pick = n; break; }
            if (pick == null)
            {
                results.Add($"NPC_HUM rules={rules} live=not judged (she is with every villager) {(rules ? "PASS" : "FAIL")}");
                yield break;
            }
            int before = hum.Notes, spawnedBefore = notes.Spawned;
            bool started = false, ended = false; int planned = 0;
            try
            {
                hum.AllowAllForTest = true;
                started = hum.StartTuneForTest(pick);
                planned = hum.LeftForTest(pick);
                float limit = planned * Mathf.Max(0.1f, UiSkin.Look.NpcHumNoteGap) * 1.3f + 1.5f, t = 0f;
                while (t < limit)
                {
                    yield return null;
                    t += Time.unscaledDeltaTime;
                    if (pick.Near || pick.Root == null) break;
                    if (hum.LeftForTest(pick) == 0) { ended = true; break; }
                }
            }
            finally { hum.ResetForTest(); }
            if (!ended && (pick.Near || pick.Root == null))
            {
                results.Add($"NPC_HUM rules={rules} live=not judged (she came over mid-tune) {(rules ? "PASS" : "FAIL")}");
                yield break;
            }
            int sung = hum.Notes - before, shown = notes.Spawned - spawnedBefore;
            bool ok = rules && started && planned >= 1 && ended && sung >= 1 && shown >= 1;
            results.Add($"NPC_HUM rules={rules} started={started} planned={planned} ended={ended} sung={sung} shown={shown} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
