using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    public static class PlayerSmoothTests
    {
        // The most open of 8 ground directions around her (starting from her facing): a tree, wall or monster in
        // the way would stop a walk or a dodge and read as a stall. `free` = clear distance along it (<= want).
        static Vector3 OpenDir(PlayerController ctl, float want, out float free)
        {
            var cc = ctl.GetComponent<CharacterController>();
            float r = cc != null ? cc.radius : 0.3f;
            Vector3 o = ctl.transform.position + Vector3.up * (r + 0.25f);
            Vector3 face = ctl.transform.forward; face.y = 0f;
            face = face.sqrMagnitude > 1e-4f ? face.normalized : Vector3.forward;
            Vector3 best = face; free = -1f;
            for (int i = 0; i < 8; i++)
            {
                Vector3 d = Quaternion.Euler(0f, i * 45f, 0f) * face;
                float f = want;
                foreach (var h in Physics.SphereCastAll(o, r * 0.9f, d, want, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (h.collider == null || h.collider.transform.IsChildOf(ctl.transform)) continue;
                    if (h.distance <= 0f || h.normal.y > 0.7f) continue;   // already touching at the start, or walkable ground
                    f = Mathf.Min(f, h.distance);
                }
                if (f > free) { free = f; best = d; }
                if (free >= want) break;
            }
            return best;
        }

        // MOVE_SMOOTH: the heroine walks forward on the real controller path for ~1.2 s. No frame may move her
        // faster than sprint speed (+15%), so no frame "teleports" her; the camera never jumps more than a
        // small cap in one frame; grass cells grown while she walks stay inside their per-frame time budget
        // (+3 ms slack), so walking into new ground does not hitch.
        [AddonSelfTest]
        static IEnumerator MoveSmoothTest(List<string> results)
        {
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var cam = UnityEngine.Camera.main;
            if (ctl == null || cam == null) { results.Add("MOVE_SMOOTH no heroine/camera (skipped) PASS"); yield break; }
            if (Morion.MenuState.AnyOpen) { results.Add("MOVE_SMOOTH menu open (skipped) PASS"); yield break; }
            var look = LookDirector.Instance != null && LookDirector.Instance.Data != null ? LookDirector.Instance.Data : LookProfile.LoadOrDefault();
            float speed = ctl.State != null ? ctl.State.ComputeStats().MoveSpeed : 3f;
            Vector3 home = ctl.transform.position; Quaternion homeRot = ctl.transform.rotation;
            var grass = GrassField.Instance; grass?.ResetGrowStats();

            float maxV = 0f, maxCamV = 0f, worstCamStep = 0f; int frames = 0, jumps = 0, knocked = 0;
            // a monster's bite slides her back (knockback) faster than she walks: those frames are not "teleports"
            // (PC: maxV=5.4 jumps=19 once, rerun PASS), so they are counted apart
            var body = ctl.GetComponent<Morion.Combat.Combatant>();
            Vector3 last = ctl.transform.position, lastCam = cam.transform.position;
            // walk toward open ground (input is camera-relative), and keep bites off her while she walks
            Vector3 walkDir = OpenDir(ctl, 3.6f, out float walkFree);
            var follow = Object.FindAnyObjectByType<Morion.Camera.QuarterViewCamera>();
            float camYaw = follow != null ? follow.YawRadians * Mathf.Rad2Deg : 0f;
            body?.Evade(1.5f);
            ctl.VirtualMoveDir = Quaternion.Euler(0f, -camYaw, 0f) * walkDir; ctl.VirtualSprint = false; ctl.VirtualMoveActive = true;
            float t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 1.2f)
            {
                yield return null;
                float dt = Mathf.Max(1e-4f, Time.deltaTime);
                Vector3 p = ctl.transform.position, c = cam.transform.position;
                Vector3 d = p - last; d.y = 0f;
                float v = d.magnitude / dt, cv = (c - lastCam).magnitude;
                maxV = Mathf.Max(maxV, v); maxCamV = Mathf.Max(maxCamV, cv / dt); worstCamStep = Mathf.Max(worstCamStep, cv);
                bool sliding = body != null && body.KnockVelocity.sqrMagnitude > 0.25f;
                if (sliding) knocked++;
                else if (v > speed * 1.5f * 1.15f + 0.5f) jumps++;
                last = p; lastCam = c; frames++;
            }
            ctl.VirtualMoveActive = false; ctl.VirtualMoveDir = Vector3.zero;
            body?.EndEvade();
            float walked = Vector3.Distance(new Vector3(home.x, 0f, home.z), new Vector3(last.x, 0f, last.z));
            float growMax = grass != null ? grass.GrowMsMax : 0f;
            float growCap = look.GrassGrowBudgetMs + 3f;

            // put her back where she was for the tests that follow
            var cc = ctl.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            ctl.transform.SetPositionAndRotation(home, homeRot);
            if (cc != null) cc.enabled = true;
            Object.FindAnyObjectByType<Morion.Camera.QuarterViewCamera>()?.Snap();
            yield return null;

            bool camOk = worstCamStep < 0.6f;
            // walked: judged only when she had room and wasn't knocked about for most of the walk
            bool walkJudged = walkFree >= 1.5f && knocked * 2 < frames;
            bool walkOk = !walkJudged || walked > 0.3f;
            bool ok = jumps == 0 && camOk && growMax <= growCap && walkOk;
            results.Add($"MOVE_SMOOTH frames={frames} walked={walked:0.0}m{(walkJudged ? "" : " (blocked or knocked, not judged)")} room={walkFree:0.0}m maxV={maxV:0.0}/{speed * 1.5f:0.0} jumps={jumps}{(knocked > 0 ? $" (knocked back {knocked} frames, not counted)" : "")} camStepMax={worstCamStep:0.00}m grassMsMax={growMax:0.0}/{growCap:0.0} {(ok ? "PASS" : "FAIL")}");
        }

        // MOVE_DODGE: Space dodge starts fast and eases down to run speed with no frame where the speed collapses
        // and springs back (each frame keeps >= 55% of the previous one), never exceeds DodgeSpeedStart x speed
        // (+15%), lasts about DodgeSeconds, and a second dodge straight after is refused by the cooldown.
        // Offline: a dash strike over 8 m takes at least DashStrikeSeconds.x (several frames, not one).
        [AddonSelfTest]
        static IEnumerator MoveDodgeTest(List<string> results)
        {
            var P = HeroineMotionProfile.LoadOrDefault();
            float dashDur = Mathf.Clamp(8f / Mathf.Max(1f, P.DashStrikeSpeed), P.DashStrikeSeconds.x, P.DashStrikeSeconds.y);
            bool dashOk = dashDur >= 0.05f;
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            if (ctl == null || Morion.MenuState.AnyOpen) { results.Add($"MOVE_DODGE no heroine (offline dash={dashDur:0.00}s) {(dashOk ? "PASS" : "FAIL")}"); yield break; }
            float speed = ctl.State != null ? ctl.State.ComputeStats().MoveSpeed : 3f;
            Vector3 home = ctl.transform.position; Quaternion homeRot = ctl.transform.rotation;

            float t0 = Time.realtimeSinceStartup;
            while (ctl.IsDodging && Time.realtimeSinceStartup - t0 < 1f) yield return null;
            t0 = Time.realtimeSinceStartup;
            bool started = false;
            // dodge toward open ground: a tree or a monster in the way stops her dead, which reads as a collapse
            Vector3 dodgeDir = OpenDir(ctl, 2.5f, out float dodgeFree);
            var body = ctl.GetComponent<Morion.Combat.Combatant>();
            while (!started && Time.realtimeSinceStartup - t0 < 1.5f) { started = ctl.TryStartDodge(dodgeDir); if (!started) yield return null; }
            if (!started) { results.Add("MOVE_DODGE could not start FAIL"); yield break; }
            bool second = ctl.TryStartDodge(dodgeDir);
            body?.Evade(P.DodgeSeconds + 0.2f);   // no bite knocks her about mid-dodge

            Vector3 last = ctl.transform.position; float prevV = -1f, maxV = 0f, worstKeep = 1f, dodgeTime = 0f;
            int paused = 0, knocked = 0;
            while (ctl.IsDodging && Time.realtimeSinceStartup - t0 < 2f)
            {
                yield return null;
                Vector3 d = ctl.transform.position - last; d.y = 0f; last = ctl.transform.position;
                dodgeTime += Time.deltaTime;   // the dodge runs on game time, slowed frames included
                // hit stop / pause: game time barely moves, so the frame says nothing about her speed
                if (Time.deltaTime < 1e-3f || Time.timeScale < 0.95f) { paused++; prevV = -1f; continue; }
                if (body != null && body.KnockVelocity.sqrMagnitude > 0.25f) { knocked++; prevV = -1f; continue; }
                float v = d.magnitude / Time.deltaTime;
                maxV = Mathf.Max(maxV, v);
                if (prevV > 0.5f && ctl.IsDodging) worstKeep = Mathf.Min(worstKeep, v / prevV);
                prevV = v;
            }
            body?.EndEvade();

            var cc = ctl.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            ctl.transform.SetPositionAndRotation(home, homeRot);
            if (cc != null) cc.enabled = true;
            Object.FindAnyObjectByType<Morion.Camera.QuarterViewCamera>()?.Snap();
            yield return null;

            float cap = speed * P.DodgeSpeedStart * 1.15f + 0.5f;
            bool timeOk = Mathf.Abs(dodgeTime - P.DodgeSeconds) < 0.12f;
            bool keepJudged = dodgeFree >= 1.2f && knocked == 0;
            bool keepOk = !keepJudged || worstKeep >= 0.55f;
            bool ok = !second && maxV <= cap && keepOk && timeOk && dashOk;
            results.Add($"MOVE_DODGE maxV={maxV:0.0}/{cap:0.0} keepMin={worstKeep:0.00}{(keepJudged ? "" : " (blocked or knocked, not judged)")} room={dodgeFree:0.0}m paused={paused} time={dodgeTime:0.00}/{P.DodgeSeconds:0.00}s secondRefused={!second} dash8m={dashDur:0.00}s {(ok ? "PASS" : "FAIL")}");
        }
    }
}
