using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using UnityEngine.UI;

public class TrainingManager : MonoBehaviour
{
    [Header("Tutorial UI")]
    [SerializeField] private GameObject tutorialPanel;
    [SerializeField] private TMP_Text tutorialText;

    [Header("Objective UI")]
    [SerializeField] private TMP_Text objectiveText;
    [SerializeField] private Slider progressBar;
    [SerializeField] private GameObject completionIcon;

    [Header("Settings")]
    [SerializeField] private float introDuration = 10f;
    [SerializeField] private string mapSceneName = "Map";
    [SerializeField, Min(1)] private int requiredKills = 10;

    [Header("Completion")]
    [Tooltip("Задержка перед загрузкой сцены Map после выполнения задания. 0 = мгновенно.")]
    [SerializeField, Min(0f)] private float completionDelay = 2.5f;

    private int currentKills;
    private bool trainingSkipped;
    private bool objectiveCompleted;
    private bool mapLoading;

    public int CurrentKills => currentKills;
    public int RequiredKills => requiredKills;
    public bool ObjectiveCompleted => objectiveCompleted;

    private void Start()
    {
        if (tutorialPanel != null)
            tutorialPanel.SetActive(true);

        if (tutorialText != null)
        {
            tutorialText.text =
                "A / D - движение\n" +
                "SPACE - прыжок\n" +
                "ЛКМ - атака мечом\n\n" +
                "Выполни испытания, чтобы продолжить путь.\n" +
                "L - пропустить обучение";
        }

        if (completionIcon != null)
            completionIcon.SetActive(false);

        UpdateObjectiveUI();
        Invoke(nameof(FinishIntro), introDuration);
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.L))
            SkipTraining();
    }

    private void FinishIntro()
    {
        if (trainingSkipped)
            return;

        if (tutorialText != null)
        {
            tutorialText.text =
                "ИСПЫТАНИЕ НАЧАЛОСЬ\n\n" +
                "Уничтожь всех противников!\n" +
                "TAB - открыть панель персонажа\n" +
                "L - пропустить обучение";
        }
    }

    public void RegisterEnemyKilled()
    {
        if (objectiveCompleted || trainingSkipped)
            return;

        currentKills = Mathf.Min(currentKills + 1, requiredKills);

        if (currentKills >= requiredKills)
        {
            objectiveCompleted = true;
            OnObjectiveCompleted();
        }

        UpdateObjectiveUI();
    }

    private void OnObjectiveCompleted()
    {
        if (tutorialText != null)
        {
            tutorialText.text =
                "ИСПЫТАНИЕ ПРОЙДЕНО!\n\n" +
                "Загрузка карты....";
        }

        if (!mapLoading)
            StartCoroutine(LoadMapAfterDelay());
    }

    private IEnumerator LoadMapAfterDelay()
    {
        mapLoading = true;

        if (completionDelay > 0f)
            yield return new WaitForSeconds(completionDelay);

        if (trainingSkipped)
            yield break;

        SceneManager.LoadScene(mapSceneName);
    }

    private void UpdateObjectiveUI()
    {
        if (objectiveText != null)
        {
            objectiveText.text = objectiveCompleted
                ? "Задание выполнено!"
                : $"Уничтожьте всех врагов: {currentKills}/{requiredKills}";
        }

        if (progressBar != null)
        {
            progressBar.minValue = 0;
            progressBar.maxValue = requiredKills;
            progressBar.value = currentKills;
        }

        if (completionIcon != null)
            completionIcon.SetActive(objectiveCompleted);
    }

    public void SkipTraining()
    {
        if (trainingSkipped)
            return;

        trainingSkipped = true;
        CancelInvoke(nameof(FinishIntro));
        SceneManager.LoadScene(mapSceneName);
    }
}