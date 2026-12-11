using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Morion.Systems
{
    public static class StepSurfaceTests
    {
        // SFX_SURFACE: stone and wood steps synthesize short and non-silent; names map to grounds by the profile's
        // word lists (StoneDark -> stone, Wood/Plank -> wood, Path/Ground -> soil, wood checked first); a plank
        // placed far below the world under a raycast reads as wood and a plain cube as soil; a stone step plays
        // its own clip. Prints what is under the heroine right now.
        [AddonSelfTest]
        static IEnumerator StepSurfaceTest(List<string> results)
        {
            Sfx.EnsureClips();
            var why = new List<string>();
            foreach (var n in new[] { "step_stone", "step_wood" })
                if (!(Sfx.Peak(n) > 0.05f && Sfx.Length(n) > 0.02f && Sfx.Length(n) <= 0.13f)) why.Add("clip " + n);

            var P = Sfx.Profile;
            if (!P.StepSurfacesEnabled) { results.Add("SFX_SURFACE off in profile PASS"); yield break; }
            void Is(string name, StepSurface want) { var got = StepSurfaces.Classify(name, P); if (got != want) why.Add($"{name}->{got}"); }
            Is("Floor StoneDark (Instance)", StepSurface.Stone);
            Is("Pedestal", StepSurface.Stone);
            Is("BridgePlank Wood", StepSurface.Wood);
            Is("Path Path", StepSurface.Soil);
            Is("Ground Ground", StepSurface.Soil);
            Is("Stone wood deck", StepSurface.Wood);
            Is("", StepSurface.Soil);

            // real raycasts against two throw-away colliders far below the world
            var plank = GameObject.CreatePrimitive(PrimitiveType.Cube);
            plank.name = "TestPlank"; plank.transform.position = new Vector3(0f, -500f, 0f); plank.transform.localScale = new Vector3(2f, 0.2f, 2f);
            var plain = GameObject.CreatePrimitive(PrimitiveType.Cube);
            plain.name = "TestBlock"; plain.transform.position = new Vector3(10f, -500f, 0f); plain.transform.localScale = new Vector3(2f, 0.2f, 2f);
            var mr = plain.GetComponent<Renderer>(); if (mr != null) mr.sharedMaterial = null;
            yield return new WaitForFixedUpdate();
            Physics.SyncTransforms();
            var onPlank = StepSurfaces.At(new Vector3(0f, -499.85f, 0f), null);
            var onPlain = StepSurfaces.At(new Vector3(10f, -499.85f, 0f), null);
            Object.Destroy(plank); Object.Destroy(plain);
            StepSurfaces.ClearCache();
            if (onPlank != StepSurface.Wood) why.Add("plank=" + onPlank);
            if (onPlain != StepSurface.Soil) why.Add("block=" + onPlain);

            float wait = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - wait < P.StepMinGap + 0.05f) yield return null;
            int s0 = Sfx.PlayCount("step_stone"), d0 = Sfx.PlayCount("step");
            Sfx.PlayStep(0, 2f, StepSurface.Stone);
            if (Sfx.PlayCount("step_stone") != s0 + 1 || Sfx.PlayCount("step") != d0) why.Add("stone step clip");

            string under = "no heroine";
            var hero = Object.FindAnyObjectByType<Morion.Player.PlayerController>();
            if (hero != null) under = StepSurfaces.At(hero.transform.position, hero.transform) + " (" + StepSurfaces.LastName + ")";
            bool ok = why.Count == 0;
            results.Add($"SFX_SURFACE {(ok ? "clips+names+raycast ok" : string.Join(",", why))} under heroine={under} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
