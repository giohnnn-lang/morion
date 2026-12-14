using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Player;

namespace Morion.Systems
{
    // NPC_HUM: the villagers (NpcLife's quest giver and shopkeeper) hum to themselves when she isn't with them: every
    // so often each one hums a short tune, a few music notes floating up beside the head one after another (FX
    // HumNotes, the same notes she hums). Not while she is near them, not deep in the night, not in the rain, and only
    // near enough to the camera to be seen; a tune in progress stops the moment she comes over. Reads NpcLife,
    // DayNightCycle and WeatherSystem; changes none of them. Tunables: LookProfile.NpcHum*.
    public class NpcHum : MonoBehaviour
    {
        public static NpcHum Instance { get; private set; }

        public int Tunes { get; private set; }
        public int Notes { get; private set; }

        class State { public float Next = -1f, NoteIn; public int Left; }
        readonly Dictionary<NpcLife.Npc, State> _states = new();
        [System.NonSerialized] internal bool AllowAllForTest;   // self-tests: ignore night, rain and distance (not her being with them)

        static LookProfile Look => UiSkin.Look;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance == null) new GameObject("NpcHum").AddComponent<NpcHum>();
            else Instance._states.Clear();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        // ---- pure rules ----
        // Whether a villager may hum now.
        public static bool NpcHumAllowed(bool near, float night, float maxNight, float wet, float maxWet, float dist, float maxDist)
            => !near && night <= maxNight && wet <= maxWet && dist <= Mathf.Max(0f, maxDist);

        // How many notes a tune has for an even 0..1 number `r`: from `min` to `max`, each as likely.
        public static int NpcHumNoteCount(float r, int min, int max)
        {
            int lo = Mathf.Max(1, min), hi = Mathf.Max(lo, max);
            return Mathf.Clamp(lo + Mathf.FloorToInt(Mathf.Clamp01(r) * (hi - lo + 1)), lo, hi);
        }

        void Update()
        {
            var L = Look;
            var life = NpcLife.Instance;
            var notes = HumNotes.Instance;
            if (!L.NpcHumEnabled || life == null || notes == null) return;
            float dt = Time.deltaTime;
            float night = DayNightCycle.Instance != null ? AmbientMotes.NightWeight(DayNightCycle.Instance.Time01) : 0f;
            float wet = WeatherSystem.Instance != null ? WeatherSystem.Instance.Wet : 0f;
            var cam = UnityEngine.Camera.main;
            foreach (var n in life.Npcs)
            {
                if (n == null || n.Root == null) continue;
                if (!_states.TryGetValue(n, out var s)) { s = new State(); _states[n] = s; }
                if (s.Next < 0f) s.Next = Random.Range(0f, Mathf.Max(0.5f, L.NpcHumEveryMax));
                float dist = cam != null ? Vector3.Distance(cam.transform.position, n.Root.position) : 0f;
                bool alone = !n.Near && n.AwayFor >= L.NpcReturnDelay;   // she has left them and they have settled back
                bool ok = AllowAllForTest ? alone
                                          : NpcHumAllowed(!alone, night, L.NpcHumMaxNight, wet, L.NpcHumMaxWet, dist, L.NpcHumMaxDistance);
                if (!ok) { s.Left = 0; s.Next = Mathf.Max(s.Next, L.NpcHumEveryMin * 0.5f); continue; }
                if (s.Left > 0)
                {
                    s.NoteIn -= dt;
                    if (s.NoteIn <= 0f)
                    {
                        if (notes.Show(n.Root)) Notes++;
                        s.Left--;
                        s.NoteIn = Mathf.Max(0.1f, L.NpcHumNoteGap) * Random.Range(0.8f, 1.2f);
                        if (s.Left == 0) s.Next = Random.Range(Mathf.Max(0.5f, L.NpcHumEveryMin), Mathf.Max(L.NpcHumEveryMin, L.NpcHumEveryMax));
                    }
                    continue;
                }
                s.Next -= dt;
                if (s.Next <= 0f) { Begin(s, L); }
            }
        }

        void Begin(State s, LookProfile L)
        {
            s.Left = NpcHumNoteCount(Random.value, L.NpcHumNotesMin, L.NpcHumNotesMax);
            s.NoteIn = 0f;
            Tunes++;
        }

        internal bool StartTuneForTest(NpcLife.Npc n)
        {
            if (n == null) return false;
            if (!_states.TryGetValue(n, out var s)) { s = new State(); _states[n] = s; }
            Begin(s, Look);
            return true;
        }
        internal int LeftForTest(NpcLife.Npc n) => n != null && _states.TryGetValue(n, out var s) ? s.Left : 0;
        internal void ResetForTest() { AllowAllForTest = false; foreach (var s in _states.Values) { s.Left = 0; s.Next = -1f; } }
    }
}
