using UnityEngine;
using Morion.Combat;
using Morion.Data;

namespace Morion.Player
{
    // COMBAT_PARRY: pressing L raises her blade for a short window. A creature's bite that lands inside it is turned
    // aside (MonsterAI.Parry): she takes nothing, steel rings with a burst of sparks, a short freeze and "팅!", and the
    // creature reels back off balance. A good parry gives the button straight back, so a calm player can turn bite
    // after bite; a press that catches nothing waits out the cooldown. Numbers: HeroineMotionProfile.Parry*.
    public partial class PlayerController
    {
        float _parryUntil = -99f, _parryCd;
        public bool ParryActive => ParryHoldForTest || Time.time < _parryUntil;
        public int ParryPresses { get; private set; }
        public int Parries { get; private set; }
        public float ParryCooldownLeft => _parryCd;
        public float ParryReadyShare => ParryReadyAt(_parryCd, MP.ParryCooldown);   // UI ParryGauge: 1 = ready
        public static float ParryReadyAt(float cooldownLeft, float cooldown) => cooldown > 0f ? 1f - Mathf.Clamp01(cooldownLeft / cooldown) : 1f;
        internal bool ParryHoldForTest;

        // Rule: whether a press opens the window now.
        public static bool ParryOpens(bool enabled, float cooldownLeft, bool dead) => enabled && !dead && cooldownLeft <= 0f;

        partial void StepParry(float dt, bool pressed)
        {
            var P = MP;
            if (_parryCd > 0f) _parryCd -= dt;
            pressed = ParryBufferStep(P, pressed);   // PlayerController.ParryBuffer: a press just before it is ready still counts
            if (!pressed || !ParryOpens(P.ParryEnabled, _parryCd, _body != null && _body.IsDead)) return;
            OpenParry(P);
        }

        partial void ShieldParry(HeroineMotionProfile P, ref float window);
        partial void GuardianWardStart(HeroineMotionProfile P, bool just);   // PlayerController.GuardianWard
        partial void PlankSplinter(HeroineMotionProfile P, Vector3 biter);   // PlayerController.PlankSplinter

        void OpenParry(HeroineMotionProfile P)
        {
            float window = Mathf.Max(0.02f, P.ParryWindow);
            ShieldParry(P, ref window);   // PlayerController.ShieldParry: a shield on her arm opens it a little wider
            _parryUntil = Time.time + window;
            LastParryWindow = window;
            _parryOpenedAt = Time.time;   // PlayerController.JustParry: a catch right at the raise is a just parry
            _parryCd = Mathf.Max(0f, P.ParryCooldown);
            ParryPresses++;
            try
            {
                var hf = HitFeedback.Instance;
                if (hf != null && P.ParryRaiseSparks > 0) hf.Burst(BladeTip(), P.ParryRaiseSparks, P.ParryColor);
                if (P.ParryGlintEnabled) GetComponent<EquipLook>()?.ParryGlint(P.ParryColor);   // EquipLook.ParryGlint: the shine runs up the blade
            }
            catch (System.Exception e) { Debug.LogException(e); }
        }

        // MonsterAI.Parry: a bite was turned aside by her blade.
        internal void ParryLanded(Vector3 biter)
        {
            var P = MP;
            Parries++;
            int chain = ParryChainStep(P);   // PlayerController.ParryChain
            float k = ParryChainScale(chain, P.ParryChainGrow, P.ParryChainMax);
            ParryGain(P, chain);   // PlayerController.ParryGain: the ultimate gauge fills a little
            bool just = JustParryNote(P);   // PlayerController.JustParry: caught right at the raise
            GuardianWardStart(P, just);   // PlayerController.GuardianWard: the guardian shield's crest wards her for a moment
            PlankSplinter(P, biter);      // PlayerController.PlankSplinter: the wooden shield's planks splinter into the biter
            _parryUntil = -99f;
            _parryCd = Mathf.Min(_parryCd, Mathf.Max(0f, P.ParryCooldown * (1f - Mathf.Clamp01(P.ParryRefund))));
            try
            {
                Vector3 mid = Vector3.Lerp(BladeTip(), biter + Vector3.up * 0.6f, 0.4f);
                var hf = HitFeedback.Instance;
                if (hf != null)
                {
                    if (P.ParrySparks > 0) hf.Burst(mid, Mathf.RoundToInt(P.ParrySparks * k), P.ParryColor);
                    if (P.ParryStop > 0f) hf.HitStop(P.ParryStop);
                    if (P.ParryShake > 0f) hf.ShakeCamera(P.ParryShake);
                }
                if (P.ParryRing > 0f) CombatFx.Ring(transform.position, P.ParryColor, P.ParryRing * k);
                if (just) JustParryFx(P, mid);
                string word = LastParryWord = ParryChainText(just && !string.IsNullOrEmpty(P.JustParryText) ? P.JustParryText : P.ParryText, chain, P.ParryChainFrom, P.ParryChainFormat);
                if (!string.IsNullOrEmpty(word)) DamageNumber.Show(mid + Vector3.up * 0.5f, word, DamageNumber.NumberKind.Guard);
                Vector3 to = biter - transform.position; to.y = 0f;
                if (to.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(to.normalized, Vector3.up);   // she turns square to what she caught
                StartParrySkid(P);   // PlayerController.ParrySkid: the blow pushes her back a step
            }
            catch (System.Exception e) { Debug.LogException(e); }   // a look must never stop play
        }

        internal void ParryPressForTest() => StepParry(0f, true);
        internal void ParryResetForTest() { ParryHoldForTest = false; _parryUntil = -99f; _parryOpenedAt = -99f; _parryCd = 0f; _parryBufUntil = -99f; ParrySkidStopForTest(); }
    }
}
