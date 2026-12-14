using UnityEngine;
using Morion.Combat;
using Morion.Data;
using Morion.Systems;

namespace Morion
{
    // FX_SHOTHISS: rain meets her fire in the air. In the rain a fireball, or an arrow of her multi-shot that caught
    // fire (SkillCaster.FireArrow), hisses little puffs of steam behind it as it flies, more often the wetter it is,
    // so the shot reads as fire fighting the rain. Other shots, and dry weather, leave nothing. Presentation only:
    // the shot's damage and flight are unchanged. Numbers: HitFeelData.ShotHiss*.
    public partial class SkillCaster
    {
        internal static float? ShotHissWetForTest;   // self-tests: pretend the rain is this wet (0..1)
        public static int ShotHisses { get; private set; }

        // ---- pure rules ---------------------------------------------------------------------------------------
        // Time between puffs at wetness `wet`: 0 (no hiss) below `minWet`, else from twice `every` down to `every`.
        public static float ShotHissGap(float every, float wet, float minWet)
        {
            if (every <= 0f || wet <= 0f || wet < minWet) return 0f;
            float k = minWet >= 1f ? 1f : Mathf.Clamp01((wet - minWet) / (1f - minWet));
            return every / Mathf.Lerp(0.5f, 1f, k);
        }

        // Is this a shot that carries fire? The fireball (Projectile kind) or an arrow that caught fire.
        public static bool ShotHissFire(bool projectileKind, bool caughtFire) => projectileKind || caughtFire;

        // One step of a shot's hiss: counts the timer up and leaves a puff behind the shot each gap. Returns puffs left.
        internal static int ShotHissStep(ref float timer, Vector3 pos, Vector3 vel, bool fire, float wet, float dt, HitFeelData D)
        {
            if (D == null || !D.ShotHissEnabled || !fire) { timer = 0f; return 0; }
            float gap = ShotHissGap(D.ShotHissEvery, wet, D.ShotHissMinWet);
            if (gap <= 0f) { timer = 0f; return 0; }
            timer += Mathf.Max(0f, dt);
            int made = 0;
            Vector3 back = vel.sqrMagnitude > 1e-6f ? -vel.normalized : Vector3.zero;
            while (timer >= gap && made < 8)
            {
                timer -= gap;
                Steam.Puff(pos + back * Mathf.Max(0f, D.ShotHissBack) * (1f + made * 0.5f), Mathf.Max(1, D.ShotHissPuffs), D, Mathf.Max(0f, D.ShotHissSpread));
                made++;
            }
            ShotHisses += made;
            return made;
        }

        static float ShotHissWetNow => ShotHissWetForTest ?? (WeatherSystem.Instance != null ? WeatherSystem.Instance.Wet : 0f);

        partial void ShotHiss(Proj p)
        {
            if (p == null || p.T == null) return;
            try
            {
                bool fire = ShotHissFire(p.Skill != null && p.Skill.Kind == SkillKind.Projectile, p.Fire);
                ShotHissStep(ref p.Hiss, p.T.position, p.Vel, fire, ShotHissWetNow, Time.deltaTime, MonsterAI.Feel);
            }
            catch (System.Exception e) { Debug.LogException(e); }   // a look must never stop the shot
        }
    }
}
