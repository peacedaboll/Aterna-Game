
using UnityEngine;
using System.Linq;
using UnityEngine.SceneManagement;

public class PauseMenuController : MonoBehaviour
{
    [Header("Pause UI")]
    [SerializeField] private GameObject pauseRoot;
    [SerializeField] private GameObject pauseMenuPanel;
    [SerializeField] private GameObject confirmExitPanel;

    [Header("Scene")]
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    [SerializeField] private SettingsMenuController settingsMenu;
    private GameOverMenu gameOver;
    private Aterna.Arama.AramaEndUI ending;
    public bool IsPaused { get; private set; }

    private void Awake()
    {
        ending = FindObjectOfType<Aterna.Arama.AramaEndUI>(true);
        gameOver = FindObjectsOfType<GameOverMenu>(true).FirstOrDefault(g => g.gameObject.name == "GameOverPanel");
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
        if(CampaignCinematic.Active&&!IsPaused)return;
        if(ClockWorld.MapOpen||ClockWorld.MapClosedFrame==Time.frameCount)return;
        if (Aterna.Batava.BatavaWorld.MapOpen || Aterna.Batava.BatavaWorld.MapClosedFrame == Time.frameCount) return;
        if (InventoryUI.IsOpen || InventoryUI.LastCloseFrame == Time.frameCount) return;
        if (Aterna.Arama.RootwaysMap.IsOpen || Aterna.Arama.RootwaysMap.LastCloseFrame == Time.frameCount) return;
        if (ending && ending.IsOpen) return;
        if (gameOver && gameOver.gameObject.activeInHierarchy) return;
        if ((settingsMenu && settingsMenu.gameObject.activeInHierarchy) || SettingsMenuController.LastCloseFrame == Time.frameCount) return;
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
        if(CampaignCinematic.Active)return;
        var hud = FindObjectOfType<PlayerHUD>();
        if (hud) hud.CloseCharacterPanel();
        if (!IsPaused) Aterna.Audio.AternaAudio.Play(Aterna.Audio.SoundCue.Pause); IsPaused = true;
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
        if (IsPaused) Aterna.Audio.AternaAudio.Play(Aterna.Audio.SoundCue.Resume);
        IsPaused = false;
        Time.timeScale = 1f;

        if (pauseRoot != null)
            pauseRoot.SetActive(false);
    }

    public void OpenSettings() { if (!IsPaused) PauseGame(); if (settingsMenu) settingsMenu.OpenSettings(); }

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

        gameOver = FindObjectsOfType<GameOverMenu>(true).FirstOrDefault(g => g.gameObject.name == "GameOverPanel");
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
        // The in-game action returns to the main menu after the existing confirmation.
        OpenExitConfirmation();
    }
}
