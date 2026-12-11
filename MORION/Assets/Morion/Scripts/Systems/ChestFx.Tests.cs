using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;

namespace Morion.Systems
{
    public static class ChestFxTests
    {
        // LOOK_CHEST: on a throwaway chest (body + "ChestLid" child) the lid is found, the body squashes in the
        // wind-up and returns to rest, the lid swings open about its back edge (the hinge stays put, the front
        // rises, it ends near ChestOpenAngle) on the side away from her, glitter and a light burst out, "+N G"
        // shows, the sound plays, and the light is cleaned up afterwards.
        [AddonSelfTest]
        static IEnumerator ChestTest(List<string> results)
        {
            var L = UiSkin.Look;
            if (!L.ChestFxEnabled) { results.Add("LOOK_CHEST off in profile PASS"); yield break; }
            if (ChestFx.Instance == null) new GameObject("ChestFx").AddComponent<ChestFx>();
            yield return null;
            var fx = ChestFx.Instance;
            if (fx == null) { results.Add("LOOK_CHEST no chest fx FAIL"); yield break; }
            fx.ClearForTest();

            var root = new GameObject("ChestSelfTest");
            root.transform.position = new Vector3(-60f, 0f, -60f);
            var model = new GameObject("Model").transform; model.SetParent(root.transform, false);
            var body = GameObject.CreatePrimitive(PrimitiveType.Cube); body.name = "ChestBase";
            body.transform.SetParent(model, false); body.transform.localPosition = new Vector3(0f, 0.25f, 0f); body.transform.localScale = new Vector3(0.8f, 0.5f, 0.5f);
            var lidGo = GameObject.CreatePrimitive(PrimitiveType.Cube); lidGo.name = "ChestLid";
            lidGo.transform.SetParent(model, false); lidGo.transform.localPosition = new Vector3(0f, 0.6f, 0f); lidGo.transform.localScale = new Vector3(0.8f, 0.2f, 0.5f);
            foreach (var col in root.GetComponentsInChildren<Collider>()) Object.Destroy(col);
            var chest = root.AddComponent<Interactable>();
            chest.RewardGold = 30;
            try
            {
                var lid = lidGo.transform;
                bool found = ChestFx.FindLid(root.transform) == lid;
                // she stands in front, on +z: the lid must hinge on the -z edge and lift its +z edge
                Vector3 hingeExpect = new Vector3(-60f, 0.5f, -60.25f);
                Vector3 frontEdge0 = lid.position + new Vector3(0f, -0.1f, 0.25f);
                int plays = Sfx.PlayCount("chest");
                int gold0 = fx.GoldShown;
                var o = fx.Play(chest, Vector3.forward * 2f, null, chest.RewardGold, null);
                bool handled = chest.LidAnimatedElsewhere;

                float minY = 1f;
                for (int i = 0; i < Mathf.CeilToInt(L.ChestWindup * 60f) - 1; i++) { fx.Step(1f / 60f); minY = Mathf.Min(minY, model.localScale.y); }
                bool squashed = minY < 1f - L.ChestSquash * 0.4f;
                fx.Step(1f / 60f); fx.Step(1f / 60f);
                bool rested = (model.localScale - Vector3.one).sqrMagnitude < 1e-6f;

                float peak = 0f; bool lit = false; int glints = 0;
                Light glow = null;
                for (int i = 0; i < Mathf.CeilToInt(L.ChestOpenSeconds * 60f) + 2; i++)
                {
                    fx.Step(1f / 60f);
                    peak = Mathf.Max(peak, o.Angle);
                    if (o.Glow != null) { glow = o.Glow; lit |= o.Glow.intensity > 0.1f; }
                    glints = Mathf.Max(glints, fx.LastGlints);
                }
                float endAngle = o.Angle;
                // lid's back-bottom edge stays at the hinge; its front edge has gone up
                Vector3 backEdge = lid.TransformPoint(new Vector3(0f, -0.5f, -0.5f));
                Vector3 frontEdge = lid.TransformPoint(new Vector3(0f, -0.5f, 0.5f));
                bool hinged = (o.Hinge - hingeExpect).magnitude < 0.03f && (backEdge - hingeExpect).magnitude < 0.03f;
                bool lifted = frontEdge.y > frontEdge0.y + 0.3f;
                bool angleOk = Mathf.Abs(endAngle - L.ChestOpenAngle) < 3f && peak >= endAngle - 0.5f;
                bool sparks = HitFeedback.Instance != null && HitFeedback.Instance.Sparks != null;
                bool glintOk = !sparks || glints == L.ChestGlints + L.ChestCoins;
                bool goldOk = fx.GoldShown == gold0 + 1;
                bool sound = Sfx.PlayCount("chest") == plays + 1 && Sfx.Peak("chest") > 0.05f;

                for (int i = 0; i < Mathf.CeilToInt(L.ChestLightSeconds * 60f) + 30; i++) fx.Step(1f / 60f);
                bool cleaned = fx.Active.Count == 0 && o.Glow == null && glow != null;

                bool ok = found && handled && squashed && rested && lit && hinged && lifted && angleOk && glintOk && goldOk && sound && cleaned;
                results.Add($"LOOK_CHEST lid={found} squash={minY:F2} rest={rested} angle={endAngle:F0}(peak {peak:F0}) hinge={(backEdge - hingeExpect).magnitude:F3}m lift={frontEdge.y - frontEdge0.y:F2}m light={lit} glints={glints}{(sparks ? "" : "(no sparks)")} gold={goldOk} sound={sound} cleaned={cleaned} {(ok ? "PASS" : "FAIL")}");
            }
            finally { Object.Destroy(root); }
        }
    }
}
