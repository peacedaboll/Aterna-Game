using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class AternaControlHitArea : MonoBehaviour, ICanvasRaycastFilter
{
    public bool IsRaycastLocationValid(Vector2 point, Camera camera)
    {
        var dropdown=GetComponent<TMP_Dropdown>();
        if(dropdown && dropdown.IsExpanded)
        {
            var list=transform.Find("Dropdown List") as RectTransform;
            if(list && RectTransformUtility.RectangleContainsScreenPoint(list,point,camera))return true;
        }
        var control=GetComponent<Selectable>();
        var image=control ? control.targetGraphic as Image : null;
        return !image || AternaButtonFeedback.PaintedBoundsContains(image,point,camera);
    }
}
