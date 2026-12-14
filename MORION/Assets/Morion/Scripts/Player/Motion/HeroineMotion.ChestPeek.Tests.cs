using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    public static class ChestPeekTests
    {
        // HMOTION_CHESTPEEK: rules (the peek is in by 0.6 s, held to s and gone 0.15 after; the delight starts after s,
        // is full a quarter of the way through the rest and gone at 1; the head turn toward the chest is signed and
        // held to its limit). Hook: a chest raising Opened right by her starts a peek (a stand-in chest with no reward,
        // not consumed); one far off does not. Live: she leans in and drops her head close to the full amounts, then
        // straightens back with her head up and shoulders lifted, her head turned toward the chest's side, over by its
        // length. No heroine, peek off or time paused: the live parts are reported, not judged.
        [AddonSelfTest]
        static IEnumerator ChestPeekTest(List<string> results)
        {
            bool rule = HeroineMotion.ChestPeekIn(0f, 0.35f) == 0f && HeroineMotion.ChestPeekIn(0.6f, 0.35f) == 0f
                        && Mathf.Abs(HeroineMotion.ChestPeekIn(0.3f, 0.35f) - 1f) < 1e-4f
                        && HeroineMotion.ChestPeekIn(0.1f, 0.35f) > 0f && HeroineMotion.ChestPeekIn(0.1f, 0.35f) < 1f
                        && HeroineMotion.ChestPeekIn(0.42f, 0.35f) > 0f && HeroineMotion.ChestPeekIn(0.42f, 0.35f) < 1f
                        && HeroineMotion.ChestPeekJoy(0.3f, 0.35f) == 0f && HeroineMotion.ChestPeekJoy(1f, 0.35f) == 0f
                        && Mathf.Abs(HeroineMotion.ChestPeekJoy(0.35f + 0.65f * 0.4f, 0.35f) - 1f) < 1e-4f
                        && HeroineMotion.ChestPeekJoy(0.9f, 0.35f) > 0f && HeroineMotion.ChestPeekJoy(0.9f, 0.35f) < 1f
                        && Mathf.Abs(HeroineMotion.ChestPeekTurn(Vector3.forward, Vector3.right, 25f) - 25f) < 1e-3f
                        && Mathf.Abs(HeroineMotion.ChestPeekTurn(Vector3.forward, new Vector3(-0.2f, 0f, 1f), 25f) + 11.31f) < 0.05f
                        && Mathf.Abs(HeroineMotion.ChestPeekTurn(Vector3.forward, Vector3.zero, 25f)) < 1e-6f;

            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var m = ctl != null ? ctl.GetComponent<HeroineMotion>() : null;
            if (m == null || !m.BonesFound || !m.Profile.Enabled || !m.Profile.ChestPeekEnabled || Time.timeScale < 0.05f)
            {
                results.Add($"HMOTION_CHESTPEEK no heroine/peek off or time paused (live skipped) rule={rule} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            var P = m.Profile;
            float len = Mathf.Max(0.2f, P.ChestPeekSeconds);
            bool hooked = false, farNo = false, over = false;
            float lean = 0f, back = 0f, down = 0f, upH = 0f, sh = 0f, yaw = 0f;
            GameObject stand = null;
            try
            {
                yield return null;   // the motion hooks itself on its first step
                Vector3 fwd = m.ChestPeekFwdForTest, feet = m.ChestPeekFeetForTest;
                Vector3 right = Vector3.Cross(Vector3.up, fwd);
                stand = new GameObject("ChestPeekSelfTest");
                var chest = stand.AddComponent<Interactable>();
                chest.RewardItemId = ""; chest.RewardGold = 0;

                m.ChestPeekClearForTest();
                int c0 = m.ChestPeeks;
                stand.transform.position = feet + fwd * (P.ChestPeekRadius + 3f);
                Interactable.OpenedForTest(chest);
                farNo = m.ChestPeeks == c0 && !m.ChestPeeking;
                stand.transform.position = feet + fwd * 1.2f + right * 0.6f;
                Interactable.OpenedForTest(chest);
                hooked = m.ChestPeeks == c0 + 1 && m.ChestPeeking;
                if (ChestFx.Instance != null) ChestFx.Instance.ClearForTest();

                float g = Time.time, r = Time.realtimeSinceStartup;
                while (m.ChestPeeking && Time.time - g < len + 0.5f && Time.realtimeSinceStartup - r < len + 5f)
                {
                    yield return null;
                    lean = Mathf.Max(lean, m.ChestPeekLeanNow); back = Mathf.Min(back, m.ChestPeekLeanNow);
                    down = Mathf.Max(down, m.ChestPeekHeadNow); upH = Mathf.Min(upH, m.ChestPeekHeadNow);
                    sh = Mathf.Max(sh, m.ChestPeekShoulderNow); yaw = Mathf.Max(yaw, m.ChestPeekYawNow);
                }
                over = !m.ChestPeeking && Time.time - g <= len + 0.2f;
            }
            finally
            {
                if (m != null) m.ChestPeekClearForTest();
                if (ChestFx.Instance != null) ChestFx.Instance.ClearForTest();
                if (stand != null) Object.Destroy(stand);
            }
            bool Near(float v, float full) => full <= 0.5f || (v > full * 0.85f && v <= full + 1e-3f);
            bool peeked = Near(lean, P.ChestPeekLeanDeg) && Near(down, P.ChestPeekHeadDownDeg);
            bool joyed = Near(-back, P.ChestPeekBackDeg) && Near(-upH, P.ChestPeekHeadUpDeg) && Near(sh, P.ChestPeekShoulderDeg);
            float expectYaw = Mathf.Min(Mathf.Max(0f, P.ChestPeekTurnDeg), Mathf.Atan2(0.6f, 1.2f) * Mathf.Rad2Deg);
            bool turned = P.ChestPeekTurnDeg <= 0.5f || (yaw > expectYaw * 0.85f && yaw <= expectYaw + 0.5f);
            bool ok = rule && hooked && farNo && peeked && joyed && turned && over;
            results.Add($"HMOTION_CHESTPEEK rule={rule} hooked={hooked} far={farNo} peeked={peeked}({lean:0.0}/{down:0.0}) delighted={joyed}({back:0.0}/{upH:0.0}/{sh:0.0}) turned={turned}({yaw:0.0}~{expectYaw:0.0}) over={over} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
