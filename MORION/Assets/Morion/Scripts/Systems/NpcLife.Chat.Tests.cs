using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;

namespace Morion.Systems
{
    public static class NpcChatTests
    {
        // NPC_CHAT: rule: a pair is allowed only close, both left alone long enough and neither dozing; the speaker's
        // nods only go forward and peak at the set amount, the listener's stay within theirs. Live (two throwaway
        // villagers under the map, stepped directly, paired straight in): each turns to face the other, they swap
        // speaker at least twice, the speaker nods; two far apart can't chat; her coming near one breaks the chat up
        // for both.
        [AddonSelfTest]
        static IEnumerator NpcChatTest(List<string> results)
        {
            bool rule = NpcLife.ChatPairOk(5f, 9f, false, false, 3f, 3f, 1.5f, false, false)
                && !NpcLife.ChatPairOk(10f, 9f, false, false, 3f, 3f, 1.5f, false, false)
                && !NpcLife.ChatPairOk(5f, 9f, true, false, 3f, 3f, 1.5f, false, false)
                && !NpcLife.ChatPairOk(5f, 9f, false, false, 1f, 3f, 1.5f, false, false)
                && !NpcLife.ChatPairOk(5f, 9f, false, false, 3f, 3f, 1.5f, false, true);
            float talkMin = 0f, talkMax = 0f, listenMax = 0f;
            for (int i = 0; i <= 400; i++)
            {
                float t = i * 0.01f, s = NpcLife.ChatNod(t, true, 3.5f, 2.6f, 2f, 0.6f), l = NpcLife.ChatNod(t, false, 3.5f, 2.6f, 2f, 0.6f);
                talkMin = Mathf.Min(talkMin, s); talkMax = Mathf.Max(talkMax, s); listenMax = Mathf.Max(listenMax, Mathf.Abs(l));
            }
            rule &= talkMin > -1e-4f && talkMax <= 3.5f + 1e-4f && talkMax > 3.4f && listenMax <= 2f + 1e-4f && listenMax > 1.9f;

            var life = NpcLife.Instance;
            var L = Morion.UiSkin.Look;
            if (life == null || L == null || !L.NpcLifeEnabled || !L.NpcChatEnabled)
            {
                results.Add($"NPC_CHAT no NpcLife or off (live skipped) rule={rule} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            var ra = new GameObject("NpcChatTestA"); var va = new GameObject("Visual");
            var rb = new GameObject("NpcChatTestB"); var vb = new GameObject("Visual");
            float yawA = 0f, yawB = 0f, wantA = 0f, wantB = 0f, nodMax = 0f;
            int swaps = 0;
            bool farNo = false, broke = false, paired = false;
            try
            {
                life.NightForTest = 0f;   // by day: dozing villagers don't chat (NpcLife.Doze)
                Vector3 c = new Vector3(0f, -640f, 0f);
                ra.transform.position = c; ra.transform.rotation = Quaternion.identity;
                rb.transform.position = c + new Vector3(3f, 0f, 3f); rb.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                va.transform.SetParent(ra.transform, false); vb.transform.SetParent(rb.transform, false);
                var a = new NpcLife.Npc { Root = ra.transform, Visual = va.transform, BasePos = Vector3.zero, BaseRot = Quaternion.identity, BaseScale = Vector3.one, Phase = 0.3f };
                var b = new NpcLife.Npc { Root = rb.transform, Visual = vb.transform, BasePos = Vector3.zero, BaseRot = Quaternion.identity, BaseScale = Vector3.one, Phase = 2.1f };
                wantA = NpcLife.FaceYaw(ra.transform, rb.transform.position, L.NpcMaxTurn);
                wantB = NpcLife.FaceYaw(rb.transform, ra.transform.position, L.NpcMaxTurn);
                paired = life.ChatOkForTest(a, b);
                int s0 = life.ChatSwaps;
                life.ChatPairForTest(a, b);
                const float dt = 0.02f;
                float run = Mathf.Max(0.5f, L.NpcChatTurn) * 2.5f + 1f / Mathf.Max(0.05f, L.NpcChatRate);
                for (int i = 0; i < Mathf.CeilToInt(run / dt); i++)
                {
                    life.Step(a, L, dt, null); life.Step(b, L, dt, null);
                    nodMax = Mathf.Max(nodMax, a.ChatSpeaking ? a.ChatPitch : b.ChatPitch);
                }
                yawA = a.Yaw; yawB = b.Yaw;
                swaps = life.ChatSwaps - s0;
                // her coming near one breaks it up for both
                life.Step(a, L, dt, ra.transform.position + ra.transform.forward * 1f);
                broke = a.ChatWith == null && b.ChatWith == null;
                // far apart: no chat
                rb.transform.position = c + new Vector3(L.NpcChatRange + 3f, 0f, 0f);
                a.Near = false; a.AwayFor = 999f;
                farNo = !life.ChatOkForTest(a, b);
            }
            finally { life.NightForTest = null; Object.Destroy(ra); Object.Destroy(rb); }
            bool live = paired && Mathf.Abs(wantA) > 20f && Mathf.Abs(yawA - wantA) < 6f && Mathf.Abs(wantB) > 20f && Mathf.Abs(yawB - wantB) < 6f
                && swaps >= 2 && nodMax > L.NpcChatTalkDeg * 0.8f && broke && farNo;
            bool ok = rule && live;
            results.Add($"NPC_CHAT rule={rule} paired={paired} yaw={yawA:F0}~{wantA:F0}/{yawB:F0}~{wantB:F0} swaps={swaps} nod={nodMax:F1} broke={broke} far={farNo} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
