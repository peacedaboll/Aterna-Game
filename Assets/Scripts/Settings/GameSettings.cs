using System;
using System.Collections.Generic;
using UnityEngine;

public enum GameLanguage
{
    Russian = 0,
    English = 1
}

[Serializable]
public sealed class SettingsData
{
    public GameDifficulty difficulty;
    public int resolutionIndex;
    public bool windowed;
    public float volume;
    public GameLanguage language;

    public SettingsData Clone()
    {
        return new SettingsData
        {
            difficulty = difficulty,
            resolutionIndex = resolutionIndex,
            windowed = windowed,
            volume = volume,
            language = language
        };
    }
}

public static class GameSettings
{
    private static readonly Vector2Int[] FallbackResolutions =
    {
        new Vector2Int(1920, 1080),
        new Vector2Int(1600, 900),
        new Vector2Int(1366, 768),
        new Vector2Int(1280, 720),
        new Vector2Int(1024, 768)
    };

    private const string ResolutionKey = "Settings.Resolution";
    private const string ResolutionWidthKey = "Settings.ResolutionWidth";
    private const string ResolutionHeightKey = "Settings.ResolutionHeight";
    private const string WindowedKey = "Settings.Windowed";
    private const string VolumeKey = "Settings.Volume";
    private const string LanguageKey = "Settings.Language";

    private static readonly List<Vector2Int> availableResolutions = new List<Vector2Int>();
    private static bool initialized;
    private static SettingsData applied;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession() { initialized=false; applied=null; availableResolutions.Clear(); }
    private static GameLanguage runtimeLanguage;
    public static GameLanguage RuntimeLanguage { get { Initialize(); return runtimeLanguage; } }
    public static event Action<Vector2Int, bool> DisplayApplied;
    public static void PreviewLanguage(GameLanguage value) { Initialize(); runtimeLanguage = value; LanguageChanged?.Invoke(value); }
    public static void PreviewVolume(float value) { AudioListener.volume = Mathf.Clamp01(value); }
    public static void PreviewSettings(SettingsData settings)
    {
        Initialize();
        var preview = Normalize(settings);
        runtimeLanguage = preview.language;
        ApplyRuntime(preview);
        LanguageChanged?.Invoke(runtimeLanguage);
    }
    public static void CancelPreview() { Initialize(); PreviewSettings(current); }
    public static void ReloadFromPreferences()
    {
        initialized = false;
        applied = null;
        Initialize();
    }

    private static SettingsData current = new SettingsData
    {
        resolutionIndex = 0,
        windowed = false,
        volume = 1f,
        language = GameLanguage.Russian
    };

    public static GameDifficulty RuntimeDifficulty {get {Initialize();return current.difficulty;}}
    public static event Action<GameLanguage> LanguageChanged;

    public static SettingsData Current
    {
        get
        {
            Initialize();
            return current.Clone();
        }
    }

    public static int ResolutionCount
    {
        get
        {
            Initialize();
            return availableResolutions.Count;
        }
    }

    public static Vector2Int GetResolution(int index)
    {
        Initialize();
        if (availableResolutions.Count == 0)
            return new Vector2Int(1920, 1080);

        index = Mathf.Clamp(index, 0, availableResolutions.Count - 1);
        return availableResolutions[index];
    }

    public static void Initialize()
    {
        if (initialized)
            return;

        BuildResolutionList();

        int resolutionIndex = 0;
        if (PlayerPrefs.HasKey(ResolutionWidthKey) && PlayerPrefs.HasKey(ResolutionHeightKey))
        {
            Vector2Int savedResolution = new Vector2Int(
                PlayerPrefs.GetInt(ResolutionWidthKey),
                PlayerPrefs.GetInt(ResolutionHeightKey));
            resolutionIndex = FindClosestResolution(savedResolution);
        }
        else if (PlayerPrefs.HasKey(ResolutionKey))
        {
            // Migrate the old saved index from the original fixed list.
            int oldIndex = Mathf.Clamp(
                PlayerPrefs.GetInt(ResolutionKey), 0, FallbackResolutions.Length - 1);
            resolutionIndex = FindClosestResolution(FallbackResolutions[oldIndex]);
        }
        else
        {
            resolutionIndex = FindClosestResolution(
                new Vector2Int(Screen.currentResolution.width, Screen.currentResolution.height));
        }

        int languageIndex = PlayerPrefs.GetInt(LanguageKey, 0);
        current = Normalize(new SettingsData
        {
            resolutionIndex = resolutionIndex,
            difficulty = (GameDifficulty)Mathf.Clamp(PlayerPrefs.GetInt("Settings.Difficulty",0),0,2),
            windowed = PlayerPrefs.GetInt(WindowedKey, 0) == 1,
            volume = PlayerPrefs.GetFloat(VolumeKey, 1f),
            language = languageIndex == (int)GameLanguage.English
                ? GameLanguage.English
                : GameLanguage.Russian
        });

        initialized = true;
        runtimeLanguage = current.language;
        ApplyRuntime(current);
        LanguageChanged?.Invoke(current.language);
    }

    public static void SaveAndApply(SettingsData settings, bool persistImmediately = true)
    {
        Initialize();

        if (settings == null)
        {
            Debug.LogError("GameSettings: settings data is null.");
            return;
        }

        current = Normalize(settings);
        runtimeLanguage = current.language;
        ApplyRuntime(current);

        Vector2Int resolution = GetResolution(current.resolutionIndex);
        PlayerPrefs.SetInt(ResolutionKey, current.resolutionIndex);
        PlayerPrefs.SetInt(ResolutionWidthKey, resolution.x);
        PlayerPrefs.SetInt(ResolutionHeightKey, resolution.y);
        PlayerPrefs.SetInt(WindowedKey, current.windowed ? 1 : 0);
        PlayerPrefs.SetFloat(VolumeKey, current.volume);
        PlayerPrefs.SetInt(LanguageKey, (int)current.language);
        PlayerPrefs.SetInt("Settings.Difficulty",(int)current.difficulty);
        if (persistImmediately) PlayerPrefs.Save();

        LanguageChanged?.Invoke(current.language);
    }

    private static void BuildResolutionList()
    {
        availableResolutions.Clear();

        Resolution[] supported = Screen.resolutions;
        for (int i = 0; i < supported.Length; i++)
        {
            Vector2Int size = new Vector2Int(supported[i].width, supported[i].height);
            if (size.x >= 800 && size.y >= 600 && !availableResolutions.Contains(size))
                availableResolutions.Add(size);
        }

        Vector2Int currentSize = new Vector2Int(
            Screen.currentResolution.width, Screen.currentResolution.height);
        if (currentSize.x >= 800 && currentSize.y >= 600 && !availableResolutions.Contains(currentSize))
            availableResolutions.Add(currentSize);

        foreach (var size in FallbackResolutions) if (!availableResolutions.Contains(size)) availableResolutions.Add(size);

        availableResolutions.Sort((a, b) =>
        {
            int widthOrder = b.x.CompareTo(a.x);
            return widthOrder != 0 ? widthOrder : b.y.CompareTo(a.y);
        });
    }

    private static int FindClosestResolution(Vector2Int requested)
    {
        if (availableResolutions.Count == 0)
            return 0;

        for (int i = 0; i < availableResolutions.Count; i++)
        {
            if (availableResolutions[i] == requested)
                return i;
        }

        int bestIndex = 0;
        long bestDistance = long.MaxValue;
        for (int i = 0; i < availableResolutions.Count; i++)
        {
            Vector2Int candidate = availableResolutions[i];
            long widthDifference = candidate.x - requested.x;
            long heightDifference = candidate.y - requested.y;
            long distance = widthDifference * widthDifference + heightDifference * heightDifference;
            if (distance < bestDistance)
            {
                bestDistance = distance;
                bestIndex = i;
            }
        }

        return bestIndex;
    }

    private static SettingsData Normalize(SettingsData data)
    {
        return new SettingsData
        {
            difficulty = (GameDifficulty)Mathf.Clamp((int)data.difficulty,0,2),
            resolutionIndex = Mathf.Clamp(data.resolutionIndex, 0, availableResolutions.Count - 1),
            windowed = data.windowed,
            volume = Mathf.Clamp01(data.volume),
            language = data.language == GameLanguage.English
                ? GameLanguage.English
                : GameLanguage.Russian
        };
    }

    private static void ApplyRuntime(SettingsData settings)
    {
        Vector2Int resolution = GetResolution(settings.resolutionIndex);
        FullScreenMode mode = settings.windowed
            ? FullScreenMode.Windowed
            : FullScreenMode.FullScreenWindow;

        bool displayChanged = applied == null || applied.resolutionIndex != settings.resolutionIndex || applied.windowed != settings.windowed;
        if (displayChanged) Screen.SetResolution(resolution.x, resolution.y, mode);
        AudioListener.volume = settings.volume;
        applied = settings.Clone();
        if (displayChanged) DisplayApplied?.Invoke(resolution, settings.windowed);
    }
}
