using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Morion.Systems
{
    public static class NpcLifeTests
    {
        // LOOK_NPC: the turn toward her is clamped to the profile limit and is zero straight ahead; a stand-in NPC
        // greets her once when she arrives, turns toward her about its own position (the visual keeps its distance
        // from the root), looks back home after she leaves, and a cheer bounces it and then settles; the scene's
        // quest giver / shopkeeper are picked up.
        [AddonSelfTest]
        static IEnumerator NpcLifeTest(List<string> results)
        {
            var L = UiSkin.Look;
            if (!L.NpcLifeEnabled) { results.Add("LOOK_NPC off in profile PASS"); yield break; }
            if (NpcLife.Instance == null) new GameObject("NpcLife").AddComponent<NpcLife>();
            yield return null;
            var life = NpcLife.Instance;
            if (life == null) { results.Add("LOOK_NPC no npc system FAIL"); yield break; }

            var root = new GameObject("NpcLifeTestRoot").transform;
            root.position = new Vector3(500f, 0f, 500f); root.rotation = Quaternion.identity;
            var vis = new GameObject("Vis").transform; vis.SetParent(root, false); vis.localPosition = new Vector3(0.3f, 0.1f, 0f);
            try
            {
                float side = NpcLife.FaceYaw(root, root.position + new Vector3(10f, 0f, 0f), L.NpcMaxTurn);
                float ahead = NpcLife.FaceYaw(root, root.position + new Vector3(0f, 0f, 5f), L.NpcMaxTurn);
                float diag = NpcLife.FaceYaw(root, root.position + new Vector3(-1f, 0f, 1f), 80f);
                bool clampOk = Mathf.Abs(side - Mathf.Min(90f, L.NpcMaxTurn)) < 0.5f && Mathf.Abs(ahead) < 0.5f && Mathf.Abs(diag + 45f) < 0.5f;

                var n = new NpcLife.Npc { Owner = null, Root = root, Visual = vis, BasePos = vis.localPosition, BaseRot = vis.localRotation, BaseScale = vis.localScale };
                int greets0 = life.Greets;
                Vector3 her = root.position + new Vector3(Mathf.Min(L.NpcFaceRange * 0.6f, 2.5f), 0f, 0.5f);
                float want = NpcLife.FaceYaw(root, her, L.NpcMaxTurn);
                float maxScale = 0f;
                for (int i = 0; i < 120; i++) { life.Step(n, L, 1f / 60f, her); maxScale = Mathf.Max(maxScale, Mathf.Abs(n.Bounce)); }
                bool greeted = life.Greets == greets0 + 1;
                bool turned = Mathf.Abs(n.Yaw - want) < 3f && Mathf.Abs(want) > 5f;
                float keep = new Vector2(vis.localPosition.x, vis.localPosition.z).magnitude;
                bool pivotOk = Mathf.Abs(keep - 0.3f) < 0.01f && Mathf.Abs(vis.localPosition.y - 0.1f) < 1e-4f;
                bool bounced = maxScale > L.NpcGreetBounce * 0.4f && Mathf.Abs(vis.localScale.y - 1f) < 0.3f;

                // she leaves: holds a moment, then looks back home
                for (int i = 0; i < Mathf.CeilToInt(60f * (L.NpcReturnDelay + 2.5f)); i++) life.Step(n, L, 1f / 60f, null);
                bool home = Mathf.Abs(n.Yaw) < 2f;

                // she returns right away: no second greeting inside the gap (in sim time Time.time is frozen)
                for (int i = 0; i < 30; i++) life.Step(n, L, 1f / 60f, her);
                bool noRegreet = L.NpcGreetGap <= 0f || life.Greets == greets0 + 1;

                // cheer: a bigger double bounce that settles
                int cheers0 = life.Cheers; float peak = 0f;
                life.CheerForTest(n);
                for (int i = 0; i < 60; i++) { life.Step(n, L, 1f / 60f, her); peak = Mathf.Max(peak, Mathf.Abs(n.Bounce)); }
                for (int i = 0; i < 300; i++) life.Step(n, L, 1f / 60f, her);
                bool cheered = life.Cheers == cheers0 + 1 && peak > L.NpcCheerBounce * 0.4f && Mathf.Abs(n.Bounce) < 0.01f;

                life.RescanForTest();
                bool sceneHas = Object.FindAnyObjectByType<QuestGiver>() != null || Object.FindAnyObjectByType<Shopkeeper>() != null;
                int found = 0; foreach (var x in life.Npcs) if (x.Owner != null) found++;
                bool sceneOk = !sceneHas || found >= 1;

                bool ok = clampOk && greeted && turned && pivotOk && bounced && home && noRegreet && cheered && sceneOk;
                results.Add($"LOOK_NPC clamp={side:F0}/{ahead:F0}/{diag:F0} greet={greeted} yaw={n.Yaw:F0}~{want:F0} pivot={keep:F2} bounce={maxScale:F3} home={home} noRegreet={noRegreet} cheerPeak={peak:F3} found={found} {(ok ? "PASS" : "FAIL")}");
            }
            finally { Object.Destroy(root.gameObject); }
        }
    }
}
