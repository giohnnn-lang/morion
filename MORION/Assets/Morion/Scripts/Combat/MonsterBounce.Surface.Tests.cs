using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Combat
{
    public partial class MonsterBounce
    {
        // MMOTION_TOUCHSFX: the paw and blob clips synthesize short and non-silent; the falloff is 1 near her, 0 far
        // and falls in between; a paw plays once (the shared gap holds back a second at once), a squishy species
        // plays a blob, a creature beyond Far is silent; hard ground keeps fewer puffs; bigger strides sound lower.
        // Live: a monster made to travel lands at least once, and that touchdown's dust colour and puffs match the
        // ground it read. Sounds are judged in one frame, so other monsters can't play in between.
        [AddonSelfTest]
        static IEnumerator TouchdownSfxTest(List<string> results)
        {
            var why = new List<string>();
            var S = Sfx.Profile;
            Sfx.EnsureClips();
            foreach (var clip in new[] { "paw", "blob" })
                if (!(Sfx.Peak(clip) > 0.05f && Sfx.Length(clip) > 0.02f && Sfx.Length(clip) <= 0.14f)) why.Add(clip + " clip");

            float near = S.CreatureStepNear, far = S.CreatureStepFar;
            float fNear = Sfx.CreatureStepFalloff(near * 0.5f, near, far), fMid = Sfx.CreatureStepFalloff((near + far) * 0.5f, near, far);
            float fFar = Sfx.CreatureStepFalloff(far + 1f, near, far);
            if (Mathf.Abs(fNear - 1f) > 1e-4f || fFar > 1e-4f || !(fMid > 0.05f && fMid < 0.95f)) why.Add($"falloff {fNear:0.00}/{fMid:0.00}/{fFar:0.00}");

            if (S.CreatureStepsEnabled)
            {
                int p0 = Sfx.PlayCount("paw"), b0 = Sfx.PlayCount("blob");
                Sfx.ResetCreatureStepGapForTest();
                bool first = Sfx.PlayCreatureStep(StepSurface.Stone, false, near * 0.5f);
                bool second = Sfx.PlayCreatureStep(StepSurface.Stone, false, near * 0.5f);
                if (!first || second || Sfx.PlayCount("paw") != p0 + 1) why.Add($"paw once ({first}/{second})");
                Sfx.ResetCreatureStepGapForTest();
                bool blob = Sfx.PlayCreatureStep(StepSurface.Soil, true, near * 0.5f);
                if (!blob || Sfx.PlayCount("blob") != b0 + 1 || Sfx.LastCreatureStepClip != "blob") why.Add("blob");
                Sfx.ResetCreatureStepGapForTest();
                int p1 = Sfx.PlayCount("paw");
                if (Sfx.PlayCreatureStep(StepSurface.Soil, false, far + 1f) || Sfx.PlayCount("paw") != p1) why.Add("far heard");
                Sfx.ResetCreatureStepGapForTest();
            }

            var M = ScriptableObject.CreateInstance<Data.CreatureMotionProfile>();
            if (PuffsFor(4, StepSurface.Soil, M.TouchdownHardPuffShare) != 4 || PuffsFor(4, StepSurface.Stone, 0.5f) != 2 || PuffsFor(1, StepSurface.Wood, 0f) != 0) why.Add("puffs");
            M.CycleDist = 0.6f; float small = PitchFor(M);
            M.CycleDist = 1.5f; float big = PitchFor(M);
            if (!(small > big)) why.Add($"pitch {small:0.00}<={big:0.00}");
            Object.Destroy(M);

            string live = "no monster (skipped)";
            MonsterBounce mb = null;
            foreach (var b in Object.FindObjectsByType<MonsterBounce>(FindObjectsSortMode.None))
            {
                var c = b.GetComponent<Combatant>();
                if (b.Profile != null && b.Visual != null && (c == null || !c.IsDead)) { mb = b; break; }
            }
            if (mb != null)
            {
                int t0 = mb.Touchdowns;
                // small steps (1/20 of a stride = pi/20 of phase): a quarter-stride step repeats the same phases
                // every 4 calls and can step over the narrow touchdown window every time (PC flake "no touchdown")
                for (int i = 0; i < 100 && mb.Touchdowns == t0; i++) mb.SimulateTravel(mb._cycleDist * 0.05f);
                if (mb.Touchdowns == t0) why.Add("no touchdown");
                else
                {
                    var P = mb.Profile;
                    var s = mb.LastTouchdownSurface;
                    bool colorOk = !P.TouchdownSurfaceEnabled || mb.LastTouchdownDust == DustColorFor(s, P);
                    bool puffsOk = !P.TouchdownSurfaceEnabled || mb.LastTouchdownPuffs == PuffsFor(P.TouchdownPuffs, s, P.TouchdownHardPuffShare);
                    if (!colorOk || !puffsOk) why.Add($"touchdown dust {s}");
                    live = $"{mb.SpeciesId} on {s} puffs={mb.LastTouchdownPuffs} dist={mb.LastTouchdownDistance:0.0} heard={mb.LastTouchdownHeard}";
                }
            }
            yield return null;
            bool ok = why.Count == 0;
            results.Add($"MMOTION_TOUCHSFX {(ok ? live : string.Join(",", why) + " | " + live)} vol={S.CreatureStep:0.00} near={near:0.0} far={far:0.0} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
