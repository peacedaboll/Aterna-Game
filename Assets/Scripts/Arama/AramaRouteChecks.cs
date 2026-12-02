#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Aterna.Arama
{
    // Explicit opt-in physics regression checks; never enabled in normal play.
    public sealed class AramaRouteChecks : MonoBehaviour
    {
        private readonly List<string> results = new List<string>();
        private bool existed, restored, originalQueries, originalBackground;
        private string original;
        private GameObject player;
        private Rigidbody2D body;
        private PlayerController control;
        private PlayerGrapple grapple;
        private PlayerEquipment equipment;
        private Health hp;
        private string Dir => Path.GetFullPath("docs/gameplay-audit-2026-11-18/" + (Application.isEditor ? "editor-route" : "windows-route"));

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (Environment.GetCommandLineArgs().Contains("-aramaRouteQA"))
                new GameObject("Arama route verification").AddComponent<AramaRouteChecks>();
        }

        private IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject); Directory.CreateDirectory(Dir);
            existed = PlayerPrefs.HasKey(AramaProgress.SaveKey); original = PlayerPrefs.GetString(AramaProgress.SaveKey);
            originalQueries = Physics2D.queriesHitTriggers; originalBackground = Application.runInBackground;
            Application.runInBackground = true;
            PlayerPrefs.DeleteKey(AramaProgress.SaveKey); AramaProgress.Reload();
            var stack = new Stack<IEnumerator>(); stack.Push(Checks());
            while (stack.Count > 0)
            {
                object value;
                try { if (!stack.Peek().MoveNext()) { stack.Pop(); continue; } value = stack.Peek().Current; }
                catch (Exception error) { results.Add("FAIL " + error); break; }
                if (value is IEnumerator nested && !(value is CustomYieldInstruction)) { stack.Push(nested); continue; }
                yield return value;
            }
            Restore();
            if (!results.Any(r => r.StartsWith("FAIL"))) results.Insert(0, "PASS " + Application.unityVersion);
            File.WriteAllLines(Path.Combine(Dir, "results.txt"), results);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit(results.Any(r => r.StartsWith("FAIL")) ? 1 : 0);
#endif
        }

        private void Check(bool ok, string message)
        {
            if (!ok) throw new Exception(message + "; position=" + (body ? body.position.ToString() : "no player"));
            results.Add("PASS " + message);
        }

        private void BindPlayer()
        {
            player = GameObject.FindGameObjectWithTag("Player"); body = player.GetComponent<Rigidbody2D>();
            control = player.GetComponent<PlayerController>(); grapple = player.GetComponent<PlayerGrapple>();
            equipment = player.GetComponent<PlayerEquipment>(); hp = player.GetComponent<Health>();
            // Isolate traversal geometry from enemy damage, while retaining real colliders and gravity.
            control.enabled = false; hp.CanTakeDamage = false;
        }

        private void Move(Vector2 position)
        {
            if (grapple.IsGrappling) grapple.StopGrapple();
            body.velocity = Vector2.zero; body.position = position; player.transform.position = position;
            Physics2D.SyncTransforms();
        }

        private Collider2D Anchor(float x)
        {
            return FindObjectsOfType<CircleCollider2D>().Single(c => c.gameObject.layer == 7 && Mathf.Abs(c.transform.position.x - x) < .1f);
        }

        private IEnumerator Pull(float anchorX)
        {
            var anchor = Anchor(anchorX);
            float visibleDeadline = Time.time + 1.8f;
            Vector3 screen = Camera.main.WorldToViewportPoint(anchor.bounds.center);
            while ((screen.x < .03f || screen.x > .97f) && Time.time < visibleDeadline)
            {
                body.velocity = new Vector2(5f, body.velocity.y);
                yield return new WaitForFixedUpdate();
                screen = Camera.main.WorldToViewportPoint(anchor.bounds.center);
            }
            Check(screen.x >= .03f && screen.x <= .97f && screen.y > 0f && screen.y < 1f,
                "Next anchor is visible and mouse-clickable at x=" + anchorX);
            Check(anchor.isTrigger && grapple.TryStartGrapple(anchor.bounds.center), "Hook catches real trigger anchor at x=" + anchorX +
                "; enabled=" + grapple.isActiveAndEnabled + "; selected=" + equipment.currentItem + "; owned=" + equipment.hasGrappleHook +
                "; locked=" + control.IsControlLocked + "; queries=" + Physics2D.queriesHitTriggers + "; target=" + anchor.bounds.center);
            float deadline = Time.time + 2f;
            while (grapple.IsGrappling && Time.time < deadline) yield return new WaitForFixedUpdate();
            Check(!grapple.IsGrappling && Vector2.Distance(body.position, anchor.bounds.center) < 2.6f && body.gravityScale > 0,
                "Real pull reaches anchor and restores gravity at x=" + anchorX);
        }

        private IEnumerator WalkFor(float seconds)
        {
            float until = Time.time + seconds;
            while (Time.time < until)
            {
                body.velocity = new Vector2(5f, body.velocity.y);
                yield return new WaitForFixedUpdate();
            }
        }

        private IEnumerator Checks()
        {
            SceneManager.LoadScene("Arama"); yield return new WaitForSeconds(.6f); BindPlayer();
            Check(!equipment.hasGrappleHook && !equipment.TryEquip(PlayerEquipment.EquippedItem.GrappleHook), "Fresh game cannot equip an uncollected hook");
            Move(new Vector2(24, -3.07f)); yield return new WaitForSeconds(.2f);
            Check(control.TryJump(), "First gap starts with the same grounded jump action as Space");
            yield return WalkFor(1.45f);
            Check(body.position.x > 30 && body.position.y > -3.4f, "Ordinary jump clears first gap without hook");

            var pickup = FindObjectsOfType<AramaPersistentPickup>(true).Single(p => p.itemId == AramaProgress.Hook);
            Check(pickup.gameObject.activeSelf && pickup.GetComponent<SpriteRenderer>().enabled, "Hook pickup is present and visible on fresh Arama save");
            Move(pickup.GetComponent<Collider2D>().bounds.center); yield return new WaitForSeconds(.2f);
            Check(equipment.hasGrappleHook && AramaProgress.Has(AramaProgress.Hook) && !pickup.gameObject.activeSelf, "Actual pickup trigger unlocks and saves hook");
            var notice = FindObjectsOfType<TMPro.TMP_Text>().Single(t => t.name == "Notification Message");
            Canvas.ForceUpdateCanvases(); notice.ForceMeshUpdate();
            Check(!notice.isTextOverflowing && notice.text.Contains("2:"), "Hook pickup shows fitting instructions for equip, attach and release");
            Check(equipment.TryEquip(PlayerEquipment.EquippedItem.Sword) && equipment.TryEquip(PlayerEquipment.EquippedItem.GrappleHook),
                "Shared number-2 action equips collected hook after switching to sword");

            Move(new Vector2(60, -3.07f));
            yield return new WaitForSeconds(.7f);
            if (Application.isEditor && File.Exists("Temp/AramaRoute/manual.request"))
            {
                File.Delete("Temp/AramaRoute/manual.request");
                equipment.TryEquip(PlayerEquipment.EquippedItem.Sword);
                yield return new WaitForSeconds(.7f);
                File.WriteAllText("Temp/AramaRoute/input.ready", "EquipHook");
                float inputDeadline = Time.realtimeSinceStartup + 90f;
                while (equipment.currentItem != PlayerEquipment.EquippedItem.GrappleHook && Time.realtimeSinceStartup < inputDeadline) yield return null;
                Check(equipment.currentItem == PlayerEquipment.EquippedItem.GrappleHook, "Actual keyboard number 2 equips hook in Game View");
                File.WriteAllText("Temp/AramaRoute/input.ready", "ClickAnchor");
                inputDeadline = Time.realtimeSinceStartup + 90f;
                while (!grapple.IsGrappling && Time.realtimeSinceStartup < inputDeadline) yield return null;
                Check(grapple.IsGrappling, "Actual mouse click fires hook at cyan anchor");
                ScreenCapture.CaptureScreenshot(Path.Combine(Dir, "manual-hook-fired.png")); yield return new WaitForEndOfFrame();
                File.WriteAllText("Temp/AramaRoute/input.ready", "Complete");
                while (grapple.IsGrappling) yield return new WaitForFixedUpdate();
                Check(Vector2.Distance(body.position, Anchor(64.5f).bounds.center) < 2.6f, "Mouse-fired grapple physically pulls player to first anchor");
            }
            else yield return Pull(64.5f);
            yield return Pull(70f);
            body.velocity = new Vector2(5, 0); yield return WalkFor(1.4f);
            Check(body.position.x >= 72 && body.position.x <= 80 && body.position.y > -2.1f, "Two real grapples cross the first ravine and land on root island");
            ScreenCapture.CaptureScreenshot(Path.Combine(Dir, "root-island.png")); yield return new WaitForEndOfFrame();

            Time.timeScale = 0; var paused = body.position;
            Check(!grapple.TryStartGrapple(Anchor(84.5f).bounds.center) && !equipment.TryEquip(PlayerEquipment.EquippedItem.Sword), "Pause blocks grapple firing and equipment changes");
            yield return new WaitForSecondsRealtime(.2f); Check(body.position == paused, "Pause freezes real traversal physics"); Time.timeScale = 1;
            float islandDeadline = Time.time + 2f;
            while (body.position.x < 78f && Time.time < islandDeadline)
            {
                body.velocity = new Vector2(5, body.velocity.y); yield return new WaitForFixedUpdate();
            }
            Check(body.position.x >= 78f && body.position.x < 80f, "Player can walk across root island to next grapple launch point");
            yield return Pull(84.5f); yield return Pull(89.5f);
            body.velocity = new Vector2(5, 0); yield return WalkFor(1.4f);
            Check(body.position.x >= 90 && body.position.y > -3.5f, "Two more real grapples cross second ravine to far landing");

            Move(new Vector2(132, -3.07f)); yield return new WaitForSeconds(1f);
            yield return Pull(140f); yield return Pull(150f);
            float deadline = Time.time + 3f;
            while ((!control.IsGrounded || body.position.x < 150.5f) && Time.time < deadline)
            {
                body.velocity = new Vector2(5, body.velocity.y); yield return new WaitForFixedUpdate();
            }
            Check(control.TryJump(), "Last crumbling platform provides a valid jump before collapsing");
            yield return WalkFor(1.5f);
            Check(body.position.x >= 157 && body.position.y > -3.5f, "Grapples and grounded jump cross crumbling bridge to stable Bellwood bank");
            ScreenCapture.CaptureScreenshot(Path.Combine(Dir, "bridge-crossed.png")); yield return new WaitForEndOfFrame();

            Move(new Vector2(60, -3.07f)); Check(grapple.TryStartGrapple(Anchor(64.5f).bounds.center), "Hook can be fired again after completing route");
            Check(equipment.TryEquip(PlayerEquipment.EquippedItem.Sword), "Sword selection works during a pull"); yield return null;
            Check(!grapple.IsGrappling && body.gravityScale > 0, "Switching equipment cancels pull and restores gravity");
            equipment.TryEquip(PlayerEquipment.EquippedItem.GrappleHook);
            Move(new Vector2(198, -3.07f)); var boss = FindObjectOfType<AramaBoss>(); int layer = boss.gameObject.layer;
            boss.gameObject.layer = 7;
            Check(!grapple.TryStartGrapple(boss.GetComponent<Collider2D>().bounds.center), "Boss remains ungrappleable even on the anchor layer");
            boss.gameObject.layer = layer;

            SceneManager.LoadScene("Arama"); yield return new WaitForSeconds(.6f); BindPlayer();
            Check(equipment.hasGrappleHook && equipment.TryEquip(PlayerEquipment.EquippedItem.GrappleHook), "Scene restart restores collected hook and number-2 selection");
            Check(!FindObjectsOfType<AramaPersistentPickup>(true).Single(p => p.itemId == AramaProgress.Hook).gameObject.activeSelf,
                "Saved hook stays in inventory while its collected pickup stays hidden");
            // Exercise the clear-progress scene transition without deleting unrelated settings.
            PlayerPrefs.DeleteKey(AramaProgress.SaveKey); AramaProgress.Reload(); Time.timeScale = 0;
            SettingsMenuController.RestartAramaAfterProgressReset(); yield return new WaitForSecondsRealtime(.6f); BindPlayer();
            Check(!equipment.hasGrappleHook && Mathf.Abs(body.position.x+9f)<.2f && Time.timeScale==1 &&
                FindObjectsOfType<AramaPersistentPickup>(true).Single(p=>p.itemId==AramaProgress.Hook).gameObject.activeSelf,
                "In-level progress reset restarts at entrance with visible hook and consistent fresh inventory");
            var panel = FindObjectsOfType<Transform>(true).Single(t => t.name == "TabCanvasPlayer").Find("PlayerPanel").gameObject;
            panel.SetActive(true); var pause = FindObjectOfType<PauseMenuController>(); pause.PauseGame();
            Check(!panel.activeSelf && Time.timeScale == 0, "Pausing closes character panel so it cannot cover pause controls");
            pause.ResumeGame(); panel.SetActive(true); hp.CanTakeDamage = true; hp.TakeDamage(1000);
            Check(!panel.activeSelf, "Player death closes character panel before Game Over");

            SceneManager.LoadScene("Traning"); yield return new WaitForSeconds(.6f);
            var training = FindObjectOfType<TrainingManager>(); Time.timeScale = 0;
            training.SkipTraining(); yield return null;
            Check(SceneManager.GetActiveScene().name == "Traning", "Training cannot be skipped by L while paused");
            Time.timeScale = 1; training.SkipTraining(); yield return null;
            Check(SceneManager.GetActiveScene().name == "Map" && Time.timeScale == 1, "Unpaused training skip loads usable world map");
        }

        private void Restore()
        {
            if (restored) return; restored = true;
            if (existed) PlayerPrefs.SetString(AramaProgress.SaveKey, original); else PlayerPrefs.DeleteKey(AramaProgress.SaveKey);
            PlayerPrefs.Save(); AramaProgress.Reload(); Physics2D.queriesHitTriggers = originalQueries;
            Application.runInBackground = originalBackground; Time.timeScale = 1;
        }
        private void OnDestroy() { Restore(); }
        private void OnApplicationQuit() { Restore(); }
    }
}
#endif
