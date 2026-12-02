using UnityEngine;

// Fits an authored panel as a unit; children keep their original coordinates.
[ExecuteAlways]
public sealed class AternaPanelFitter : MonoBehaviour
{
    public Vector2 authoredSize = new Vector2(800, 760);
    public Vector2 contentCenter;
    public float margin = 36;
    private void OnEnable() { Fit(); }
    private void LateUpdate() { Fit(); }
    private void Fit()
    {
        var rect = transform as RectTransform;
        var parent = transform.parent as RectTransform;
        if (!rect || !parent) return;
        float scale = Mathf.Clamp(Mathf.Min((parent.rect.width - margin * 2) / authoredSize.x, (parent.rect.height - margin * 2) / authoredSize.y), .1f, 1f);
        rect.localScale = Vector3.one * scale;
        rect.anchoredPosition = -contentCenter * scale;
    }
}
