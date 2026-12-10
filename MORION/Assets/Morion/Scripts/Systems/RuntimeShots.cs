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
            player.transform.position = slime.transform.position + new Vector3(-2.2f, 0f, -1.6f);
            if (cc != null) cc.enabled = true;
            slime.enabled = false; // hold still for the frames
            for (int i = 0; i < 20; i++) yield return null; // camera settles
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
        }
    }
}
