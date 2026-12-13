using UnityEngine;
using Morion.Combat;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    // WEAPON_ECHO: the finisher (3rd swing) of some weapons strikes a second time where it landed, a beat later: a
    // ring and sparks in the weapon's slash colour, and a share of the finisher's damage on every creature inside.
    // The practice sword has none; the longsword a small cold echo, the moonlit blade a wider pale one, the star staff
    // the widest golden one. Numbers: WeaponSlashStyle.FinisherEcho* and LookProfile.Echo*.
    public partial class PlayerController
    {
        public int EchoesDone { get; private set; }
        public int LastEchoHits { get; private set; }
        public float LastEchoShare { get; private set; }
        public float LastEchoRadius { get; private set; }

        // Share of the finisher's damage the weapon echoes (0 = no echo), and the echo's radius.
        public static float EchoShare(LookProfile L, string weaponId, out float radius)
        {
            radius = 0f;
            if (L == null || !L.EchoEnabled || string.IsNullOrEmpty(weaponId)) return 0f;
            var s = WeaponSlash.Find(L, weaponId);
            if (s == null || s.FinisherEcho <= 0f) return 0f;
            radius = Mathf.Max(0.2f, L.EchoRadius * Mathf.Max(0.1f, s.FinisherEchoSize));
            return Mathf.Clamp(s.FinisherEcho, 0f, 2f);
        }

        // Called right after the finisher's own hit (Strike, swing 2).
        void FinisherEcho(Vector3 center, float raw, bool crit)
        {
            var L = Morion.UiSkin.Look;
            var w = WeaponSlash.WeaponOf(transform);
            float share = EchoShare(L, w != null && w.Data != null ? w.Data.Id : null, out float radius);
            if (share <= 0f) return;
            var s = WeaponSlash.Find(L, w.Data.Id);
            StartCoroutine(EchoLater(center, raw, share, crit, radius, s != null ? s.Color : Color.white, Mathf.Max(0f, L.EchoDelay)));
        }

        System.Collections.IEnumerator EchoLater(Vector3 center, float raw, float share, bool crit, float radius, Color color, float delay)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);
            if (_body != null && _body.IsDead) yield break;
            Echo(center, raw, share, crit, radius, color);
        }

        // The echo itself: look, then damage on every creature inside the radius. Returns creatures hit.
        int Echo(Vector3 center, float raw, float share, bool crit, float radius, Color color)
        {
            float dmg = raw * share;
            var L = Morion.UiSkin.Look;
            Vector3 ground = center; ground.y = transform.position.y;
            try
            {
                CombatFx.Ring(ground, color * Mathf.Max(0f, L.EchoRingBright), radius);
                var hf = HitFeedback.Instance;
                if (hf != null && L.EchoSparks > 0) hf.Burst(center + Vector3.up * 0.6f, L.EchoSparks, color);
                if (L.EchoLight > 0f) CombatFx.ImpactLight(center + Vector3.up * 0.6f, color, L.EchoLight);
            }
            catch (System.Exception e) { Debug.LogException(e); }   // a look must never stop the hit
            int hits = 0;
            var seen = new System.Collections.Generic.HashSet<Combatant>();
            foreach (var col in Physics.OverlapSphere(center, radius))
            {
                var c = col.GetComponentInParent<Combatant>();
                if (c == null || c.IsPlayer || c.IsDead || !seen.Add(c)) continue;
                if (c.TryEvade()) continue;
                float dealt = c.TakeDamage(dmg, col.transform.position - transform.position, Mathf.Max(0f, L.EchoKnockback), crit);
                GetComponent<GameLoop>()?.SpawnDamageNumber(col.transform.position + Vector3.up * 1.6f, Mathf.RoundToInt(dealt).ToString());
                hits++;
            }
            EchoesDone++; LastEchoHits = hits; LastEchoShare = share; LastEchoRadius = radius;
            return hits;
        }

        // Self-test: the echo now, without the finisher or the delay.
        internal int EchoForTest(Vector3 center, float raw, float share, float radius) => Echo(center, raw, share, false, radius, Color.white);
    }
}
