using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class TimedSceneChanger : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI timerText;
    [SerializeField] private float delay = 10f;
    [SerializeField] private string nextSceneName = "Map";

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
        StartCoroutine(Countdown());
    }

    private IEnumerator Countdown()
    {
        float timeRemaining = Mathf.Max(0f, delay);

        while (timeRemaining > 0f)
        {
            if (timerText != null)
            { countdownValue = Mathf.CeilToInt(timeRemaining); RefreshLanguage(GameSettings.RuntimeLanguage); }

            yield return new WaitForSecondsRealtime(1f);
            timeRemaining -= 1f;
        }

        SceneManager.LoadScene(nextSceneName);
    }
}
