using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // KNOCK_BUMP: a creature sliding from a hard knockback that runs into another creature passes the blow on. The
    // one it hits takes a share of the slider's last damage and is shoved along the slide, and the slider loses
    // most of its speed, with sparks at the contact and a small shake. It can chain down a line of creatures, but
    // never straight back to the one that bumped it, and each creature bumps any other only once per slide. Only
    // creatures (never her). Off in the automated runs (exact-damage tests), a test turns it on.
    // Numbers: HitFeelData.Bump*.
    public partial class Combatant
    {
        internal static bool BumpLiveForTest;
        internal static bool BumpLive => MonsterAI.AutoRuns || BumpLiveForTest;
        public static int Bumps { get; private set; }

        Combatant _bumpSource;
        readonly System.Collections.Generic.List<Combatant> _bumpedThisSlide = new();
        bool _sliding;

        public int BumpsMade { get; private set; }

        // ---- pure rules ----
        public static bool BumpReady(HitFeelData F, float speed, bool live) => F != null && F.BumpEnabled && live && speed >= Mathf.Max(0.1f, F.BumpMinSpeed);
        public static float BumpDamage(HitFeelData F, float lastDamage) => F == null ? 0f : Mathf.Max(1f, Mathf.Max(0f, lastDamage) * Mathf.Max(0f, F.BumpDamageShare));
        public static float BumpKnock(HitFeelData F, float speed) => F == null ? 0f : Mathf.Max(0f, speed) * Mathf.Max(0f, F.BumpKnockShare);

        // From Update, each frame of a knockback slide (after the move).
        partial void KnockBump(float speed)
        {
            if (!_sliding) { _sliding = true; _bumpedThisSlide.Clear(); }
            if (IsPlayer || IsDead) return;
            var F = Feel;
            if (!BumpReady(F, speed, BumpLive)) return;
            Vector3 me = transform.position;
            Vector3 dir = _knockVelocity; dir.y = 0f;
            if (dir.sqrMagnitude < 1e-4f) return;
            dir.Normalize();
            foreach (var col in Physics.OverlapSphere(me + Vector3.up * 0.5f, Mathf.Max(0.1f, F.BumpRadius)))
            {
                var o = col.GetComponentInParent<Combatant>();
                if (o == null || o == this || o.IsPlayer || o.IsDead || o == _bumpSource || _bumpedThisSlide.Contains(o)) continue;
                Vector3 to = o.transform.position - me; to.y = 0f;
                if (to.sqrMagnitude > 1e-4f && Vector3.Dot(to.normalized, dir) < 0.2f) continue;   // only what lies ahead of the slide
                _bumpedThisSlide.Add(o);
                o._bumpSource = this;
                o._sliding = false;   // a fresh slide for it
                float dealt = o.TakeDamage(BumpDamage(F, LastDamage), dir, BumpKnock(F, speed), false);
                _knockVelocity *= Mathf.Clamp01(F.BumpSelfKeep);
                Bumps++; BumpsMade++;
                try
                {
                    var hf = HitFeedback.Instance;
                    Vector3 at = Vector3.Lerp(me, o.transform.position, 0.5f) + Vector3.up * 0.5f;
                    if (hf != null && F.BumpSparks > 0) hf.Burst(at, F.BumpSparks, F.BumpColor);
                    if (hf != null && F.BumpShake > 0f) hf.ShakeCamera(F.BumpShake);
                    if (dealt > 0f) DamageNumber.Spawn(o.transform.position + Vector3.up * 1.6f, Mathf.RoundToInt(dealt).ToString());
                }
                catch (System.Exception e) { Debug.LogException(e); }   // a look must never stop the hit
                break;   // one bump per frame; the slower slide may bump again next frame
            }
        }

        // When the slide stops, the memory of who bumped whom ends with it.
        partial void KnockSlideEnded() { _sliding = false; _bumpedThisSlide.Clear(); _bumpSource = null; }
    }
}
