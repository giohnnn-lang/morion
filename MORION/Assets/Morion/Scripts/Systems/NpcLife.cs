using System.Collections.Generic;
using UnityEngine;
using Morion.Data;

namespace Morion.Systems
{
    // Makes the villagers feel present: the quest giver and the shopkeeper turn (within a limit) to face the
    // heroine when she comes near and look back where they stood after she leaves, breathe with a slight rise
    // and fall, give a little squash-and-stretch bounce to greet her, and a bigger double bounce when she hands
    // in a quest (QuestGiver.Noted). Works on each NPC's visual child from outside, so the NPC scripts are
    // unchanged; the turn pivots on the NPC's own position. Tunables: LookProfile.Npc*.
    public partial class NpcLife : MonoBehaviour
    {
        public static NpcLife Instance { get; private set; }

        public partial class Npc
        {
            public MonoBehaviour Owner;
            public Transform Root, Visual;
            public Vector3 BasePos, BaseScale;
            public Quaternion BaseRot;
            public float Yaw, AwayFor = 999f, LastGreet = -999f, Bounce, BounceVel, Phase, CheerSecond = -1f;
            public bool Near;
        }

        readonly List<Npc> _npcs = new();
        Transform _player;
        float _rescan;

        // read-outs for the self-test
        public IReadOnlyList<Npc> Npcs => _npcs;
        public int Greets { get; private set; }
        public int Cheers { get; private set; }
        internal Vector3? TargetForTest;

        static LookProfile Look => Morion.UiSkin.Look;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance == null) new GameObject("NpcLife").AddComponent<NpcLife>();
            else Instance.ClearForScene();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        void OnEnable() { QuestGiver.Noted += OnQuestNoted; EnableWatch(); EnableThunder(); EnableChest(); }
        void OnDisable() { QuestGiver.Noted -= OnQuestNoted; DisableWatch(); DisableThunder(); DisableChest(); }
        void OnDestroy() { if (Instance == this) Instance = null; }

        void ClearForScene() { _npcs.Clear(); _player = null; _rescan = 0f; ClearLevelWorld(); }

        void OnQuestNoted(QuestGiver g, QuestGiver.QuestNote note)
        {
            if (note != QuestGiver.QuestNote.Completed && note != QuestGiver.QuestNote.Accepted) return;
            foreach (var n in _npcs)
                if (n.Owner == g)
                {
                    if (note == QuestGiver.QuestNote.Completed) Cheer(n); else Kick(n, Look.NpcGreetBounce);
                }
        }

        static Transform VisualOf(MonoBehaviour owner)
        {
            Transform t = null;
            if (owner is QuestGiver) t = owner.transform.Find("Visual");
            else if (owner is Shopkeeper) t = owner.transform.Find("PopoHD");
            if (t != null) return t;
            // otherwise the first child that holds a renderer
            foreach (Transform c in owner.transform) if (c.GetComponentInChildren<Renderer>() != null) return c;
            return null;
        }

        void Rescan()
        {
            var found = new List<MonoBehaviour>();
            found.AddRange(FindObjectsByType<QuestGiver>(FindObjectsSortMode.None));
            found.AddRange(FindObjectsByType<Shopkeeper>(FindObjectsSortMode.None));
            foreach (var o in found)
            {
                bool known = false;
                foreach (var n in _npcs) if (n.Owner == o) { known = true; break; }
                if (known) continue;
                var v = VisualOf(o);
                if (v == null) continue;
                _npcs.Add(new Npc { Owner = o, Root = o.transform, Visual = v, BasePos = v.localPosition, BaseRot = v.localRotation, BaseScale = v.localScale, Phase = Random.value * 10f });
            }
            _npcs.RemoveAll(n => n.Owner == null || n.Visual == null);
        }

        // Pure: the yaw offset (deg, from the NPC's own facing) that looks at `target`, within the limit.
        public static float FaceYaw(Transform root, Vector3 target, float maxTurn)
        {
            Vector3 d = target - root.position; d.y = 0f;
            if (d.sqrMagnitude < 0.01f) return 0f;
            Vector3 fwd = root.forward; fwd.y = 0f;
            if (fwd.sqrMagnitude < 1e-4f) return 0f;
            float a = Vector3.SignedAngle(fwd, d, Vector3.up);
            return Mathf.Clamp(a, -Mathf.Abs(maxTurn), Mathf.Abs(maxTurn));
        }

        // an upward kick sized so the first stretch peaks at roughly `amount` with the profile spring
        void Kick(Npc n, float amount) { n.BounceVel += amount * Mathf.Sqrt(Mathf.Max(1f, Look.NpcBounceSpring)) * 1.45f; }
        void Cheer(Npc n) { Cheers++; Kick(n, Look.NpcCheerBounce); n.CheerSecond = 0.28f; }

        void Update()
        {
            var L = Look;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            _rescan -= Time.unscaledDeltaTime;
            if (_rescan <= 0f)
            {
                _rescan = 2f;
                Rescan();
                if (_player == null) { var pc = FindAnyObjectByType<Morion.Player.PlayerController>(); if (pc != null) _player = pc.transform; }
            }
            if (!L.NpcLifeEnabled) { foreach (var n in _npcs) Rest(n); return; }
            Vector3? target = TargetForTest ?? (_player != null ? _player.position : (Vector3?)null);
            StepLevelWorld(L, target);   // NpcLife.LevelCheer: she just levelled up? queue cheers in range
            StepChatWorld(L, dt);   // NpcLife.Chat: pair up villagers left alone near each other; break chats that no longer hold
            StepRainWorld(L);   // NpcLife.Rain: a soaking just ended? queue each villager's shake
            foreach (var n in _npcs)
            {
                if (n.Owner == null || n.Visual == null) continue;
                Step(n, L, dt, target);
            }
        }

        public void Step(Npc n, LookProfile L, float dt, Vector3? target)
        {
            bool near = target.HasValue && (target.Value - n.Root.position).sqrMagnitude <= L.NpcFaceRange * L.NpcFaceRange;
            StepLevelCheer(n, L, dt);   // NpcLife.LevelCheer: hop for joy at her level-up, then face her a while
            StepThunder(n, L, dt);   // NpcLife.Thunder: duck at a near rumble, then peek up at the sky
            StepRain(n, L, dt);   // NpcLife.Rain: hunch in the rain; shake the water off once it stops
            StepDoze(n, L, dt, near);   // NpcLife.Doze: night: nods off when left alone; startled awake when she comes near
            if (near && !n.Near && Time.time - n.LastGreet >= L.NpcGreetGap) { n.LastGreet = Time.time; Greets++; Kick(n, L.NpcGreetBounce); RaiseGreeted(n.Root.position, target.Value); }
            n.Near = near;
            n.AwayFor = near ? 0f : n.AwayFor + dt;

            float want = near ? FaceYaw(n.Root, target.Value, L.NpcMaxTurn) : (n.AwayFor >= L.NpcReturnDelay ? 0f : n.Yaw);
            float roll = 0f;
            StepChat(n, L, dt, near, ref want);   // NpcLife.Chat: face the partner and nod along, taking turns
            StepBeckon(n, L, dt, target, near, ref want);   // NpcLife.Beckon: something for her? turn to her and wave her over with hops
            StepChest(n, L, dt, near, ref want);   // NpcLife.Chest: a chest opens nearby: turn, tiptoe, lean in for a look
            StepWatch(n, L, dt, near, ref want);   // NpcLife.Watch: turn to a fight nearby; cheer a win; wince when she is hurt
            StepGlance(n, L, dt, !near && n.AwayFor >= L.NpcReturnDelay && !DozingOff(n) && !Watching(n) && n.ChestT < 0f && n.ChatWith == null && n.BeckonW <= 0f, ref want, ref roll);   // NpcLife.Glance: idle glances, weight shift
            n.Yaw = Mathf.Lerp(n.Yaw, want, 1f - Mathf.Exp(-Mathf.Max(0.1f, L.NpcTurnRate) * dt));

            // second hop of the celebration
            if (n.CheerSecond > 0f) { n.CheerSecond -= dt; if (n.CheerSecond <= 0f) Kick(n, L.NpcCheerBounce * 0.6f); }
            n.BounceVel += (-n.Bounce * L.NpcBounceSpring - n.BounceVel * L.NpcBounceDamping) * dt;
            n.Bounce = Mathf.Clamp(n.Bounce + n.BounceVel * dt, -0.3f, 0.3f);
            n.Phase += dt;
            float breath = Mathf.Sin(n.Phase * Mathf.PI * 2f * L.NpcBreathHz) * L.NpcBreathAmp;

            // turn about the NPC's own position (the visual may sit off-centre); keep whatever height its own
            // script gives it (the bob)
            var turn = Quaternion.Euler(0f, n.Yaw, 0f);
            Vector3 p = turn * n.BasePos;
            n.Visual.localPosition = new Vector3(p.x, n.Visual.localPosition.y, p.z);
            n.Visual.localRotation = turn * Quaternion.Euler(n.DozePitch + n.RainPitch + n.WatchPitch + n.ThunderPitch + n.ChestPitch + n.ChatPitch + n.BeckonPitch, 0f, roll + n.DozeRoll + n.RainRoll + n.ThunderRoll) * n.BaseRot;
            float sag = n.DozeSag + n.RainSag + n.WatchSag + n.ThunderSag + n.ChestSag;
            float y = 1f + breath + n.Bounce - sag, xz = 1f - breath * 0.5f - n.Bounce * 0.45f + sag * 0.5f;
            n.Visual.localScale = new Vector3(n.BaseScale.x * xz, n.BaseScale.y * y, n.BaseScale.z * xz);
        }

        void Rest(Npc n)
        {
            if (n.Visual == null) return;
            n.Yaw = 0f; n.Bounce = 0f; n.BounceVel = 0f;
            n.DozeW = 0f; n.DozeShakeT = -1f; n.DozePitch = 0f; n.DozeSag = 0f; n.DozeRoll = 0f;
            n.RainW = 0f; n.RainShakeT = n.RainShakeWait = -1f; n.RainPitch = 0f; n.RainSag = 0f; n.RainRoll = 0f;
            n.WatchLeft = n.WatchCheerIn = n.WinceT = -1f; n.WatchPitch = 0f; n.WatchSag = 0f;
            n.ThunderT = n.ThunderWait = -1f; n.ThunderPitch = 0f; n.ThunderSag = 0f; n.ThunderRoll = 0f;
            n.LevelCheerIn = -1f;
            n.ChestT = -1f; n.ChestPitch = 0f; n.ChestSag = 0f;
            ChatUnpair(n); n.ChatW = 0f; n.ChatPitch = 0f;
            n.BeckonW = 0f; n.BeckonT = -1f; n.BeckonPitch = 0f;
            n.Visual.localPosition = new Vector3(n.BasePos.x, n.Visual.localPosition.y, n.BasePos.z);
            n.Visual.localRotation = n.BaseRot;
            n.Visual.localScale = n.BaseScale;
        }

        partial void StepGlance(Npc n, LookProfile L, float dt, bool away, ref float want, ref float roll);
        partial void StepDoze(Npc n, LookProfile L, float dt, bool near);
        partial void StepRain(Npc n, LookProfile L, float dt);
        partial void StepRainWorld(LookProfile L);
        partial void StepWatch(Npc n, LookProfile L, float dt, bool near, ref float want);
        partial void EnableWatch();
        partial void DisableWatch();
        partial void StepThunder(Npc n, LookProfile L, float dt);
        partial void EnableThunder();
        partial void DisableThunder();
        partial void StepLevelWorld(LookProfile L, Vector3? her);
        partial void StepLevelCheer(Npc n, LookProfile L, float dt);
        partial void ClearLevelWorld();
        partial void StepChest(Npc n, LookProfile L, float dt, bool near, ref float want);
        partial void EnableChest();
        partial void DisableChest();
        partial void StepChatWorld(LookProfile L, float dt);
        partial void StepChat(Npc n, LookProfile L, float dt, bool near, ref float want);
        partial void StepBeckon(Npc n, LookProfile L, float dt, Vector3? her, bool near, ref float want);

        internal void RescanForTest() => Rescan();
        internal void CheerForTest(Npc n) => Cheer(n);
    }
}
