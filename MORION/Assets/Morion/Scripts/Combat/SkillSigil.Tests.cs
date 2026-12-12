using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public static class SkillSigilTests
    {
        // COMBAT_SKILLSIGIL: rules (size follows the skill's radius within limits; it tightens while charging and
        // flares past its end size after; glow rises to full at release and fades to nothing); live (test point under
        // the map): a sigil appears for a 0.25 s charge, follows its owner, flares, and is gone after the flare.
        [AddonSelfTest]
        static IEnumerator SkillSigilTest(List<string> results)
        {
            var D = ScriptableObject.CreateInstance<HitFeelData>();
            bool size = Mathf.Approximately(SkillSigil.RadiusFor(0f, D), D.SigilRadiusMin)
                     && Mathf.Approximately(SkillSigil.RadiusFor(100f, D), D.SigilRadiusMax)
                     && Mathf.Approximately(SkillSigil.RadiusFor(3f, D), Mathf.Clamp(3f * D.SigilRadiusMul, D.SigilRadiusMin, D.SigilRadiusMax));
            float c = 0.3f;
            float s0 = SkillSigil.ScaleAt(0f, c, D), s1 = SkillSigil.ScaleAt(c * 0.5f, c, D), s2 = SkillSigil.ScaleAt(c - 1e-4f, c, D);
            float s3 = SkillSigil.ScaleAt(c + D.SigilFlareSeconds, c, D);
            bool tightens = s0 > s1 && s1 > s2 && Mathf.Abs(s2 - D.SigilEndScale) < 0.01f;
            bool flares = s3 > s2 && Mathf.Abs(s3 - D.SigilFlareScale) < 0.01f;
            float g0 = SkillSigil.GlowAt(0.1f, c, D), g1 = SkillSigil.GlowAt(c - 1e-4f, c, D);
            float g2 = SkillSigil.GlowAt(c + D.SigilFlareSeconds * 0.5f, c, D), g3 = SkillSigil.GlowAt(c + D.SigilFlareSeconds, c, D);
            bool glow = g0 > 0f && g0 < g1 && g1 > 0.99f && g2 < g1 && g2 > 0f && g3 < 1e-3f;
            Object.Destroy(D);
            bool rules = size && tightens && flares && glow;
            string ruleText = $"size={size} tightens={tightens} flares={flares} glow={glow}";

            if (!SkillSigilFeelOn())
            {
                results.Add($"COMBAT_SKILLSIGIL {ruleText} (live skipped: off in data) {(rules ? "PASS" : "FAIL")}");
                yield break;
            }

            var owner = new GameObject("SigilTestOwner").transform;
            owner.position = new Vector3(740f, -470f, 760f);
            SkillSigil sig = null;
            bool appeared = false, follows = false, flared = false, gone = false;
            float peakScale = 0f, chargeScale = 0f;
            try
            {
                int spawned = SkillSigil.Spawned;
                sig = SkillSigil.Begin(owner, new Color(0.5f, 0.8f, 1f), 0.25f, 3f);
                appeared = sig != null && SkillSigil.Spawned == spawned + 1;
                yield return null;
                owner.position += new Vector3(2f, 0f, 0f);
                yield return null;
                if (sig != null)
                {
                    var p = sig.transform.position;
                    follows = Mathf.Abs(p.x - owner.position.x) < 0.01f && Mathf.Abs(p.z - owner.position.z) < 0.01f;
                    chargeScale = sig.ScaleShown;
                }
                float t0 = Time.realtimeSinceStartup;
                while (sig != null && Time.realtimeSinceStartup - t0 < 2f)
                {
                    if (sig.Flaring) { flared = true; peakScale = Mathf.Max(peakScale, sig.ScaleShown); }
                    yield return null;
                }
                gone = sig == null;
            }
            finally
            {
                if (sig != null) Object.Destroy(sig.gameObject);
                if (owner != null) Object.Destroy(owner.gameObject);
            }
            bool live = appeared && follows && flared && peakScale > chargeScale * 0.95f && gone;
            bool ok = rules && live;
            results.Add($"COMBAT_SKILLSIGIL {ruleText} appeared={appeared} follows={follows} flared={flared}(scale {chargeScale:0.00}->{peakScale:0.00}) gone={gone} {(ok ? "PASS" : "FAIL")}");
        }

        static bool SkillSigilFeelOn()
        {
            var hf = HitFeedback.Instance;
            if (hf != null && hf.Data != null) return hf.Data.SigilEnabled;
            var d = Resources.Load<HitFeelData>("MorionFeel/HitFeel");
            return d == null || d.SigilEnabled;
        }
    }
}
