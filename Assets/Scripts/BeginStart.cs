using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class BeginStart : MonoBehaviour
{
    public void PressStart()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(CharacterSelection.PlayDestination);
    }
}
