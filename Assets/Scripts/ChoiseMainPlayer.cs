using UnityEngine;
using UnityEngine.SceneManagement;

public class ChoiseMainPlayer : MonoBehaviour
{
    public void PressMainPlayer()
    {
        CharacterSelection.SelectWanderer();
        Time.timeScale = 1f;
        SceneManager.LoadScene("Traning");
    }
}
