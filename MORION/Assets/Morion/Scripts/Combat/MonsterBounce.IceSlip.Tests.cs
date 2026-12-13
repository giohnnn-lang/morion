using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public static class MonsterIceSlipTests
    {
        // MMOTION_ICESLIP: rules (the wobble eases in and out over IceSlipEase; nothing at weight 0; moving teeters harder
        // than standing; a patch covers its middle, not 10 m off, and not once mostly melted); live: a creature on ice
        // teeters by about the profile's angle, and steadies to nothing after stepping off.
        [AddonSelfTest]
        static IEnumerator IceSlipTest(List<string> results)
        {
            var P = ScriptableObject.CreateInstance<CreatureMotionProfile>();
            bool ease = Mathf.Approximately(MonsterBounce.IceSlipWeight(0f, true, 0.5f, 0.25f), 0.5f)
                        && MonsterBounce.IceSlipWeight(0.5f, false, 0.5f, 0.5f) == 0f && MonsterBounce.IceSlipWeight(0f, true, 0f, 0.01f) == 1f;
            float still = 0f, moving = 0f;
            for (int i = 0; i < 200; i++)
            {
                float t = i * 0.01f;
                still = Mathf.Max(still, Mathf.Abs(MonsterBounce.IceSlipShape(P, 1f, 0f, t, 0f).z));
                moving = Mathf.Max(moving, Mathf.Abs(MonsterBounce.IceSlipShape(P, 1f, 1f, t, 0f).z));
            }
            bool shape = MonsterBounce.IceSlipShape(P, 0f, 1f, 0.3f, 0f) == Vector3.zero && moving > still && still > P.IceSlipRollStill * 0.9f;
            Object.Destroy(P);

            bool covers = true;
            var patch = IcePatch.Spawn(new Vector3(-374f, 64f, 374f), 2f, Color.cyan);
            if (patch != null)
            {
                patch.AgeForTest(patch.Life * 0.5f);
                Vector3 c = patch.transform.position;
                covers = IcePatch.Covers(c) && !IcePatch.Covers(c + Vector3.right * 10f);
                patch.AgeForTest(patch.Life - 0.001f);
                covers &= !IcePatch.Covers(c);
                Object.Destroy(patch.gameObject);
            }

            string live = "no live creature (not judged)"; bool liveOk = true;
            MonsterBounce pick = null;
            if (Time.timeScale >= 0.05f)
                foreach (var b in Object.FindObjectsByType<MonsterBounce>(FindObjectsInactive.Exclude))
                {
                    var cb = b.GetComponent<Combatant>();
                    var ai = b.GetComponent<MonsterAI>();
                    if (!b.isActiveAndEnabled || b.Visual == null || b.Profile == null || !b.Profile.IceSlipEnabled
                        || (cb != null && cb.IsDead) || (ai != null && (ai.Vanished || ai.FrozenNow))) continue;
                    pick = b; break;
                }
            if (pick != null)
            {
                var Q = pick.Profile;
                var body = pick.GetComponent<Combatant>();
                bool? was = pick.OnIceOverride;
                try
                {
                    pick.OnIceOverride = true;
                    float peak = 0f; bool alive = true;
                    float g = Time.time, r = Time.realtimeSinceStartup, span = Q.IceSlipEase + 1.5f / Mathf.Max(0.1f, Q.IceSlipHz);
                    while (Time.time - g < span && Time.realtimeSinceStartup - r < span + 5f)
                    {
                        yield return null;
                        if (pick == null || (body != null && body.IsDead)) { alive = false; break; }
                        peak = Mathf.Max(peak, Mathf.Abs(pick.IceSlipEuler.z));
                    }
                    bool full = alive && Mathf.Approximately(pick.IceSlipNow, 1f);
                    if (alive) pick.OnIceOverride = false;
                    g = Time.time; r = Time.realtimeSinceStartup;
                    while (alive && Time.time - g < Q.IceSlipEase + 0.2f && Time.realtimeSinceStartup - r < 5f)
                    {
                        yield return null;
                        if (pick == null || (body != null && body.IsDead)) { alive = false; break; }
                    }
                    if (!alive) live = "creature gone (not judged)";
                    else
                    {
                        bool steady = pick.IceSlipNow == 0f && pick.IceSlipEuler == Vector3.zero;
                        float most = Mathf.Max(Q.IceSlipRollStill, Q.IceSlipRollMoving);
                        liveOk = full && steady && peak > Q.IceSlipRollStill * 0.7f && peak <= most * 1.01f;
                        live = $"{pick.SpeciesId} full={full} teeter={peak:F1}deg({Q.IceSlipRollStill:F0}..{Q.IceSlipRollMoving:F0}) steady={steady}";
                    }
                }
                finally { if (pick != null) pick.OnIceOverride = was; }
            }
            bool ok = ease && shape && covers && liveOk;
            results.Add($"MMOTION_ICESLIP ease={ease} shape={shape}({still:F1}<{moving:F1}) covers={covers} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
