using System.Collections.Generic;
using Aterna.Arama;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace Aterna.Audio
{
    // One persistent mixer for every entry scene. No scene references or extra AudioListeners.
    [DefaultExecutionOrder(-500)]
    public sealed class AternaAudio : MonoBehaviour
    {
        public static AternaAudio Instance { get; private set; }
        public AternaAudioBank Bank { get; private set; }
        public string MusicName => music[current].clip ? music[current].clip.name : "";
        public float MusicGain => music[current].volume;
        public bool WorldPaused { get; private set; }
        public int PlayedCount { get; private set; }
        public SoundCue LastCue { get; private set; }
        public int ActiveWorldVoices
        {
            get { int n = 0; foreach (var voice in world) if (voice.isPlaying) n++; return n; }
        }

        AudioSource[] music, world, ui;
        readonly Dictionary<SoundCue, AternaAudioBank.Cue> cues = new Dictionary<SoundCue, AternaAudioBank.Cue>();
        readonly Dictionary<SoundCue, float> lastPlay = new Dictionary<SoundCue, float>();
        readonly Dictionary<SoundCue, int> lastVariant = new Dictionary<SoundCue, int>();
        int current;
        float fade = 1, targetGain, previousGain, duck = 1, nextBind;
        AramaBoss boss;
        AramaFinalBoss finalBoss; VesperEncounter vesper; Aterna.Batava.SluiceWarden warden;
        Aterna.Batava.BatavaBoss[] batavaBosses;ClockBoss[] clockBosses;FinalEncounter[] finalEncounters;
        Health player;
        AramaEndUI ending;
        string sceneName;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatic() { Instance = null; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Bootstrap()
        {
            if (!Instance) new GameObject("Aterna Audio").AddComponent<AternaAudio>();
        }

        void Awake()
        {
            if (Instance && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            Bank = Resources.Load<AternaAudioBank>("Audio/AternaAudioBank");
            if (!Bank) { Debug.LogError("Aterna audio bank is missing."); enabled = false; return; }
            foreach (var cue in Bank.cues) cues[cue.id] = cue;
            music = CreateSources("Music", 2, true, 0);
            world = CreateSources("World", 16, false, 100);
            ui = CreateSources("Interface", 4, false, 20);
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        AudioSource[] CreateSources(string label, int count, bool loop, int priority)
        {
            var result = new AudioSource[count];
            for (int i = 0; i < count; i++)
            {
                var child = new GameObject(label + " " + (i + 1)); child.transform.SetParent(transform);
                var source = child.AddComponent<AudioSource>();
                source.playOnAwake = false; source.loop = loop; source.spatialBlend = 0;
                source.priority = priority; source.volume = 0; source.dopplerLevel = 0;
                result[i] = source;
            }
            return result;
        }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            foreach (var voice in world) voice.Stop();
            WorldPaused = false; lastPlay.Clear();
            sceneName = scene.name;
            boss = FindObjectOfType<AramaBoss>();
            finalBoss = FindObjectOfType<AramaFinalBoss>(); vesper=FindObjectOfType<VesperEncounter>();warden=FindObjectOfType<Aterna.Batava.SluiceWarden>();
            batavaBosses = FindObjectsOfType<Aterna.Batava.BatavaBoss>();clockBosses=FindObjectsOfType<ClockBoss>();finalEncounters=FindObjectsOfType<FinalEncounter>();
            ending = FindObjectOfType<AramaEndUI>(true);
            player = null;
            foreach (var candidate in GameObject.FindGameObjectsWithTag("Player"))
                if (candidate.scene == scene) { player = candidate.GetComponent<Health>(); break; }
            BindInterface();
            UpdateMusic();
        }

        void BindInterface()
        {
            foreach (var control in FindObjectsOfType<Selectable>(true))
                if (!control.GetComponent<AternaUISound>()) control.gameObject.AddComponent<AternaUISound>();
        }

        void Update()
        {
            if (!Bank) return;
            // Run before EventSystem: a submit callback can immediately unload its button's scene.
            if (Input.GetButtonDown("Submit") && EventSystem.current && EventSystem.current.currentSelectedGameObject)
            {
                var selected = EventSystem.current.currentSelectedGameObject.GetComponent<Selectable>();
                if (selected && selected.IsActive() && selected.IsInteractable()) Play(SoundCue.Click);
            }
            // Include controls created by dropdown templates or runtime panels.
            if (Time.unscaledTime >= nextBind) { nextBind = Time.unscaledTime + 1; BindInterface(); }
            bool paused = Time.timeScale <= 0;
            if (paused != WorldPaused)
            {
                WorldPaused = paused;
                foreach (var voice in world) { if (paused) voice.Pause(); else voice.UnPause(); }
            }
            UpdateMusic();
            float desiredDuck = player && player.IsDead ? .12f : ending && ending.IsOpen ? .3f : paused ? .28f : 1f;
            duck = Mathf.MoveTowards(duck, desiredDuck, Time.unscaledDeltaTime * 1.8f);
            fade = Mathf.Min(1, fade + Time.unscaledDeltaTime / Mathf.Max(.1f, Bank.crossfadeSeconds));
            // Linear complementary gains avoid a volume bump during crossfades.
            music[current].volume = targetGain * fade * duck;
            music[1 - current].volume = previousGain * (1 - fade) * duck;
            if (fade >= 1 && music[1 - current].isPlaying) music[1 - current].Stop();
        }

        void UpdateMusic()
        {
            bool gameplay = sceneName == "Arama" || sceneName == "Traning" || sceneName == "Batava" || sceneName == "CTown" || sceneName=="ZeroHour";
            bool fight = (clockBosses!=null&&System.Array.Exists(clockBosses,b=>b&&b.Engaged)||finalEncounters!=null&&System.Array.Exists(finalEncounters,b=>b&&b.Engaged&&!b.Finished)||vesper&&vesper.Engaged||warden&&warden.Engaged||boss && boss.IsEngaged && !boss.IsDefeated || finalBoss && finalBoss.IsEngaged && !finalBoss.IsDefeated || batavaBosses!=null&&System.Array.Exists(batavaBosses,b=>b&&b.Engaged&&!b.Finished)) && (!player || !player.IsDead);
            var clip = fight ? Bank.bossMusic : gameplay ? Bank.explorationMusic : Bank.menuMusic;
            if(fight){var main=finalEncounters!=null?System.Array.Find(finalEncounters,b=>b&&b.kind==3&&b.Engaged):null;var special=DistinctEncounterAudio.Music(main,vesper);if(special)clip=special;}float gain = fight ? Bank.bossGain : gameplay ? Bank.explorationGain : Bank.menuGain;
            if (music[current].clip == clip)
            {
                targetGain = gain;
                // This exploration recording is not supplied as a seamless loop.
                // Overlap its tail with the next start instead of exposing an MP3 seam.
                if (clip != Bank.explorationMusic || fade < 1 || !music[current].isPlaying || music[current].time < clip.length - Bank.crossfadeSeconds) return;
            }
            // Cancel any older fade, retaining the current source at its actual gain.
            music[1 - current].Stop();
            previousGain = duck > .001f ? music[current].volume / duck : 0;
            current = 1 - current; targetGain = gain; fade = 0;
            music[current].clip = clip; music[current].volume = 0;
            if (clip) music[current].Play();
        }

        public static bool Play(SoundCue id) => Instance && Instance.PlayCue(id, null);
        public static bool At(SoundCue id, Vector3 position) => Instance && Instance.PlayCue(id, position);

        bool PlayCue(SoundCue id, Vector3? position)
        {
            if (!Bank || !cues.TryGetValue(id, out var cue) || cue.clips == null || cue.clips.Length == 0) return false;
            if (!cue.ui && Time.timeScale <= 0) return false;
            float now = Time.unscaledTime;
            if (lastPlay.TryGetValue(id, out float previous) && now - previous < cue.minimumInterval) return false;
            float attenuation = 1, pan = 0;
            if (position.HasValue)
            {
                var center = player ? player.transform.position : Camera.main ? Camera.main.transform.position : Vector3.zero;
                float distance = Vector2.Distance(position.Value, center);
                attenuation = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(4, 19, distance));
                if (attenuation <= .001f) return false;
                pan = Mathf.Clamp((position.Value.x - center.x) / 15, -.65f, .65f);
            }
            var pool = cue.ui ? ui : world;
            AudioSource voice = null;
            foreach (var candidate in pool) if (!candidate.isPlaying) { voice = candidate; break; }
            // A crowded fight never interrupts an existing important sound.
            if (!voice) return false;
            int variant = Random.Range(0, cue.clips.Length);
            if (cue.clips.Length > 1 && lastVariant.TryGetValue(id, out int last) && variant == last) variant = (variant + 1) % cue.clips.Length;
            voice.clip = cue.clips[variant]; if (!voice.clip) return false;
            voice.pitch = Random.Range(cue.pitch.x, cue.pitch.y);
            float calibration = cue.calibration != null && variant < cue.calibration.Length ? cue.calibration[variant] : 1;
            voice.volume = Mathf.Clamp01(cue.gain * calibration * attenuation); voice.panStereo = pan;
            voice.Play(); lastPlay[id] = now; lastVariant[id] = variant;
            LastCue = id; PlayedCount++;
            return true;
        }

        void OnDestroy()
        {
            if (Instance != this) return;
            SceneManager.sceneLoaded -= OnSceneLoaded; Instance = null;
        }
    }
}

