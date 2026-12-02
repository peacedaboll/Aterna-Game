#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Aterna.Arama;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Aterna.Audio
{
    public sealed class AternaAudioChecks : MonoBehaviour
    {
        readonly List<string> results = new List<string>();
        string Dir => Path.GetFullPath("docs/audio/" + (Application.isEditor ? "editor" : "windows") + "/");
        string progress;
        bool hadProgress, restored;
        float listenerVolume;
        SettingsData settings;
        AternaAudioCapture capture;
        AternaAudio audioSystem;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Launch()
        {
            bool run = Environment.GetCommandLineArgs().Contains("-aternaAudioQA");
#if UNITY_EDITOR
            if (File.Exists("Temp/AudioReview/check.request")) { File.Delete("Temp/AudioReview/check.request"); run = true; }
#endif
            if (run) new GameObject("Audio checks").AddComponent<AternaAudioChecks>();
        }
        IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject); Application.runInBackground = true; Directory.CreateDirectory(Dir);
            hadProgress = PlayerPrefs.HasKey(AramaProgress.SaveKey); progress = PlayerPrefs.GetString(AramaProgress.SaveKey);
            settings = GameSettings.Current; listenerVolume = AudioListener.volume;
#if UNITY_EDITOR
            var view = UnityEditor.EditorWindow.GetWindow(typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameView")); view.Show(); view.Focus();
            results.Add("Editor audioMuted=" + UnityEditor.EditorUtility.audioMasterMute);
#endif
            var stack = new Stack<IEnumerator>(); stack.Push(Run());
            while (stack.Count > 0)
            {
                object next;
                try { if (!stack.Peek().MoveNext()) { stack.Pop(); continue; } next = stack.Peek().Current; }
                catch (Exception e) { results.Add("FAIL " + e); break; }
                if (next is IEnumerator nested && !(next is CustomYieldInstruction)) { stack.Push(nested); continue; }
                yield return next;
            }
            Restore();
            File.WriteAllLines(Dir + "results.txt", results);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit(results.Any(r => r.StartsWith("FAIL")) ? 1 : 0);
#endif
        }
        void Check(bool condition, string label) { if (!condition) throw new Exception(label); results.Add("PASS " + label); }
        IEnumerator Load(string scene)
        {
            Time.timeScale = 1; SceneManager.LoadScene(scene); yield return new WaitForSecondsRealtime(1.7f);
            Check(FindObjectsOfType<AternaAudio>().Length == 1, scene + " has one persistent director");
            Check(FindObjectsOfType<AudioListener>().Count(a => a.enabled) == 1, scene + " has exactly one active listener");
            capture = FindObjectOfType<AudioListener>().gameObject.AddComponent<AternaAudioCapture>();
        }
        IEnumerator Measure(string name, float duration, bool audible)
        {
            capture.Begin(duration); yield return new WaitForSecondsRealtime(duration + .12f);
            var signal = capture.Measure();
            results.Add($"MEASURE {name}: RMS={signal.x:F6} peak={signal.y:F5} samples={signal.z}");
            Check(signal.z > 4000, name + " receives real DSP samples");
            Check(audible ? signal.x > .0003f : signal.y < .00001f, name + (audible ? " has audible output" : " is silent"));
            Check(signal.y < .98f, name + " has no clipped samples");
            capture.Save(Dir + name + ".wav");
        }
        IEnumerator Run()
        {
            audioSystem = AternaAudio.Instance;
            Check(audioSystem && audioSystem.Bank, "Audio bootstraps with its bank");
            Check(audioSystem.Bank.cues.Length == Enum.GetValues(typeof(SoundCue)).Length, "Every sound event has an assigned cue");
            foreach (var cue in audioSystem.Bank.cues)
            {
                Check(cue.clips.Length > 0 && cue.clips.All(c => c && c.loadState == AudioDataLoadState.Loaded), cue.id + " clips are ready");
                Check(cue.calibration.Length == cue.clips.Length && cue.calibration.All(g => g > 0), cue.id + " variants have calibrated gain");
            }
            AudioListener.volume = 1;
            yield return Load("Menu"); Check(audioSystem.MusicName == "Menu", "Menu selects ambient music");
            yield return Measure("menu", 5, true);
            foreach (var selectable in FindObjectsOfType<Selectable>(true)) Check(selectable.GetComponent<AternaUISound>(), selectable.name + " has UI audio");
            var button = FindObjectsOfType<Button>().First(b => b.IsInteractable());
            int played = audioSystem.PlayedCount;
            ExecuteEvents.Execute(button.gameObject, new PointerEventData(EventSystem.current), ExecuteEvents.pointerEnterHandler);
            Check(audioSystem.PlayedCount > played && audioSystem.LastCue == SoundCue.Hover, "Pointer hover produces sound");
            var controller = FindObjectOfType<SettingsMenuController>(true); controller.OpenSettings();
            var slider = FindObjectsOfType<Slider>().First(s => s.name == "AudioSlider");
            slider.value = 0; yield return new WaitForSecondsRealtime(.25f);
            yield return Measure("muted", .6f, false);
            controller.ExitSettings(); controller.DiscardAndExit(); yield return new WaitForSecondsRealtime(.3f);
            Check(Mathf.Abs(AudioListener.volume - settings.volume) < .001f, "Discard restores saved master volume");
            AudioListener.volume = 1;
            yield return Load("Map"); Check(audioSystem.MusicName == "Menu", "Map keeps the menu theme");
            yield return Load("ChoiseCharacter"); Check(audioSystem.MusicName == "Menu", "Character selection keeps the menu theme");
            PlayerPrefs.DeleteKey(AramaProgress.SaveKey); AramaProgress.Reload();
            yield return Load("Traning"); Check(audioSystem.MusicName == "Forest", "Training selects exploration music");
            yield return Measure("training", 4, true);
            var pause = FindObjectOfType<PauseMenuController>(true);
            float normal = audioSystem.MusicGain; pause.PauseGame(); yield return new WaitForSecondsRealtime(.7f);
            Check(audioSystem.WorldPaused && audioSystem.MusicGain < normal * .4f, "Pause stops world voices and ducks music");
            Check(!AternaAudio.Play(SoundCue.Sword) && AternaAudio.Play(SoundCue.Click), "Gameplay sounds blocked and interface audible on pause");
            yield return Measure("pause", 2, true); pause.ResumeGame(); yield return new WaitForSecondsRealtime(.6f);
            Check(!audioSystem.WorldPaused && audioSystem.MusicGain > normal * .9f, "Resume restores normal music gain");
            yield return Load("Arama");
            var player = GameObject.FindGameObjectWithTag("Player"); var health = player.GetComponent<Health>();
            player.GetComponent<PlayerController>().enabled = false; health.CanTakeDamage = false;
            var body = player.GetComponent<Rigidbody2D>(); body.bodyType = RigidbodyType2D.Kinematic; body.velocity = Vector2.zero;
            foreach (var enemy in FindObjectsOfType<AramaEnemy>()) enemy.enabled = false;
            var boss = FindObjectOfType<AramaBoss>(); Check(boss && !boss.IsEngaged && audioSystem.MusicName == "Forest", "Arama starts in exploration music");
            Check(!AternaAudio.At(SoundCue.TrapRise, player.transform.position + Vector3.right * 100), "Distant traps are inaudible");
            var forestSource = audioSystem.GetComponentsInChildren<AudioSource>().First(s => s.isPlaying && s.clip == audioSystem.Bank.explorationMusic);
            forestSource.time = forestSource.clip.length - .8f; yield return new WaitForSecondsRealtime(1.7f);
            Check(audioSystem.GetComponentsInChildren<AudioSource>().Any(s => s.isPlaying && s.clip == audioSystem.Bank.explorationMusic && s.time < 3), "Exploration overlaps into its next loop");
            Check(audioSystem.GetComponentsInChildren<AudioSource>().Count(s => s.isPlaying && s.loop) <= 2, "Music loop does not accumulate sources");
            // Real attack entry point, not a standalone audio demonstration.
            played = audioSystem.PlayedCount;
            typeof(PlayerCombat).GetMethod("TryAttack", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(player.GetComponent<PlayerCombat>(), null);
            Check(audioSystem.PlayedCount > played && audioSystem.LastCue == SoundCue.Sword, "Sword attack starts its sound");
            yield return new WaitForSecondsRealtime(.8f);
            capture.Begin(9);
            foreach (var id in new[]{SoundCue.Step,SoundCue.Jump,SoundCue.Land,SoundCue.Sword,SoundCue.Hit,SoundCue.ThornFire,SoundCue.Grapple,SoundCue.Pickup,SoundCue.Upgrade})
            { Check(AternaAudio.At(id, player.transform.position), id + " plays in the game mix"); yield return new WaitForSecondsRealtime(.7f); }
            yield return new WaitForSecondsRealtime(2.8f); var mix = capture.Measure(); capture.Save(Dir + "effects.wav");
            Check(mix.x > .0003f && mix.y < .98f, "Exploration and effects mix has output and headroom");
            health.CanTakeDamage = true; played = audioSystem.PlayedCount; health.TakeDamage(1);
            Check(audioSystem.PlayedCount > played && audioSystem.LastCue == SoundCue.PlayerHurt, "Real player damage plays hurt sound"); health.CanTakeDamage = false;
            player.transform.position = new Vector3(190, -3.5f); body.position = player.transform.position; Physics2D.SyncTransforms();
            yield return new WaitForSecondsRealtime(1.8f);
            Check(boss.IsEngaged && audioSystem.MusicName == "Boss", "Entering arena crossfades to boss music");
            yield return Measure("boss", 6, true);
            played = audioSystem.PlayedCount; boss.GetComponent<Health>().TakeDamage(10000);
            Check(boss.IsDefeated && audioSystem.PlayedCount >= played + 1 && audioSystem.LastCue == SoundCue.BossDeath, "Mini-boss defeat plays its cue without a level-completion cue");
            yield return new WaitForSecondsRealtime(1.6f);
            Check(audioSystem.MusicName == "Forest" && !audioSystem.WorldPaused, "Mini-boss defeat keeps exploration music and gameplay active");
            yield return Measure("victory", 3, true);
            FindObjectOfType<AramaEndUI>().Primary();
            yield return Load("Arama"); Check(audioSystem.MusicName == "Forest", "Saved defeated boss never restarts boss music");
            player = GameObject.FindGameObjectWithTag("Player"); played = audioSystem.PlayedCount; player.GetComponent<Health>().TakeDamage(10000);
            Check(audioSystem.PlayedCount > played && audioSystem.LastCue == SoundCue.PlayerDeath, "Actual player death produces its sound");
            yield return new WaitForSecondsRealtime(1.6f); Check(audioSystem.MusicGain < audioSystem.Bank.explorationGain * .2f, "Game Over lowers soundtrack");
            yield return Load("Menu"); Check(audioSystem.MusicName == "Menu", "Return to Menu restores its soundtrack");
        }
        void Restore()
        {
            if (restored || settings == null) return; restored = true;
            if (hadProgress) PlayerPrefs.SetString(AramaProgress.SaveKey, progress); else PlayerPrefs.DeleteKey(AramaProgress.SaveKey);
            PlayerPrefs.Save(); AramaProgress.Reload(); GameSettings.CancelPreview(); AudioListener.volume = listenerVolume; Time.timeScale = 1;
        }
        void OnDestroy() { Restore(); }
        void OnApplicationQuit() { Restore(); }
    }
}
#endif
