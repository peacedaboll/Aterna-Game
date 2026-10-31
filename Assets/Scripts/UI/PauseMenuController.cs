
using UnityEngine;
using UnityEngine.SceneManagement;

public class PauseMenuController : MonoBehaviour
{
    [Header("Pause UI")]
    [SerializeField] private GameObject pauseRoot;
    [SerializeField] private GameObject pauseMenuPanel;
    [SerializeField] private GameObject confirmExitPanel;

    [Header("Scene")]
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    public bool IsPaused { get; private set; }

    private void Awake()
    {
        Time.timeScale = 1f;
        IsPaused = false;

        if (pauseRoot != null)
            pauseRoot.SetActive(false);

        if (pauseMenuPanel != null)
            pauseMenuPanel.SetActive(true);

        if (confirmExitPanel != null)
            confirmExitPanel.SetActive(false);
    }

    private void Update()
    {
        if (!Input.GetKeyDown(KeyCode.Escape))
            return;

        if (!IsPaused)
        {
            PauseGame();
        }
        else if (confirmExitPanel != null &&
                 confirmExitPanel.activeSelf)
        {
            CancelExitConfirmation();
        }
        else
        {
            ResumeGame();
        }
    }

    public void PauseGame()
    {
        IsPaused = true;
        Time.timeScale = 0f;

        if (pauseRoot != null)
            pauseRoot.SetActive(true);

        if (pauseMenuPanel != null)
            pauseMenuPanel.SetActive(true);

        if (confirmExitPanel != null)
            confirmExitPanel.SetActive(false);
    }

    public void ResumeGame()
    {
        IsPaused = false;
        Time.timeScale = 1f;

        if (pauseRoot != null)
            pauseRoot.SetActive(false);
    }

    public void OpenExitConfirmation()
    {
        if (pauseMenuPanel != null)
            pauseMenuPanel.SetActive(false);

        if (confirmExitPanel != null)
            confirmExitPanel.SetActive(true);
    }

    public void ConfirmExitToMainMenu()
    {
        if (string.IsNullOrWhiteSpace(mainMenuSceneName))
        {
            Debug.LogError(
                "PauseMenuController: не указана сцена главного меню.",
                this);
            return;
        }

        if (!Application.CanStreamedLevelBeLoaded(mainMenuSceneName))
        {
            Debug.LogError(
                "PauseMenuController: сцена '" +
                mainMenuSceneName +
                "' недоступна. Проверь имя сцены и Build Settings.",
                this);
            return;
        }

        Time.timeScale = 1f;
        IsPaused = false;

        SceneManager.LoadScene(mainMenuSceneName);
    }

    public void CancelExitConfirmation()
    {
        if (confirmExitPanel != null)
            confirmExitPanel.SetActive(false);

        if (pauseMenuPanel != null)
            pauseMenuPanel.SetActive(true);
    }

    public void QuitGame()
    {
        Time.timeScale = 1f;
        Application.Quit();
    }
}
