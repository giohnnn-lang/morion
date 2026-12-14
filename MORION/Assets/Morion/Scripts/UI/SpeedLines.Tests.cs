using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Systems;

namespace Morion
{
    public static class SpeedLinesTests
    {
        // UI_SPEEDLINES: rules (a burst rushes in, holds and eases out to nothing; the gather builds with its share and
        // tops out at its max; the tips close in as strength grows; each line's shape is the same for the same deal and
        // changes with the next, keeps near its even place round the edge, reaches at least the inner mark and has a
        // width and alpha in range; a point at 1.5 lies past the screen's corner). Live: a burst draws every line and
        // fades to nothing; a weaker burst does not cut a stronger one short; a pretend gather draws lines at about the
        // gather strength. Hooks: a critical kill of a stand-in creature bursts, a plain kill and a crit without a kill
        // do not.
        [AddonSelfTest]
        static IEnumerator SpeedLinesTest(List<string> results)
        {
            var L = UiSkin.Look;
            const float eps = 1e-3f;

            bool burst = SpeedLines.SpeedBurst(-0.1f, 0.05f, 0.12f, 0.4f) < eps
                         && Mathf.Abs(SpeedLines.SpeedBurst(0.025f, 0.05f, 0.12f, 0.4f) - 0.5f) < eps
                         && Mathf.Abs(SpeedLines.SpeedBurst(0.1f, 0.05f, 0.12f, 0.4f) - 1f) < eps
                         && Mathf.Abs(SpeedLines.SpeedBurst(0.37f, 0.05f, 0.12f, 0.4f) - 0.25f) < eps
                         && SpeedLines.SpeedBurst(0.6f, 0.05f, 0.12f, 0.4f) < eps;
            bool gather = SpeedLines.SpeedGather(false, 1f, 0.75f) < eps
                          && SpeedLines.SpeedGather(true, 0f, 0.75f) < eps
                          && Mathf.Abs(SpeedLines.SpeedGather(true, 1f, 0.75f) - 0.75f) < eps
                          && Mathf.Abs(SpeedLines.SpeedGather(true, 0.5f, 0.8f) - 0.4f) < eps;
            bool inner = Mathf.Abs(SpeedLines.SpeedInner(0f, 0.95f, 0.6f) - 0.95f) < eps
                         && Mathf.Abs(SpeedLines.SpeedInner(1f, 0.95f, 0.6f) - 0.6f) < eps
                         && SpeedLines.SpeedInner(0.5f, 0.95f, 0.6f) < 0.95f && SpeedLines.SpeedInner(0.5f, 0.95f, 0.6f) > 0.6f;
            bool shape = true; int differ = 0;
            const int n = 64;
            for (int i = 0; i < n && shape; i++)
            {
                SpeedLines.SpeedLineShape(i, n, 7, 0.6f, 0.18f, 0.8f, 0.35f, out float a1, out float t1, out float w1, out float al1);
                SpeedLines.SpeedLineShape(i, n, 7, 0.6f, 0.18f, 0.8f, 0.35f, out float a2, out float t2, out _, out _);
                SpeedLines.SpeedLineShape(i, n, 8, 0.6f, 0.18f, 0.8f, 0.35f, out float a3, out float t3, out _, out _);
                float slot = Mathf.PI * 2f / n;
                float even = (i + 0.5f) * slot;
                shape = Mathf.Abs(a1 - a2) < eps && Mathf.Abs(t1 - t2) < eps
                        && Mathf.Abs(a1 - even) <= slot * 0.41f
                        && t1 >= 0.6f - eps && t1 <= 0.78f + eps
                        && w1 >= 0.35f - eps && w1 <= 1f + eps && al1 >= 0.45f - eps && al1 <= 1f + eps;
                if (Mathf.Abs(a1 - a3) > eps || Mathf.Abs(t1 - t3) > eps) differ++;
            }
            shape &= differ > n / 2;
            var corner = SpeedLines.SpeedLinePoint(Mathf.PI * 0.25f, 1.5f, 960f, 540f);
            bool point = corner.x > 960f && corner.y > 540f
                         && Mathf.Abs(SpeedLines.SpeedLinePoint(0f, 1f, 960f, 540f).x - 960f) < 0.01f;

            bool rules = burst && gather && inner && shape && point;
            string rtxt = $"burst={burst} gather={gather} inner={inner} shape={shape}(differ={differ}) point={point}";
            if (!L.SpeedLinesEnabled) { results.Add($"UI_SPEEDLINES off in profile {rtxt} {(rules ? "PASS" : "FAIL")}"); yield break; }

            if (SpeedLines.Instance == null) new GameObject("SpeedLines").AddComponent<SpeedLines>();
            yield return null;
            var fx = SpeedLines.Instance;
            if (fx == null) { results.Add($"UI_SPEEDLINES no overlay {rtxt} FAIL"); yield break; }

            bool drawn = false, faded = false, held = false, gath = false, hooks = true;
            string ltxt = "", htxt = "hooks not judged";
            GameObject stand = null;
            try
            {
                fx.ResetForTest();
                int b0 = fx.Bursts;
                fx.Burst(1f, 0.3f);
                yield return new WaitForSecondsRealtime(Mathf.Max(0.08f, L.SpeedBurstIn + 0.03f));
                yield return null;
                Canvas.ForceUpdateCanvases();
                bool tiny = Screen.width < 16 || Screen.height < 16;   // no real screen: the mesh is not judged
                drawn = fx.Bursts == b0 + 1 && fx.StrengthNow > 0.5f && (tiny || (fx.LinesNow == Mathf.Clamp(L.SpeedLineCount, 0, 256) && fx.LinesNow > 0));
                ltxt = $"strength={fx.StrengthNow:F2} lines={fx.LinesNow}";
                int b1 = fx.Bursts;
                fx.Burst(0.2f, 0.3f);
                held = fx.Bursts == b1;
                yield return new WaitForSecondsRealtime(L.SpeedBurstIn + L.SpeedBurstHold + 0.3f + 0.25f);
                yield return null;
                Canvas.ForceUpdateCanvases();
                faded = fx.StrengthNow < eps && fx.LinesNow == 0;

                fx.GatherForTest = 1f;
                yield return null; yield return null;
                float want = L.SpeedOnUltGather ? Mathf.Clamp01(L.SpeedGatherMax) : 0f;
                Canvas.ForceUpdateCanvases();
                gath = Mathf.Abs(fx.StrengthNow - want) < 0.02f && (want <= 0f || tiny || fx.LinesNow > 0);
                ltxt += $" gather={fx.StrengthNow:F2}/{want:F2}";
                fx.GatherForTest = null;
                yield return null; yield return null;

                // hooks: a stand-in creature
                if (L.SpeedOnCritKill)
                {
                    fx.ResetForTest();
                    stand = new GameObject("SpeedTestFoe");
                    stand.SetActive(false);
                    var c = stand.AddComponent<Combatant>();
                    c.IsPlayer = false;
                    int h0 = fx.Bursts;
                    SpeedLines.DamageHookForTest(c, false, true);
                    bool plain = fx.Bursts == h0;
                    SpeedLines.DamageHookForTest(c, true, false);
                    bool noKill = fx.Bursts == h0;
                    SpeedLines.DamageHookForTest(c, true, true);
                    bool critKill = fx.Bursts == h0 + 1;
                    hooks = plain && noKill && critKill;
                    htxt = $"plain={plain} critNoKill={noKill} critKill={critKill}";
                }
            }
            finally
            {
                fx.ResetForTest();
                if (stand != null) Object.Destroy(stand);
            }

            bool ok = rules && drawn && held && faded && gath && hooks;
            results.Add($"UI_SPEEDLINES {rtxt} drawn={drawn} held={held} faded={faded} gather={gath} {ltxt} {htxt} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
