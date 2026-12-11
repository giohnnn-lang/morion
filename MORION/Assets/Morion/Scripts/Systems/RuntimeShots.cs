using System.IO;
using UnityEngine;

namespace Morion
{
    // Runtime evidence captures (player build, -batchmode without -nographics, -morionShots <dir>):
    // renders the main camera into a texture at chosen moments of a gameplay sequence.
    public static class RuntimeShots
    {
        public static void Shot(string dir, string name)
        {
            var cam = UnityEngine.Camera.main;
            if (cam == null) return;
            var rt = new RenderTexture(960, 540, 24);
            var prev = cam.targetTexture;
            cam.targetTexture = rt;
            cam.Render();
            var active = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(960, 540, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 960, 540), 0, 0); tex.Apply();
            RenderTexture.active = active; cam.targetTexture = prev;
            Directory.CreateDirectory(dir);
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
            Object.Destroy(tex); rt.Release(); Object.Destroy(rt);
            Debug.Log($"[SHOTS] {name}");
        }

        // Render cost at 1080p from several spots (-morionBench). Each frame reads one pixel back so the GPU
        // time is included; there is no window, so this approximates rather than equals on-screen FPS.
        public static System.Collections.IEnumerator Benchmark()
        {
            var player = Object.FindAnyObjectByType<Player.PlayerController>();
            var cam = UnityEngine.Camera.main;
            var follow = Object.FindAnyObjectByType<Camera.QuarterViewCamera>();
            var cc = player.GetComponent<CharacterController>();
            var rt = new RenderTexture(1920, 1080, 24) { antiAliasing = 4 };
            var pixel = new Texture2D(1, 1, TextureFormat.RGB24, false);
            Debug.Log($"[BENCH] gpu={SystemInfo.graphicsDeviceName} vram={SystemInfo.graphicsMemorySize}MB cpu={SystemInfo.processorType}");
            foreach (var (spot, name) in new[] { (new Vector3(0f, 0.1f, -4f), "village"), (new Vector3(-17f, 0.1f, -2f), "west"), (new Vector3(6f, 0.1f, 6f), "field"), (new Vector3(22f, 0.1f, 12f), "dungeon") })
            {
                cc.enabled = false; player.transform.position = spot; cc.enabled = true;
                for (int i = 0; i < 30; i++) yield return null;
                follow.Snap();
                var times = new System.Collections.Generic.List<double>();
                var watch = new System.Diagnostics.Stopwatch();
                for (int i = 0; i < 150; i++)
                {
                    watch.Restart();
                    cam.targetTexture = rt; cam.Render(); cam.targetTexture = null;
                    var active = RenderTexture.active; RenderTexture.active = rt;
                    pixel.ReadPixels(new Rect(0, 0, 1, 1), 0, 0);
                    RenderTexture.active = active;
                    watch.Stop();
                    if (i >= 30) times.Add(watch.Elapsed.TotalMilliseconds);
                    yield return null;
                }
                times.Sort();
                Debug.Log($"[BENCH] {name} median={times[times.Count / 2]:F1}ms worst5%={times[(int)(times.Count * 0.95f)]:F1}ms");
            }
            rt.Release();
        }

        // A slime next to the player is killed; frames through the hop/squash/puff and the respawn pop-in.
        public static System.Collections.IEnumerator DeathSequence(string dir)
        {
            var player = Object.FindAnyObjectByType<Player.PlayerController>();
            Combat.MonsterAI slime = null;
            foreach (var ai in Object.FindObjectsByType<Combat.MonsterAI>(FindObjectsSortMode.None))
                if (ai.Data != null && ai.Data.Id == "slime") { slime = ai; break; }
            if (player == null || slime == null) { Debug.LogError("[SHOTS] player/slime missing"); yield break; }
            foreach (var ai in Object.FindObjectsByType<Combat.MonsterAI>(FindObjectsSortMode.None))
                if (ai != slime) ai.gameObject.SetActive(false); // keep the frame and the player safe
            // stand the player a few meters from the slime so the quarter-view camera frames both
            var cc = player.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            player.transform.position = slime.transform.position + new Vector3(-0.9f, 0f, -2.2f);
            if (cc != null) cc.enabled = true;
            slime.enabled = false; // hold still for the frames
            var look = player.transform.position - slime.transform.position;
            look.y = 0f;
            slime.transform.rotation = Quaternion.LookRotation(look);
            var follow = Object.FindAnyObjectByType<Camera.QuarterViewCamera>();
            for (int i = 0; i < 20; i++) yield return null;
            if (follow != null) follow.Snap();
            var cam0 = UnityEngine.Camera.main;
            Debug.Log($"[SHOTS] slime pos={slime.transform.position} scale={slime.transform.lossyScale} player={player.transform.position} cam={(cam0 ? cam0.transform.position.ToString() : "none")}");
            foreach (var r in slime.GetComponentsInChildren<Renderer>(true))
                Debug.Log($"[SHOTS] renderer {r.name} enabled={r.enabled} active={r.gameObject.activeInHierarchy} bounds={r.bounds.center}/{r.bounds.size} mat={(r.sharedMaterial ? r.sharedMaterial.name + " " + r.sharedMaterial.shader.name : "null")}");
            Shot(dir, "death_0_alive");
            slime.GetComponent<Combat.Combatant>().TakeDamage(99999f, Vector3.forward, 0f, true);
            float t0 = Time.time;
            foreach (var (at, name) in new[] { (0.12f, "death_1_pop"), (0.3f, "death_2_spin"), (0.5f, "death_3_squash"), (0.66f, "death_4_puff") })
            {
                while (Time.time - t0 < at) yield return null;
                Shot(dir, name);
            }
            yield return new WaitForSeconds(0.6f);
            Shot(dir, "death_5_gone");
            slime.Respawn();
            yield return new WaitForSeconds(0.18f);
            Shot(dir, "death_6_respawn_pop");
            yield return new WaitForSeconds(0.5f);
            Shot(dir, "death_7_back");
            // combat frame: slash arc, impact light, ring and damage number on a standing slime
            if (cc != null) cc.enabled = false;
            player.transform.position = slime.transform.position + new Vector3(-1.5f, 0f, -0.6f);
            if (cc != null) cc.enabled = true;
            var toSlime = slime.transform.position - player.transform.position; toSlime.y = 0f;
            player.transform.rotation = Quaternion.LookRotation(toSlime);
            slime.enabled = false;
            for (int i = 0; i < 10; i++) yield return null;
            if (follow != null) follow.Snap();
            Combat.CombatFx.Slash(player.transform, 2);
            slime.GetComponent<Combat.Combatant>().TakeDamage(12f, toSlime, 0f, true);
            Combat.DamageNumber.Spawn(slime.transform.position + Vector3.up * 1.6f, "CRIT 42");
            yield return new WaitForSecondsRealtime(0.1f);
            yield return null;
            Shot(dir, "combat_hit");
            yield return new WaitForSeconds(0.6f);
            // heroine close-ups from four sides to check the face and hair
            slime.gameObject.SetActive(false);
            if (follow != null) follow.enabled = false;
            var view = UnityEngine.Camera.main.transform;
            var p0 = player.transform.position;
            foreach (var (offset, name) in new[] { (new Vector3(0f, 0.25f, 1.6f), "hero_front"), (new Vector3(1.6f, 0.25f, 0f), "hero_right"), (new Vector3(-1.6f, 0.25f, 0f), "hero_left"), (new Vector3(0.7f, 0.8f, -1.4f), "hero_back") })
            {
                view.position = p0 + Vector3.up * 0.9f + player.transform.rotation * offset;
                view.LookAt(p0 + Vector3.up * 0.95f);
                yield return null;
                Shot(dir, name);
            }
            if (follow != null) { follow.enabled = true; follow.Snap(); }
            slime.gameObject.SetActive(true);
            // tour frames from the normal follow camera
            foreach (var (spot, name) in new[] { (new Vector3(0f, 0.1f, -4f), "tour_village"), (new Vector3(22f, 0.1f, 0f), "tour_cave"), (new Vector3(22f, 0.1f, 14f), "tour_boss"), (new Vector3(-17f, 0.1f, -2f), "tour_west") })
            {
                if (cc != null) cc.enabled = false;
                player.transform.position = spot;
                if (cc != null) cc.enabled = true;
                if (name == "tour_boss")
                    foreach (var ai in Object.FindObjectsByType<Combat.MonsterAI>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                        if (ai.Data != null && ai.Data.Id == "slime_king")
                        {
                            ai.gameObject.SetActive(true); ai.enabled = false;
                            foreach (var r in ai.GetComponentsInChildren<Renderer>(true))
                                Debug.Log($"[SHOTS] boss {r.name} enabled={r.enabled} active={r.gameObject.activeInHierarchy} bounds={r.bounds.center}/{r.bounds.size} root={ai.transform.position}");
                        }
                for (int i = 0; i < 10; i++) yield return null;
                if (follow != null) follow.Snap();
                Shot(dir, name);
            }
        }
    }
}
