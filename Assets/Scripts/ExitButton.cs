using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ExitButton : MonoBehaviour
{
    [SerializeField] private Canvas targetCanvas;
    private GameObject confirmationDialog;

    public void PressExit()
    {
        if (confirmationDialog == null && !BuildConfirmationDialog())
            return;

        confirmationDialog.SetActive(true);
        confirmationDialog.transform.SetAsLastSibling();
    }

    private bool BuildConfirmationDialog()
    {
        if (targetCanvas == null)
        {
            foreach (var canvas in FindObjectsOfType<Canvas>(true))
                if (canvas.renderMode == RenderMode.ScreenSpaceOverlay)
                {
                    targetCanvas = canvas;
                    break;
                }
        }

        if (targetCanvas == null)
        {
            Debug.LogError("ExitButton: no screen-space Canvas is available for the confirmation dialog.", this);
            return false;
        }

        confirmationDialog = new GameObject("QuitConfirmation", typeof(RectTransform), typeof(Image));
        confirmationDialog.transform.SetParent(targetCanvas.transform, false);
        StretchToParent((RectTransform)confirmationDialog.transform);
        confirmationDialog.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.78f);

        var frame = new GameObject("Frame", typeof(RectTransform), typeof(Image));
        frame.transform.SetParent(confirmationDialog.transform, false);
        var frameRect = (RectTransform)frame.transform;
        frameRect.anchorMin = frameRect.anchorMax = new Vector2(0.5f, 0.5f);
        frameRect.pivot = new Vector2(0.5f, 0.5f);
        frameRect.sizeDelta = new Vector2(620f, 280f);
        frame.GetComponent<Image>().color = new Color(0.055f, 0.085f, 0.11f, 0.98f);

        CreateLabel(frame.transform, "Prompt", AternaLocalization.Get("exit.confirm"),
            new Vector2(0f, 55f), new Vector2(540f, 100f), 30f);
        CreateButton(frame.transform, "ConfirmButton", AternaLocalization.Get("exit.yes"),
            new Vector2(-145f, -75f), ConfirmExit);
        CreateButton(frame.transform, "CancelButton", AternaLocalization.Get("cancel"),
            new Vector2(145f, -75f), CancelExit);

        confirmationDialog.SetActive(false);
        return true;
    }

    private static void StretchToParent(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static void CreateLabel(Transform parent, string name, string value,
        Vector2 position, Vector2 size, float fontSize)
    {
        var label = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        label.transform.SetParent(parent, false);
        var rect = (RectTransform)label.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        var text = label.GetComponent<TextMeshProUGUI>();
        text.text = value;
        text.font = TMP_Settings.defaultFontAsset;
        text.fontSize = fontSize;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;
        text.raycastTarget = false;
    }

    private void CreateButton(Transform parent, string name, string label, Vector2 position, UnityEngine.Events.UnityAction action)
    {
        var buttonObject = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(parent, false);
        var rect = (RectTransform)buttonObject.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(230f, 64f);

        var image = buttonObject.GetComponent<Image>();
        image.color = name == "ConfirmButton"
            ? new Color(0.55f, 0.20f, 0.18f, 1f)
            : new Color(0.14f, 0.43f, 0.48f, 1f);
        var button = buttonObject.GetComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(action);

        CreateLabel(buttonObject.transform, "Label", label, Vector2.zero, new Vector2(210f, 54f), 22f);
    }

    private void ConfirmExit() => GameExit.Quit();

    private void CancelExit()
    {
        if (confirmationDialog != null)
            confirmationDialog.SetActive(false);
    }
}
