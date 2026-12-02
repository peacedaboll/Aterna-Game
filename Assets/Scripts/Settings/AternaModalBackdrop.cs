using UnityEngine;

[ExecuteAlways]
public sealed class AternaModalBackdrop : MonoBehaviour
{
    public GameObject panel;
    private void LateUpdate() { if (panel) GetComponent<UnityEngine.UI.Image>().enabled = panel.activeSelf; }
}
