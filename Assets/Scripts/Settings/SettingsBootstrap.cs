
using UnityEngine;

[DefaultExecutionOrder(-1000)]
public class SettingsBootstrap : MonoBehaviour
{
    private void Awake()
    {
        GameSettings.Initialize();
    }
}
