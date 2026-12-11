using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public partial class BossPulse
    {
        // MMOTION_BOSS_RECOIL: on a throw-away boss body (boss asset, neutral pose), a hit pushing toward +x tips
        // the pivot's top toward +x and slides it that way, a hit toward -z does the same toward -z, the root
        // never moves, and everything settles within 2.5 s.
        [AddonSelfTest]
        static IEnumerator BossRecoilTest(List<string> results)
        {
            var profile = Resources.Load<CreatureMotionProfile>("MorionMotion/Creature_slime_king");
            if (profile == null || !profile.BossDetails) { results.Add("MMOTION_BOSS_RECOIL boss profile missing/off FAIL"); yield break; }
            if (!profile.BossRecoilEnabled) { results.Add("MMOTION_BOSS_RECOIL off in profile PASS"); yield break; }

            var go = new GameObject("BossRecoilSelfTest");
            go.transform.position = new Vector3(40f, -400f, 0f);
            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.Destroy(body.GetComponent<Collider>());
            body.transform.SetParent(go.transform, false);
            body.transform.localPosition = new Vector3(0f, 1f, 0f);
            body.transform.localScale = new Vector3(2f, 2f, 2f);
            var boss = go.AddComponent<BossPulse>();
            boss.Profile = profile;
            yield return null; yield return null;
            var pivot = boss.Pivot;
            if (pivot == null) { Object.Destroy(go); results.Add("MMOTION_BOSS_RECOIL no pivot built FAIL"); yield break; }
            boss.DebugPose(true, Vector3.zero, Vector3.one, 0f);
            Vector3 root0 = go.transform.position;

            float tipX = 0f, slideX = 0f, tipZ = 0f, slideZ = 0f;
            for (int pass = 0; pass < 2; pass++)
            {
                Vector3 dir = pass == 0 ? Vector3.right : Vector3.back;
                boss.ResetRecoilForTest();
                yield return null; yield return null;   // let the pivot settle to the reset springs first
                Vector3 base0 = pivot.position;
                Quaternion rot0 = pivot.rotation;
                boss.RecoilFrom(dir, false);
                float tip = 0f, slide = 0f, t0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t0 < 0.6f)
                {
                    yield return null;
                    Vector3 up = (pivot.rotation * Quaternion.Inverse(rot0)) * Vector3.up;
                    tip = Mathf.Max(tip, Vector3.Dot(up, dir));
                    slide = Mathf.Max(slide, Vector3.Dot(pivot.position - base0, dir));
                }
                if (pass == 0) { tipX = tip; slideX = slide; } else { tipZ = tip; slideZ = slide; }
            }
            float t1 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t1 < 2.5f) yield return null;
            float restDeg = boss.RecoilTilt.magnitude, restM = boss.RecoilShove.magnitude;
            bool rootKept = (go.transform.position - root0).sqrMagnitude < 1e-8f;
            boss.DebugPose(false);
            Object.Destroy(go);

            float Deg(float s) => Mathf.Asin(Mathf.Clamp01(s)) * Mathf.Rad2Deg;
            bool ok = Deg(tipX) > 2.5f && Deg(tipZ) > 2.5f && slideX > 0.04f && slideZ > 0.04f && restDeg < 0.5f && restM < 0.01f && rootKept;
            results.Add($"MMOTION_BOSS_RECOIL tipX={Deg(tipX):F1}deg tipZ={Deg(tipZ):F1}deg slideX={slideX:F2}m slideZ={slideZ:F2}m rest={restDeg:F2}deg/{restM:F3}m rootKept={rootKept} {(ok ? "PASS" : "FAIL")}");
        }

        void ResetRecoilForTest()
        {
            _recX.Reset(); _recZ.Reset(); _shoveX.Reset(); _shoveZ.Reset();
            _wobblePitch.Reset(); _wobbleRoll.Reset(); _lean.Reset(); _jelly.Reset();
        }
    }
}
