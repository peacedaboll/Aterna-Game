using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneDelayLoader : MonoBehaviour
{
    [Header("Loading UI")]
    [SerializeField] private TextMeshProUGUI timerText;

    [Header("Loading settings")]
    [SerializeField] private float delayBeforeLoad = 0.35f;

    [Header("Если уровень не выбран — вернуть сюда")]
    [SerializeField] private string fallbackSceneName = "Map"; // ← впиши имя своей сцены выбора уровня

    // ВАЖНО: имя должно совпадать с именем сцены в Build Settings
    // (у тебя было "LoadScene" без пробела, а в коде "Load Scene" — проверь!)
    private const string LoadingSceneName = "Load Scene";

    private static string selectedLevelScene = "";   // по умолчанию пусто

    // Вызывать с кнопки AramaMap: SceneDelayLoader.LoadSelectedScene("Arama");
    public static void LoadSelectedScene(string sceneName)
    {
        if (string.IsNullOrWhiteSpace(sceneName))
        {
            Debug.LogError("SceneDelayLoader: имя сцены не задано.");
            return;
        }

        selectedLevelScene = sceneName;
        SceneManager.LoadScene(LoadingSceneName);
    }

    private string displayKey = "loading.countdown";
    private int countdownValue;
    private void OnEnable() { GameSettings.LanguageChanged += RefreshLanguage; }
    private void OnDisable() { GameSettings.LanguageChanged -= RefreshLanguage; }
    private void RefreshLanguage(GameLanguage language)
    {
        if (timerText) timerText.text = displayKey == "loading.countdown" ? AternaLocalization.Format(displayKey, countdownValue) : AternaLocalization.Get(displayKey);
    }
    private void Start()
    {
        // Уровень не выбран — значит, мы попали сюда не с кнопки
        if (string.IsNullOrEmpty(selectedLevelScene))
        {
            Debug.LogWarning("SceneDelayLoader: уровень не выбран, возвращаемся на экран выбора.");
            SceneManager.LoadScene(fallbackSceneName);
            return;
        }

        StartCoroutine(LoadSceneAfterDelay());
    }

    private IEnumerator LoadSceneAfterDelay()
    {
        string target = selectedLevelScene;
        selectedLevelScene = ""; // сбрасываем, чтобы в следующий раз не загрузился старый выбор

        float timeRemaining = Mathf.Max(0f, delayBeforeLoad);

        while (timeRemaining > 0f)
        {
            if (timerText != null)
            { countdownValue = Mathf.CeilToInt(timeRemaining); RefreshLanguage(GameSettings.RuntimeLanguage); }

            float interval = Mathf.Min(1f,timeRemaining);
            yield return new WaitForSecondsRealtime(interval);
            timeRemaining -= interval;
        }

        if (timerText != null)
        { displayKey = "loading.wait"; RefreshLanguage(GameSettings.RuntimeLanguage); }

        if (!Application.CanStreamedLevelBeLoaded(target))
        {
            Debug.LogError($"SceneDelayLoader: сцена '{target}' не найдена или не добавлена в Build Settings.");
            if (timerText != null)
            { displayKey = "loading.error"; RefreshLanguage(GameSettings.RuntimeLanguage); }
            yield break;
        }

        var loading = SceneManager.LoadSceneAsync(target);
        while (!loading.isDone) yield return null;
    }
}
