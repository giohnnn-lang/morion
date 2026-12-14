using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    // WEAPON_RAINFLICK: in real rain her blade is wet, so each sweep slash flings a thin spray of droplets off the
    // later part of the arc's edge, thrown along the swing and a little outward, then falling. Wetter rain throws
    // more, the finishing swing more again. A hot iron blade steams in the rain instead (PlayerController.RainQuench),
    // so the spray thins as it heats and stops once it is hot. Droplets ride HitMatter's heavy bits (gravity,
    // unscaled time). Presentation only. Numbers: LookProfile.RainFlick*.
    public static partial class WeaponSlash
    {
        internal static float? RainFlickWetForTest;   // self-tests: pretend the rain is this wet (0..1)
        public static int RainFlickSwings { get; private set; }
        public static int RainFlickLastCount { get; private set; }

        // Rules. How many droplets: none below `wetFrom`, then from half to all of `count` as the rain gets wetter,
        // more on the finisher; a blade at `heatOff` or hotter throws none, and the spray thins toward it.
        public static int RainFlickCount(float wet, float wetFrom, int count, float heat, float heatOff, bool finisher, float finisherMul)
        {
            if (count <= 0 || wet < wetFrom) return 0;
            float k = wetFrom >= 1f ? 1f : Mathf.Clamp01((wet - wetFrom) / (1f - wetFrom));
            float n = count * Mathf.Lerp(0.5f, 1f, k);
            if (finisher) n *= Mathf.Max(1f, finisherMul);
            if (heatOff > 0f)
            {
                float h = Mathf.Clamp01(heat);
                if (h >= heatOff) return 0;
                n *= 1f - h / heatOff;
            }
            return n <= 0f ? 0 : Mathf.Max(1, Mathf.RoundToInt(n));
        }

        // Where along the arc (0..1) droplet i of n leaves: spread evenly over the part from `from` to the end.
        public static float RainFlickAlong(int i, int n, float from)
        {
            float f = Mathf.Clamp01(from);
            float t = n <= 1 ? 0.5f : (float)i / (n - 1);
            return f + (1f - f) * t;
        }

        static float ArcAngle(float k, float sweep, float dir) => (-sweep * 0.5f + sweep * k) * dir * Mathf.Deg2Rad;

        // The arc's edge point at k (local to the slash, XZ plane) and the way the blade is moving there.
        public static Vector3 RainFlickLocal(float k, float sweep, float dir, float outer)
        {
            float a = ArcAngle(k, sweep, dir);
            return new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * outer;
        }
        public static Vector3 RainFlickTangent(float k, float sweep, float dir)
        {
            float a = ArcAngle(k, sweep, dir);
            return new Vector3(Mathf.Cos(a), 0f, -Mathf.Sin(a)) * (dir < 0f ? -1f : 1f);
        }

        public static float RainFlickWetNow => RainFlickWetForTest ?? (WeatherSystem.Instance != null ? WeatherSystem.Instance.Wet : 0f);

        // Fling the spray off the arc just built under `root`.
        internal static void RainFlick(LookProfile L, Transform root, float outer, float sweep, float dir, bool finisher, float heat)
        {
            RainFlickLastCount = 0;
            if (L == null || !L.RainFlickEnabled || root == null) return;
            int n = RainFlickCount(RainFlickWetNow, L.RainFlickWetFrom, L.RainFlickCount, heat, L.RainFlickHeatOff, finisher, L.RainFlickFinisherMul);
            var hm = HitMatter.Instance;
            if (n <= 0 || hm == null) return;
            var pos = new Vector3[n];
            var vel = new Vector3[n];
            float outShare = Mathf.Clamp01(L.RainFlickOut), up = Mathf.Clamp01(L.RainFlickUp);
            float speed = Mathf.Max(0f, L.RainFlickSpeed);
            for (int i = 0; i < n; i++)
            {
                float k = RainFlickAlong(i, n, L.RainFlickFrom);
                Vector3 local = RainFlickLocal(k, sweep, dir, outer);
                Vector3 tan = root.TransformDirection(RainFlickTangent(k, sweep, dir)).normalized;
                Vector3 outward = root.TransformDirection(local).normalized;
                Vector3 d = (tan * (1f - outShare) + outward * outShare).normalized;
                d = (d * (1f - up) + Vector3.up * up + Random.insideUnitSphere * 0.12f).normalized;
                pos[i] = root.TransformPoint(local);
                vel[i] = d * speed * Random.Range(0.75f, 1.2f);
            }
            if (hm.RainFlickEmit(pos, vel, L)) { RainFlickSwings++; RainFlickLastCount = n; }
        }
    }
}
