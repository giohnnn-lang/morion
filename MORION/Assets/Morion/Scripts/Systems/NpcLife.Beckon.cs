using UnityEngine;
using Morion.Data;

namespace Morion.Systems
{
    // NPC_BECKON: a villager with something for the heroine (a quest to give or to hand in, or a shop) notices her
    // when she is within NpcBeckonRange but not yet close enough to greet: it turns to her and every NpcBeckonGap
    // seconds gives an eager hop with a quick lean toward her, as if to say "over here!". Once she comes close, the
    // usual greeting takes over. Numbers: LookProfile.NpcBeckon*.
    public partial class NpcLife
    {
        public partial class Npc
        {
            public float BeckonW, BeckonWait, BeckonT = -1f, BeckonPitch;
            public bool? OfferForTest;   // self-tests: pretend it has (or hasn't) something for her
        }

        public int Beckons { get; private set; }

        // ---- pure rules ----
        public static bool BeckonOn(bool enabled, bool offer, float dist, float faceRange, float beckonRange)
            => enabled && offer && dist > faceRange && dist <= beckonRange;
        // The lean of one beckon at share u: quick in, eased out; 0 at both ends, never past 1.
        public static float BeckonLean(float u) => u <= 0f || u >= 1f ? 0f : Mathf.Sin(Mathf.Sqrt(u) * Mathf.PI);

        // Has this villager something for her: a quest to give or hand in, or a shop?
        static bool HasOffer(Npc n)
        {
            if (n.OfferForTest.HasValue) return n.OfferForTest.Value;
            if (n.Owner is Shopkeeper) return true;
            if (n.Owner is QuestGiver q && q.Quest != null) { string s = q.QuestState; return s == "NotAccepted" || s == "Ready"; }
            return false;
        }

        partial void StepBeckon(Npc n, LookProfile L, float dt, Vector3? her, bool near, ref float want)
        {
            n.BeckonPitch = 0f;
            bool on = false;
            if (L.NpcBeckonEnabled && her.HasValue && !near && !DozingOff(n))   // nodding off: no beckoning (NpcLife.Doze)
            {
                Vector3 d = her.Value - n.Root.position; d.y = 0f;
                on = BeckonOn(true, HasOffer(n), d.magnitude, L.NpcFaceRange, L.NpcBeckonRange);
            }
            n.BeckonW = Mathf.MoveTowards(n.BeckonW, on ? 1f : 0f, Mathf.Max(0.05f, L.NpcBeckonRate) * dt);
            if (n.BeckonW <= 0f) { n.BeckonWait = 0.3f; n.BeckonT = -1f; return; }
            float w = Mathf.SmoothStep(0f, 1f, n.BeckonW);
            if (her.HasValue && !near) want = Mathf.Lerp(want, FaceYaw(n.Root, her.Value, L.NpcMaxTurn), w);
            if (on && n.BeckonW >= 0.99f)
            {
                n.BeckonWait -= dt;
                if (n.BeckonWait <= 0f)
                {
                    n.BeckonWait = Mathf.Max(0.3f, L.NpcBeckonGap);
                    n.BeckonT = 0f; Beckons++;
                    Kick(n, L.NpcGreetBounce * Mathf.Max(0f, L.NpcBeckonHop));
                }
            }
            if (n.BeckonT >= 0f)
            {
                n.BeckonT += dt;
                float len = Mathf.Max(0.1f, L.NpcBeckonSeconds);
                if (n.BeckonT >= len) n.BeckonT = -1f;
                else n.BeckonPitch = L.NpcBeckonLeanDeg * BeckonLean(n.BeckonT / len) * w;
            }
        }
    }
}
