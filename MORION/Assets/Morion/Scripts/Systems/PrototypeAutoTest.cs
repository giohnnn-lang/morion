using UnityEngine;

namespace Morion
{
    // Headless smoke test: runs core loop logic without visible window.
    // Player build args: -batchmode -nographics -morionSelfTest
    public class PrototypeAutoTest : MonoBehaviour
    {
        void Start()
        {
            bool selfTest = false;
            foreach (var a in System.Environment.GetCommandLineArgs())
                if (a == "-morionSelfTest") selfTest = true;
            if (!selfTest) return;

            var results = new System.Collections.Generic.List<string>();
            var state = new Systems.GameState();
            var startStats = state.ComputeStats();
            // Level up check
            state.GainXP(Morion.Core.LevelCurve.XPToNext(1) + 5, out int lv);
            var afterStats = state.ComputeStats();
            results.Add($"LEVELUP lv={state.Level} gained={lv} atk {Mathf.RoundToInt(startStats.Attack)}->{Mathf.RoundToInt(afterStats.Attack)} {(lv >= 1 && afterStats.Attack > startStats.Attack ? "PASS" : "FAIL")}");
            // Save roundtrip
            bool saved = Morion.Core.SaveSystem.Save(state.ToSave(Vector3.zero));
            bool loaded = Morion.Core.SaveSystem.TryLoad(out var data);
            results.Add($"SAVE saved={saved} loaded={loaded} lvlMatch={(loaded && data.Level == state.Level)} {(saved && loaded && data.Level == state.Level ? "PASS" : "FAIL")}");
            foreach (var r in results) Debug.Log($"[MORION-SELFTEST] {r}");
            bool allPass = results.TrueForAll(r => r.EndsWith("PASS"));
            Debug.Log($"[MORION-SELFTEST] OVERALL {(allPass ? "PASS" : "FAIL")}");
            if (Application.isBatchMode) Application.Quit(allPass ? 0 : 1);
        }
    }
}
