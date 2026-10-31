using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class TimedSceneChanger : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI timerText;
    [SerializeField] private string textPrefix = "До начала: ";
    [SerializeField] private float delay = 10f;
    [SerializeField] private string nextSceneName = "Map";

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
                timerText.text = textPrefix + Mathf.CeilToInt(timeRemaining);

            yield return new WaitForSecondsRealtime(1f);
            timeRemaining -= 1f;
        }

        SceneManager.LoadScene(nextSceneName);
    }
}