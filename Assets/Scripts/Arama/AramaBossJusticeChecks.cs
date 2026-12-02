#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Aterna.Arama
{
    public sealed class AramaBossJusticeChecks : MonoBehaviour
    {
        private readonly List<string> results = new List<string>();
        private string original;
        private bool existed, restored;
        private AramaBoss boss;
        private Rigidbody2D body;
        private Health hp;
        private GameObject player;
        private string Dir => Path.GetFullPath("docs/boss-justice-2026-11-18/" + (Application.isEditor ? "editor" : "windows"));

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (Environment.GetCommandLineArgs().Contains("-aramaBossJusticeQA"))
                new GameObject("MorGrath intrusion and death checks").AddComponent<AramaBossJusticeChecks>();
        }

        private IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject); Application.runInBackground = true; Directory.CreateDirectory(Dir);
            existed = PlayerPrefs.HasKey(AramaProgress.SaveKey); original = PlayerPrefs.GetString(AramaProgress.SaveKey);
            PlayerPrefs.DeleteKey(AramaProgress.SaveKey); AramaProgress.Reload();
            var routine = Checks();
            while (true)
            {
                object value;
                try { if (!routine.MoveNext()) break; value = routine.Current; }
                catch (Exception e) { results.Add("FAIL " + e); break; }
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
            if (!ok) throw new Exception(message + "; HP=" + (hp ? hp.CurrentHealth : -1) + "; offences=" + (boss ? boss.IntrusionCount : -1));
            results.Add("PASS " + message);
        }
        private void Bind()
        {
            player = GameObject.FindGameObjectWithTag("Player"); body = player.GetComponent<Rigidbody2D>(); hp = player.GetComponent<Health>();
            player.GetComponent<PlayerController>().enabled = false; boss = FindObjectOfType<AramaBoss>();
        }
        private void Move(Vector2 p) { body.velocity = Vector2.zero; body.position = p; player.transform.position = p; Physics2D.SyncTransforms(); }
        private bool Hidden() => boss.GetComponentsInChildren<SpriteRenderer>(true).All(r => !r.enabled);

        private IEnumerator Checks()
        {
            SceneManager.LoadScene("Arama"); yield return new WaitForSeconds(.5f); Bind();
            Move(new Vector2(191, -3.07f)); yield return new WaitForSeconds(.1f);
            Move(new Vector2(201, -2f)); yield return new WaitForSeconds(.1f);
            Check(hp.CurrentHealth == 9f && boss.IntrusionCount == 1, "First body intrusion gives only a one-HP warning and knockback");
            yield return new WaitForSeconds(.1f);
            Check(hp.CurrentHealth == 9f && boss.IntrusionCount == 1, "One contact is not counted again every physics frame");
            Move(new Vector2(178, -3.07f)); yield return new WaitForSeconds(.1f);
            Check(!boss.IsEngaged && boss.IntrusionCount == 1, "Retreat cannot erase the already-used warning");
            Move(new Vector2(191, -3.07f)); yield return new WaitForSeconds(.1f);
            yield return new WaitForSeconds(.7f);
            float crownY = boss.GetComponent<Collider2D>().bounds.max.y + player.GetComponent<Collider2D>().bounds.extents.y + .35f;
            Move(new Vector2(201, crownY)); yield return new WaitForSeconds(.1f);
            Check(hp.CurrentHealth == 5f && boss.IntrusionCount == 2 && boss.RetaliationPending,
                "Second intrusion above the crown loses four HP and queues the counterattack");
            Move(new Vector2(191, -3.07f)); yield return new WaitForSeconds(.85f);
            Move(new Vector2(201, -2f)); yield return new WaitForSeconds(.1f);
            Check(hp.IsDead && boss.IntrusionCount == 3, "Third brazen intrusion is lethal after the first two mistakes");

            SceneManager.LoadScene("Arama"); yield return new WaitForSeconds(.5f); Bind();
            Check(boss.IntrusionCount == 0 && !hp.IsDead, "A genuine death and scene restart grants a fresh attempt");
            Move(new Vector2(198.4f, -3.07f)); yield return new WaitForSeconds(.15f);
            float bossHP = boss.GetComponent<Health>().CurrentHealth;
            typeof(PlayerCombat).GetMethod("TryAttack", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(player.GetComponent<PlayerCombat>(), null);
            yield return new WaitForSeconds(.3f);
            Check(boss.GetComponent<Health>().CurrentHealth < bossHP && hp.CurrentHealth == 10 && boss.IntrusionCount == 0,
                "Honest sword-range attacks remain possible without intrusion punishment");
            boss.GetComponent<Health>().TakeDamage(180);
            Move(new Vector2(201, -2f)); yield return new WaitForSeconds(.1f);
            Move(new Vector2(191, -3.07f)); yield return new WaitForSeconds(.85f);
            Move(new Vector2(201, -2f)); yield return new WaitForSeconds(.1f);
            Check(boss.IsEnraged && hp.CurrentHealth == 3f && boss.IntrusionCount == 2,
                "Enraged first and second intrusions punish for two then five HP");
            Move(new Vector2(191, -3.07f)); hp.CanTakeDamage = false;
            float deadline = Time.time + 8f;
            while (boss.CurrentAttack != "Rebuke" && Time.time < deadline) yield return null;
            Check(boss.CurrentAttack == "Rebuke" && FindObjectsOfType<AramaBossTelegraph>().Length > 0,
                "Repeat intrusion produces a visible warning before the full-height response");
            ScreenCapture.CaptureScreenshot(Path.Combine(Dir, "counter-warning.png")); yield return new WaitForEndOfFrame();
            yield return new WaitForSeconds(1.08f);
            Check(FindObjectsOfType<AramaBossProjectile>().Length >= 7 && FindObjectsOfType<AramaBossProjectile>().All(p=>p.Damage==4f),
                "Enraged counterattack launches the seven-thorn upper fan for four damage");
            ScreenCapture.CaptureScreenshot(Path.Combine(Dir, "counterattack.png")); yield return new WaitForEndOfFrame();
            Move(new Vector2(196.5f, -3.07f)); yield return new WaitForSeconds(.4f);
            hp.CanTakeDamage = true; float playerHP = hp.CurrentHealth;
            boss.GetComponent<Health>().TakeDamage(1000);
            var animation = boss.GetComponent<AramaBossGrabAnimation>();
            Check(boss.IsDefeated && AramaProgress.BossDefeated && !boss.DeathAnimationFinished && animation.Phase == "Death" && animation.IsShowing,
                "Lethal damage starts a connected visible death animation and immediately saves victory");
            yield return new WaitForSeconds(.1f);
            Check(FindObjectsOfType<AramaBossProjectile>().Length == 0 && boss.GetComponents<Collider2D>().All(c => !c.enabled),
                "Victory immediately removes dangerous projectiles and hurtboxes");
            yield return new WaitForSeconds(.8f);
            ScreenCapture.CaptureScreenshot(Path.Combine(Dir, "death-core.png")); yield return new WaitForEndOfFrame();
            Move(new Vector2(201, -3.07f)); yield return new WaitForSeconds(.7f);
            Check(hp.CurrentHealth == playerHP && !boss.DeathAnimationFinished, "Disintegrating body and embers are harmless to a nearby player");
            ScreenCapture.CaptureScreenshot(Path.Combine(Dir, "death-shatter.png")); yield return new WaitForEndOfFrame();
            Time.timeScale = 0; yield return new WaitForSecondsRealtime(.2f);
            Check(!boss.DeathAnimationFinished && animation.Phase == "Death", "Pause also freezes the death sequence"); Time.timeScale = 1;
            yield return new WaitForSeconds(boss.deathSeconds);
            Check(boss.DeathAnimationFinished && Hidden(), "Death ends with every boss sprite disabled and no standing silhouette");
            ScreenCapture.CaptureScreenshot(Path.Combine(Dir, "death-finished.png")); yield return new WaitForEndOfFrame();
            animation.enabled = false; animation.enabled = true; boss.enabled = false; boss.enabled = true; yield return null;
            Check(Hidden(), "Disabling and re-enabling components cannot resurrect the defeated sprite");
            SceneManager.LoadScene("Arama"); yield return new WaitForSeconds(.5f); Bind();
            Check(boss.IsDefeated && boss.DeathAnimationFinished && !boss.IsEngaged && Hidden(),
                "Reloaded saved victory starts with no boss silhouette or repeated death animation");
        }

        private void Restore()
        {
            if (restored) return; restored = true;
            if (existed) PlayerPrefs.SetString(AramaProgress.SaveKey, original); else PlayerPrefs.DeleteKey(AramaProgress.SaveKey);
            PlayerPrefs.Save(); AramaProgress.Reload(); Time.timeScale = 1;
        }
        private void OnDestroy() { Restore(); }
        private void OnApplicationQuit() { Restore(); }
    }
}
#endif
