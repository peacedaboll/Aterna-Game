using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneDelayLoader : MonoBehaviour
{
    [Header("Loading UI")]
    [SerializeField] private TextMeshProUGUI timerText;
    [SerializeField] private string textPrefix = "Загрузка уровня через: ";

    [Header("Loading settings")]
    [SerializeField] private float delayBeforeLoad = 10f;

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
                timerText.text = textPrefix + Mathf.CeilToInt(timeRemaining);

            yield return new WaitForSecondsRealtime(1f);
            timeRemaining -= 1f;
        }

        if (timerText != null)
            timerText.text = "Загрузка...";

        if (!Application.CanStreamedLevelBeLoaded(target))
        {
            Debug.LogError($"SceneDelayLoader: сцена '{target}' не найдена или не добавлена в Build Settings.");
            if (timerText != null)
                timerText.text = "Ошибка загрузки уровня";
            yield break;
        }

        SceneManager.LoadScene(target);
    }
}