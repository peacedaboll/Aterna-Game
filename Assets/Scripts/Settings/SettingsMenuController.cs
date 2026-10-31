
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SettingsMenuController : MonoBehaviour
{
    [Header("Settings Controls")]
    [SerializeField] private TMP_Dropdown resolutionDropdown;
    [SerializeField] private Toggle windowToggle;
    [SerializeField] private Slider audioSlider;

    // �������� GameObject ����� ���� LaguageDropdown,
    // � �������� ���� � ���� ��������� ��������.
    [SerializeField] private TMP_Dropdown languageDropdown;

    [Header("Menu Panels")]
    [SerializeField] private GameObject mainMenuPanel;
    [SerializeField] private GameObject settingsButton;
    [SerializeField] private GameObject settingsMenuPanel;
    [SerializeField] private GameObject confirmationPanel;

    private void OnEnable()
    {
        GameSettings.Initialize();

        if (!ControlsAreAssigned())
            return;

        SetupResolutionDropdown();
        SetupLanguageDropdown();
        LoadControls(GameSettings.Current);

        if (confirmationPanel != null)
            confirmationPanel.SetActive(false);
    }

    private bool ControlsAreAssigned()
    {
        if (resolutionDropdown != null &&
            windowToggle != null &&
            audioSlider != null &&
            languageDropdown != null)
        {
            return true;
        }

        Debug.LogError(
            "SettingsMenuController: ������� ��� ������ �������� �������� � Inspector.",
            this
        );

        return false;
    }

    private void SetupResolutionDropdown()
    {
        resolutionDropdown.ClearOptions();

        List<string> options = new List<string>();

        for (int i = 0; i < GameSettings.ResolutionCount; i++)
        {
            Vector2Int resolution = GameSettings.GetResolution(i);

            options.Add(
                resolution.x + " x " + resolution.y
            );
        }

        resolutionDropdown.AddOptions(options);
    }

    private void SetupLanguageDropdown()
    {
        languageDropdown.ClearOptions();

        languageDropdown.AddOptions(
            new List<string>
            {
                "�������",
                "English"
            }
        );
    }

    private void LoadControls(SettingsData settings)
    {
        resolutionDropdown.SetValueWithoutNotify(
            settings.resolutionIndex);

        resolutionDropdown.RefreshShownValue();

        windowToggle.SetIsOnWithoutNotify(
            settings.windowed);

        audioSlider.minValue = 0f;
        audioSlider.maxValue = 1f;
        audioSlider.wholeNumbers = false;

        audioSlider.SetValueWithoutNotify(
            settings.volume);

        languageDropdown.SetValueWithoutNotify(
            (int)settings.language);

        languageDropdown.RefreshShownValue();
    }

    private SettingsData ReadControls()
    {
        return new SettingsData
        {
            resolutionIndex = resolutionDropdown.value,
            windowed = windowToggle.isOn,
            volume = audioSlider.value,
            language = (GameLanguage)languageDropdown.value
        };
    }

    // ���������� � ������ ExitSettings.
    public void ExitSettings()
    {
        if (!ControlsAreAssigned())
            return;

        SettingsData selected = ReadControls();

        if (AreEqual(selected, GameSettings.Current))
        {
            ReturnToMainMenu();
            return;
        }

        if (confirmationPanel == null)
        {
            Debug.LogError(
                "SettingsMenuController: �� �������� ConfirmationPanel.",
                this
            );

            return;
        }

        confirmationPanel.SetActive(true);
    }

    // ������ "��": ���������, ��������� � �����.
    public void ConfirmApplyAndExit()
    {
        if (!ControlsAreAssigned())
            return;

        GameSettings.SaveAndApply(ReadControls());
        ReturnToMainMenu();
    }

    // ������ "���": ������ �� ��������� � �����.
    public void DiscardAndExit()
    {
        if (ControlsAreAssigned())
            LoadControls(GameSettings.Current);

        ReturnToMainMenu();
    }

    // �������������� ������ "������":
    // ��������� �������������, �� ������ �� ��������.
    public void CancelConfirmation()
    {
        if (confirmationPanel != null)
            confirmationPanel.SetActive(false);
    }

    private void ReturnToMainMenu()
    {
        if (confirmationPanel != null)
            confirmationPanel.SetActive(false);

        if (settingsMenuPanel != null)
            settingsMenuPanel.SetActive(false);
        else
            Debug.LogError("�� �������� SettingsMenuPanel.", this);

        if (mainMenuPanel != null)
            mainMenuPanel.SetActive(true);
        else
            Debug.LogError("�� �������� MainMenuPanel.", this);

        if (settingsButton != null)
            settingsButton.SetActive(true);
    }

    private static bool AreEqual(
        SettingsData a,
        SettingsData b)
    {
        return a.resolutionIndex == b.resolutionIndex
            && a.windowed == b.windowed
            && Mathf.Abs(a.volume - b.volume) < 0.001f
            && a.language == b.language;
    }
}
