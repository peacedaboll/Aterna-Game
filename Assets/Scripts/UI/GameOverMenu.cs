using UnityEngine;
using UnityEngine.SceneManagement;

public class GameOverMenu : MonoBehaviour
{
    [SerializeField] private string mainMenuSceneName = "Menu";

    public void RestartGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void GoToMainMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(mainMenuSceneName);
    }

    public void ShowMenu()
    {
        var hud = FindObjectOfType<PlayerHUD>();
        if (hud) hud.CloseCharacterPanel();
        Time.timeScale = 0f;
        gameObject.SetActive(true);
    }
}
