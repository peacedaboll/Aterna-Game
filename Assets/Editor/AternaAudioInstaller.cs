using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Aterna.Audio;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class AternaAudioInstaller
{
    const string Dir = "Temp/AudioReview/";
    static AternaAudioInstaller() { EditorApplication.update += Tick; }
    static void Tick()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode || !File.Exists(Dir + "install.request")) return;
        File.Delete(Dir + "install.request");
        try { Install(); File.WriteAllText(Dir + "install.result", "PASS audio imported and bank installed"); }
        catch (Exception e) { File.WriteAllText(Dir + "install.result", e.ToString()); Debug.LogException(e); }
    }

    [MenuItem("Tools/Aterna/Install audio")]
    public static void Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode first.");
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        Directory.CreateDirectory("docs/audio");
        var measurements = new Dictionary<AudioClip, Vector2>();
        var report = new List<string> { "Clip | duration | channels | peak | active RMS | calibration" };
        var paths = AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Resources/Audio" }).Select(AssetDatabase.GUIDToAssetPath).ToArray();
        foreach (var path in paths)
        {
            var importer = (AudioImporter)AssetImporter.GetAtPath(path);
            var settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = AudioCompressionFormat.PCM;
            settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            importer.forceToMono = path.Contains("/SFX/");
            settings.preloadAudioData = true; importer.loadInBackground = false;
            importer.defaultSampleSettings = settings; importer.SaveAndReimport();
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path); clip.LoadAudioData();
            var data = new float[clip.samples * clip.channels];
            if (!clip.GetData(data, 0)) throw new InvalidOperationException("Cannot decode " + path);
            float peak = 0; double sum = 0, total = 0; int active = 0;
            foreach (float sample in data)
            {
                float v = Mathf.Abs(sample); peak = Mathf.Max(peak, v); total += sample * sample;
                if (v > .003f) { sum += sample * sample; active++; }
            }
            float rms = active > 0 ? (float)Math.Sqrt(sum / active) : 0;
            if (peak < .005f || rms <= 0) throw new InvalidOperationException("Silent asset " + path);
            float calibration = Mathf.Min(2.5f, .8f / peak, .16f / rms);
            measurements[clip] = new Vector2((float)Math.Sqrt(total / data.Length), calibration);
            report.Add($"{path} | {clip.length:F2}s | {clip.channels} | {peak:F4} | {rms:F4} | {calibration:F3}");
            if (path.Contains("/Music/"))
            {
                var envelopes = new List<string>();
                for (int second = Mathf.Max(0, (int)clip.length - 12); second < (int)clip.length; second++)
                {
                    double energy = 0; int start = second * clip.frequency * clip.channels;
                    int end = Mathf.Min(data.Length, start + clip.frequency * clip.channels);
                    for (int i = start; i < end; i++) energy += data[i] * data[i];
                    envelopes.Add(second + "s=" + Math.Sqrt(energy / (end - start)).ToString("F4"));
                }
                report.Add("Tail RMS: " + string.Join(", ", envelopes));
            }
        }
        const string bankPath = "Assets/Resources/Audio/AternaAudioBank.asset";
        var bank = AssetDatabase.LoadAssetAtPath<AternaAudioBank>(bankPath);
        bool created = !bank;
        if (!bank) { bank = ScriptableObject.CreateInstance<AternaAudioBank>(); AssetDatabase.CreateAsset(bank, bankPath); }
        bank.menuMusic = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Resources/Audio/Music/Menu.ogg");
        bank.explorationMusic = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Resources/Audio/Music/Forest.mp3");
        bank.bossMusic = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Resources/Audio/Music/Boss.ogg");
        // Match average soundtrack level; leave headroom for simultaneous combat effects.
        if (created)
        {
            bank.menuGain = Mathf.Min(.55f, .035f / measurements[bank.menuMusic].x);
            bank.explorationGain = Mathf.Min(.55f, .032f / measurements[bank.explorationMusic].x);
            bank.bossGain = Mathf.Min(.55f, .038f / measurements[bank.bossMusic].x);
        }
        var cues = new List<AternaAudioBank.Cue>();
        Action<SoundCue, float, float, bool, string[], Vector2> add = (id, gain, interval, ui, names, pitch) =>
        {
            var clips = names.Select(n => AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Resources/Audio/SFX/" + n + ".ogg")).ToArray();
            if (clips.Any(c => !c)) throw new InvalidOperationException("Missing clip for " + id);
            cues.Add(new AternaAudioBank.Cue { id = id, gain = gain, minimumInterval = interval, ui = ui, clips = clips, calibration = clips.Select(c => measurements[c].y).ToArray(), pitch = pitch });
        };
        var natural = new Vector2(.95f, 1.05f);
        add(SoundCue.Hover, .08f, .08f, true, new[]{"beltHandle1"}, new Vector2(1.12f,1.12f));
        add(SoundCue.Click, .28f, .06f, true, new[]{"metalClick"}, Vector2.one);
        add(SoundCue.Adjust, .1f, .12f, true, new[]{"metalClick"}, new Vector2(1.2f,1.2f));
        add(SoundCue.Pause, .2f, .2f, true, new[]{"bookOpen"}, Vector2.one);
        add(SoundCue.Resume, .18f, .2f, true, new[]{"bookClose"}, Vector2.one);
        add(SoundCue.Step, .30f, .12f, false, new[]{"footstep00","footstep02","footstep04","footstep06"}, natural);
        add(SoundCue.Jump, .25f, .15f, false, new[]{"cloth1","cloth2"}, natural);
        add(SoundCue.Land, .45f, .15f, false, new[]{"footstep04","footstep06"}, new Vector2(.8f,.9f));
        add(SoundCue.Sword, .48f, .15f, false, new[]{"knifeSlice","knifeSlice2"}, new Vector2(.85f,.98f));
        add(SoundCue.Hit, .45f, .04f, false, new[]{"chop"}, natural);
        add(SoundCue.PlayerHurt, .42f, .1f, false, new[]{"chop"}, new Vector2(.7f,.8f));
        add(SoundCue.PlayerDeath, .5f, .5f, true, new[]{"stones_02"}, new Vector2(.65f,.65f));
        add(SoundCue.EnemyHurt, .22f, .12f, false, new[]{"creature_hurt_01"}, natural);
        add(SoundCue.EnemyDeath, .32f, .08f, false, new[]{"creature_die_01"}, natural);
        add(SoundCue.WispAttack, .22f, .25f, false, new[]{"spell_01"}, new Vector2(1.15f,1.2f));
        add(SoundCue.CrawlerAttack, .25f, .25f, false, new[]{"bug_01"}, natural);
        add(SoundCue.ThornFire, .44f, .15f, false, new[]{"wood_01","wood_03"}, new Vector2(1.12f,1.22f));
        add(SoundCue.ThornHit, .25f, .04f, false, new[]{"wood_01"}, natural);
        add(SoundCue.Grapple, .4f, .2f, false, new[]{"chain_01"}, natural);
        add(SoundCue.Equip, .22f, .12f, false, new[]{"blade_01"}, natural);
        add(SoundCue.Pickup, .4f, .12f, true, new[]{"item_gem_01"}, Vector2.one);
        add(SoundCue.Upgrade, .5f, .3f, true, new[]{"item_gem_02"}, new Vector2(.85f,.85f));
        add(SoundCue.Checkpoint, .3f, 1f, true, new[]{"item_gem_01"}, new Vector2(.8f,.8f));
        add(SoundCue.TrapWarning, .25f, .2f, false, new[]{"creak1","creak2"}, natural);
        add(SoundCue.TrapRise, .38f, .12f, false, new[]{"wood_03"}, new Vector2(.8f,.9f));
        add(SoundCue.Crumble, .45f, .12f, false, new[]{"stones_01"}, natural);
        add(SoundCue.Break, .45f, .08f, false, new[]{"wood_01"}, new Vector2(.7f,.8f));
        add(SoundCue.Gate, .4f, .5f, false, new[]{"doorClose_1"}, new Vector2(.65f,.65f));
        add(SoundCue.BossWarning, .38f, .4f, false, new[]{"monster_03"}, new Vector2(.75f,.8f));
        add(SoundCue.BossStrike, .6f, .3f, false, new[]{"stones_02"}, new Vector2(.7f,.7f));
        add(SoundCue.BossWave, .5f, .3f, false, new[]{"spell_01"}, new Vector2(.6f,.65f));
        add(SoundCue.BossDeath, .48f, 1f, true, new[]{"creature_roar_02"}, new Vector2(.65f,.65f));
        add(SoundCue.Victory, .48f, 1f, true, new[]{"item_gem_02"}, Vector2.one);
        // Reinstall updates calibration and adds new cues while preserving manual mix choices.
        if (!created && bank.cues != null)
            foreach (var cue in cues)
            {
                var old = bank.cues.FirstOrDefault(c => c.id == cue.id);
                if (old != null) { cue.gain = old.gain; cue.pitch = old.pitch; }
            }
        bank.cues = cues.ToArray(); EditorUtility.SetDirty(bank); AssetDatabase.SaveAssets();
        foreach (var path in paths.Where(p => p.Contains("/Music/")))
        {
            var importer = (AudioImporter)AssetImporter.GetAtPath(path); var settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.Streaming; settings.compressionFormat = AudioCompressionFormat.Vorbis; settings.quality = .8f;
            settings.preloadAudioData = false; importer.defaultSampleSettings = settings; importer.loadInBackground = true; importer.SaveAndReimport();
        }
        report.Add($"Mix: Menu={bank.menuGain:F3}; Forest={bank.explorationGain:F3}; Boss={bank.bossGain:F3}");
        File.WriteAllLines("docs/audio/asset-analysis.txt", report);
        Debug.Log("Aterna audio installed: 3 music tracks, " + cues.Count + " cues.");
    }
}
