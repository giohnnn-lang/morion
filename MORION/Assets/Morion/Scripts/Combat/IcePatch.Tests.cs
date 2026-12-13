using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public static class IcePatchTests
    {
        // COMBAT_ICEPATCH: rules (a nova freezes a patch only on wet enough ground or in a pond, never with it off; the
        // patch fades in, holds and melts away); live: a patch spawned far away is drawn with its mesh, sized to the
        // radius, brightest mid-life and gone after its life; a patch under a live creature slows it (the nova's slow,
        // so it chills) and leaves its slow restored afterwards.
        [AddonSelfTest]
        static IEnumerator IcePatchTest(List<string> results)
        {
            var D = ScriptableObject.CreateInstance<HitFeelData>();
            bool due = !IcePatch.Due(D, 0f, false) && IcePatch.Due(D, 1f, false) && IcePatch.Due(D, 0f, true)
                       && !IcePatch.Due(D, Mathf.Max(0f, D.IcePatchMinWet - 0.05f), false);
            D.IcePatchInWater = false; due &= !IcePatch.Due(D, 0f, true); D.IcePatchInWater = true;
            D.IcePatchEnabled = false; due &= !IcePatch.Due(D, 1f, true); D.IcePatchEnabled = true;
            float life = 6f;
            bool fade = IcePatch.Fade(D, 0f, life) == 0f && IcePatch.Fade(D, life, life) == 0f
                        && Mathf.Approximately(IcePatch.Fade(D, life * 0.5f, life), 1f)
                        && IcePatch.Fade(D, D.IcePatchFadeIn * 0.5f, life) > 0f && IcePatch.Fade(D, D.IcePatchFadeIn * 0.5f, life) < 1f
                        && IcePatch.Fade(D, life - D.IcePatchFadeOut * 0.5f, life) < 1f;
            Object.Destroy(D);

            var L = MonsterAI.Feel;
            string look = "off (not judged)"; bool lookOk = true;
            if (L.IcePatchEnabled)
            {
                var p = IcePatch.Spawn(new Vector3(372f, 64f, -372f), 2.5f, Color.cyan);
                bool made = p != null;
                bool drawn = false, sized = false, mid = false, gone = false;
                if (made)
                {
                    var mf = p.GetComponent<MeshFilter>();
                    drawn = mf != null && mf.sharedMesh != null && mf.sharedMesh.vertexCount > 40 && p.GetComponent<MeshRenderer>() != null;
                    sized = Mathf.Approximately(p.transform.localScale.x, 2.5f) && Mathf.Approximately(p.Radius, 2.5f);
                    p.AgeForTest(p.Life * 0.5f);
                    mid = p.Shown > 0.9f;
                    p.AgeForTest(p.Life);   // at the end of its life: the next update removes it
                    // headless runs go very fast (tiny frame times), so wait on the patch, not on a frame count
                    float g0 = Time.time, w0 = Time.realtimeSinceStartup;
                    while (p != null && Time.time - g0 < 0.3f && Time.realtimeSinceStartup - w0 < 2f) yield return null;
                    gone = p == null || Time.timeScale < 0.05f;
                    if (p != null) Object.Destroy(p.gameObject);
                }
                lookOk = made && drawn && sized && mid && gone;
                look = $"made={made} drawn={drawn} sized={sized} mid={mid} gone={gone}";
            }

            string live = "no live creature (not judged)"; bool liveOk = true;
            MonsterAI pick = null;
            if (L.IcePatchEnabled && Time.timeScale >= 0.05f)
                foreach (var m in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
                {
                    var c = m.GetComponent<Combatant>();
                    if (m.isActiveAndEnabled && !m.Vanished && c != null && !c.IsDead) { pick = m; break; }
                }
            if (pick != null)
            {
                float f0 = pick.SlowFactor, u0 = pick.SlowUntil;
                IcePatch p = null;
                bool was = IcePatch.IcePatchLiveForTest;
                try
                {
                    IcePatch.IcePatchLiveForTest = true;
                    p = IcePatch.Spawn(pick.transform.position, 2f, Color.cyan);
                    p.AgeForTest(p.Life * 0.4f);
                    int n = p.ChillOn();
                    bool slowed = n >= 1 && pick.SlowFactor <= Mathf.Clamp(L.IcePatchSlow, 0.1f, 1f) + 1e-4f && pick.SlowUntil > Time.time;
                    yield return null;
                    bool chills = pick == null || !L.ChillEnabled || pick.ChillShare > 0f;
                    liveOk = slowed && chills;
                    live = $"{pick.name} on={n} slow={pick.SlowFactor:F2} chill={chills}";
                }
                finally
                {
                    IcePatch.IcePatchLiveForTest = was;
                    if (p != null) Object.Destroy(p.gameObject);
                    if (pick != null) { pick.SlowFactor = f0; pick.SlowUntil = u0; }
                }
            }

            bool ok = due && fade && lookOk && liveOk;
            results.Add($"COMBAT_ICEPATCH due={due} fade={fade} look {look} live {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
