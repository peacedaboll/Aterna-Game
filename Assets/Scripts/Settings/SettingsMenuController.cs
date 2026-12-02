using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class SettingsMenuController : MonoBehaviour
{
    [SerializeField] private TMP_Dropdown resolutionDropdown;
    [SerializeField] private Toggle windowToggle;
    [SerializeField] private Slider audioSlider;
    [SerializeField] private TMP_Dropdown languageDropdown;
    TMP_Dropdown difficultyDropdown;GameObject trialWarning;int difficultyBeforeTrial;
    public bool TrialWarningPending=>trialWarning;
    void EnsureDifficultyControl()
    {
        if(difficultyDropdown)return;
        difficultyDropdown=Instantiate(languageDropdown,languageDropdown.transform.parent);difficultyDropdown.name="Difficulty";
        difficultyDropdown.GetComponent<RectTransform>().anchoredPosition=languageDropdown.GetComponent<RectTransform>().anchoredPosition+Vector2.down*100;
        difficultyDropdown.onValueChanged=new TMP_Dropdown.DropdownEvent();
        difficultyDropdown.ClearOptions();difficultyDropdown.AddOptions(new List<string>{"Лёгкий","Средний","Испытание"});
        difficultyDropdown.onValueChanged.AddListener(DifficultyChanged);
    }
    void DifficultyChanged(int value)
    {
        if(value!=2){difficultyBeforeTrial=value;ApplyControls();ApplyDifficultyForCurrentChapter();return;}
        if(trialWarning)return;
        var canvas=AternaUIStyle.Canvas("Trial difficulty warning",310);canvas.gameObject.AddComponent<GraphicRaycaster>();trialWarning=canvas.gameObject;
        var shade=AternaUIStyle.Box(canvas.transform,"Shade",Vector2.zero,new Vector2(4000,3000),new Color(0,0,0,.9f));shade.raycastTarget=true;
        var frame=AternaUIStyle.Box(canvas.transform,"Trial warning",Vector2.zero,new Vector2(1000,500),Color.white);AternaUIStyle.Frame(frame,null);frame.raycastTarget=true;
        AternaUIStyle.Label(frame.transform,"Warning",new Vector2(0,65),new Vector2(900,280),27,null).text=Aterna.Arama.RootwaysText.Pick("ИСПЫТАНИЕ\n5 HP у Странницы · 25 HP у Веспера\nДва места отдыха. Смертельные ловушки. Боссы блокируют клинок и уклоняются от снарядов.\nУровень перезапустится с новой сложностью.","TRIAL\nWanderer 5 HP · Vesper 25 HP\nTwo rests. Lethal traps. Bosses guard blades and evade projectiles.\nThe chapter will restart with the new difficulty.");
        ResetButton(frame.transform,new Vector2(-210,-155),Aterna.Arama.RootwaysText.Pick("ОТМЕНА","CANCEL"),CancelTrial);
        ResetButton(frame.transform,new Vector2(210,-155),Aterna.Arama.RootwaysText.Pick("ПРИНЯТЬ ВЫЗОВ","ACCEPT TRIAL"),AcceptTrial);
    }
    public void CancelTrial(){if(trialWarning)Destroy(trialWarning);trialWarning=null;if(difficultyDropdown)difficultyDropdown.SetValueWithoutNotify(difficultyBeforeTrial);}
    public void AcceptTrial(){if(!trialWarning)return;Destroy(trialWarning);trialWarning=null;ApplyControls();ApplyDifficultyForCurrentChapter();}
    void ApplyDifficultyForCurrentChapter()
    {
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if(scene.name!="Arama"&&scene.name!="Batava"&&scene.name!="CTown"&&scene.name!="ZeroHour")return;
        GameSettings.SaveAndApply(ReadControls());Time.timeScale=1;UnityEngine.SceneManagement.SceneManager.LoadScene(scene.buildIndex);
    }
    void LayoutDifficultyRows()
    {
        void Row(RectTransform rect,float y){var at=rect.anchoredPosition;at.y=y;rect.anchoredPosition=at;}
        Row(resolutionDropdown.GetComponent<RectTransform>(),220);Row(audioSlider.GetComponent<RectTransform>(),125);Row(windowToggle.GetComponent<RectTransform>(),30);Row(languageDropdown.GetComponent<RectTransform>(),-65);Row(difficultyDropdown.GetComponent<RectTransform>(),-160);
        foreach(var label in GetComponentsInChildren<LocalizedText>(true)){float y=label.Key=="settings.resolution"?220:label.Key=="settings.volume"?125:label.Key=="settings.windowed"?30:label.Key=="settings.language"?-65:float.NaN;if(!float.IsNaN(y))Row(label.GetComponent<RectTransform>(),y);}
        if(volumeValueLabel)Row(volumeValueLabel.rectTransform,125);
        if(clearStatus)clearStatus.gameObject.SetActive(false);
        if(!difficultyLabel){var rect=difficultyDropdown.GetComponent<RectTransform>();difficultyLabel=AternaUIStyle.Label(rect.parent,"Difficulty caption",rect.anchoredPosition+Vector2.left*330,new Vector2(280,65),26,null);difficultyLabel.rectTransform.anchorMin=rect.anchorMin;difficultyLabel.rectTransform.anchorMax=rect.anchorMax;}
        difficultyLabel.text=Aterna.Arama.RootwaysText.Pick("Сложность","Difficulty");
    }
    TMP_Text difficultyLabel;
    GameLanguage difficultyLanguage=GameLanguage.Russian;
    void RefreshDifficultyLanguage(GameLanguage value){if(difficultyLabel)difficultyLabel.text=value==GameLanguage.Russian?"Сложность":"Difficulty";if(!difficultyDropdown||difficultyLanguage==value)return;difficultyLanguage=value;int selected=difficultyDropdown.value;difficultyDropdown.onValueChanged.RemoveListener(DifficultyChanged);difficultyDropdown.ClearOptions();difficultyDropdown.AddOptions(value==GameLanguage.Russian?new List<string>{"Лёгкий","Средний","Испытание"}:new List<string>{"Easy","Normal","Trial"});difficultyDropdown.SetValueWithoutNotify(selected);difficultyDropdown.RefreshShownValue();difficultyDropdown.onValueChanged.AddListener(DifficultyChanged);}
    [SerializeField] private GameObject mainMenuPanel;
    [SerializeField] private GameObject settingsButton;
    [SerializeField] private GameObject settingsMenuPanel;
    [SerializeField] private GameObject confirmationPanel;
    public TMP_Text volumeValueLabel;
    public LocalizedText clearStatus;
    GameObject resetPanel;
    public bool ProgressResetPending => resetPanel && resetPanel.activeSelf;
    // Retains the serialized Menu button binding, now with an explicit confirmation.
    public void ClearCache()
    {
        if(ProgressResetPending)return;if(resetPanel){resetPanel.SetActive(false);Destroy(resetPanel);resetPanel=null;}
        foreach(var control in GetComponentsInChildren<Selectable>(true))if(!blocked.ContainsKey(control)){blocked[control]=control.interactable;control.interactable=false;}
        var canvas=AternaUIStyle.Canvas("Delete campaign confirmation",300);
        canvas.gameObject.AddComponent<GraphicRaycaster>();resetPanel=canvas.gameObject;
        var shade=AternaUIStyle.Box(canvas.transform,"Modal shade",Vector2.zero,new Vector2(4000,3000),new Color(0,0,0,.8f));shade.raycastTarget=true;
        var frame=AternaUIStyle.Box(canvas.transform,"Confirm deletion",Vector2.zero,new Vector2(900,430),Color.white);AternaUIStyle.Frame(frame,null);
        AternaUIStyle.Label(frame.transform,"Warning",new Vector2(0,80),new Vector2(800,190),29,null).text=Aterna.Arama.RootwaysText.Pick("Удалить прохождение?\nВещи, способности и завершение всех глав будут сброшены. Настройки сохранятся.","Delete campaign progress?\nItems, abilities and completion of every chapter will be reset. Settings will be kept.");
        ResetButton(frame.transform,new Vector2(-210,-120),Aterna.Arama.RootwaysText.Pick("ОТМЕНА","CANCEL"),CancelProgressReset);
        ResetButton(frame.transform,new Vector2(210,-120),Aterna.Arama.RootwaysText.Pick("УДАЛИТЬ ПРОГРЕСС","DELETE PROGRESS"),ConfirmProgressReset);
    }
    void ResetButton(Transform parent,Vector2 at,string caption,UnityEngine.Events.UnityAction action)
    {
        var image=AternaUIStyle.Box(parent,caption,at,new Vector2(370,74),Color.white);AternaUIStyle.Frame(image,AternaUISkin.Current?AternaUISkin.Current.button:null);image.raycastTarget=true;var button=image.gameObject.AddComponent<Button>();button.onClick.AddListener(action);if(caption=="ОТМЕНА"||caption=="CANCEL")if(EventSystem.current)EventSystem.current.SetSelectedGameObject(button.gameObject);AternaUIStyle.Label(image.transform,"Caption",Vector2.zero,new Vector2(340,60),23,null).text=caption;
    }
    public void CancelProgressReset(){if(resetPanel)resetPanel.SetActive(false);RestoreControls();}
    public void ConfirmProgressReset()
    {
        if(!ProgressResetPending)return;
        CancelProgressReset();CampaignReset.ClearProgress();Time.timeScale=1;
        UnityEngine.SceneManagement.SceneManager.LoadScene("Menu");
    }
    public void ResetSettingsOnly()
    {
        foreach(var key in new[]{"Settings.Resolution","Settings.ResolutionWidth","Settings.ResolutionHeight","Settings.Windowed","Settings.Volume","Settings.Language","Settings.Difficulty"})PlayerPrefs.DeleteKey(key);
        PlayerPrefs.Save();GameSettings.ReloadFromPreferences();LoadControls(GameSettings.Current);hasEdits=false;
    }
    void EnsureResetSettingsButton()
    {
        var delete=transform.Find("ClearCacheButton");if(!delete||transform.Find("Reset settings only"))return;
        var reset=Instantiate(delete,delete.parent);reset.name="Reset settings only";
        var rect=delete.GetComponent<RectTransform>();rect.sizeDelta=new Vector2(370,66);rect.anchoredPosition=new Vector2(-210,rect.anchoredPosition.y);
        var copy=reset.GetComponent<RectTransform>();copy.sizeDelta=rect.sizeDelta;copy.anchoredPosition=new Vector2(210,rect.anchoredPosition.y);
        foreach(var text in reset.GetComponentsInChildren<TMP_Text>(true).Concat(delete.GetComponentsInChildren<TMP_Text>(true))){text.enableAutoSizing=true;text.fontSizeMin=18;text.fontSizeMax=24;text.fontSize=24;}
        var button=reset.GetComponent<Button>();button.onClick=new Button.ButtonClickedEvent();button.onClick.AddListener(ResetSettingsOnly);
        foreach(var label in reset.GetComponentsInChildren<LocalizedText>(true))label.SetKey("settings.reset_only");
    }
    void OnDestroy(){if(resetPanel)Destroy(resetPanel);if(trialWarning)Destroy(trialWarning);}
    public static void RestartAramaAfterProgressReset()
    {
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "Arama") return;
        // Collected pickups and open gates only rebuild on scene load. Keep live world
        // and cleared save consistent instead of leaving a hook-less late checkpoint.
        Time.timeScale = 1f;
        UnityEngine.SceneManagement.SceneManager.LoadScene("Arama");
    }
    public static int LastCloseFrame { get; private set; } = -1;
    private bool sessionOpen;
    private bool hasEdits;
    private readonly Dictionary<Selectable, bool> blocked = new Dictionary<Selectable, bool>();
    private bool dropdownWasExpanded;
    private bool Ready => resolutionDropdown && windowToggle && audioSlider && languageDropdown;
    private void OnEnable()
    {
        if (!clearStatus)
        {
            var status = transform.Find("Clear Status");
            if (status) clearStatus = status.GetComponent<LocalizedText>();
        }
        GameSettings.Initialize();
        if (!Ready) return;
        EnsureDifficultyControl();
        EnsureResetSettingsButton();
        LayoutDifficultyRows();
        RefreshDifficultyLanguage(GameSettings.RuntimeLanguage);GameSettings.LanguageChanged+=RefreshDifficultyLanguage;
        if (clearStatus) clearStatus.SetKey("settings.clear_info");
        var options = new List<string>();
        for (int i = 0; i < GameSettings.ResolutionCount; i++)
        {
            var r = GameSettings.GetResolution(i);
            options.Add(r.x + " × " + r.y);
        }
        resolutionDropdown.ClearOptions();
        resolutionDropdown.AddOptions(options);
        languageDropdown.ClearOptions();
        languageDropdown.AddOptions(new List<string> { "Русский", "English" });
        LoadControls(GameSettings.Current);
        sessionOpen = true;
        hasEdits = false;
        resolutionDropdown.onValueChanged.AddListener(OnChoiceChanged);
        windowToggle.onValueChanged.AddListener(OnWindowChanged);
        languageDropdown.onValueChanged.AddListener(OnChoiceChanged);
        audioSlider.onValueChanged.AddListener(OnVolumeChanged);
        if (confirmationPanel) confirmationPanel.SetActive(false);
    }
    private void OnDisable()
    {
        CancelTrial();
        GameSettings.LanguageChanged-=RefreshDifficultyLanguage;
        if (resolutionDropdown) resolutionDropdown.onValueChanged.RemoveListener(OnChoiceChanged);
        if (windowToggle) windowToggle.onValueChanged.RemoveListener(OnWindowChanged);
        if (languageDropdown) languageDropdown.onValueChanged.RemoveListener(OnChoiceChanged);
        if (audioSlider) audioSlider.onValueChanged.RemoveListener(OnVolumeChanged);
        if (sessionOpen) { sessionOpen = false; GameSettings.CancelPreview(); }
        if (confirmationPanel) confirmationPanel.SetActive(false);
        RestoreControls();
    }
    private void Update()
    {

        if (!Input.GetKeyDown(KeyCode.Escape)) return;
        if(trialWarning){CancelTrial();return;}
        if(ProgressResetPending){CancelProgressReset();return;}
        if (dropdownWasExpanded || resolutionDropdown.IsExpanded || languageDropdown.IsExpanded) return;
        if (confirmationPanel && confirmationPanel.activeSelf) CancelConfirmation(); else ExitSettings();
    }
    private void LateUpdate() { if (Ready) dropdownWasExpanded = resolutionDropdown.IsExpanded || languageDropdown.IsExpanded; }
    private void OnChoiceChanged(int value) { ApplyControls(); }
    private void OnWindowChanged(bool value) { ApplyControls(); }
    private void OnVolumeChanged(float value) { UpdateVolumeLabel(value); ApplyControls(); }
    private void ApplyControls()
    {
        if (!Ready) return;
        hasEdits = true;
        GameSettings.PreviewSettings(ReadControls());
    }
    private void RestoreControls()
    {
        foreach (var pair in blocked) if (pair.Key) pair.Key.interactable = pair.Value;
        blocked.Clear();
    }
    private void UpdateVolumeLabel(float value)
    {
        if (volumeValueLabel) volumeValueLabel.text = Mathf.RoundToInt(value * 100) + "%";
    }
    private void LoadControls(SettingsData data)
    {
        resolutionDropdown.SetValueWithoutNotify(data.resolutionIndex);
        resolutionDropdown.RefreshShownValue();
        windowToggle.SetIsOnWithoutNotify(data.windowed);
        audioSlider.minValue = 0;
        audioSlider.maxValue = 1;
        audioSlider.wholeNumbers = false;
        audioSlider.SetValueWithoutNotify(data.volume);
        languageDropdown.SetValueWithoutNotify((int)data.language);
        languageDropdown.RefreshShownValue();
        if(difficultyDropdown){difficultyDropdown.SetValueWithoutNotify((int)data.difficulty);difficultyDropdown.RefreshShownValue();difficultyBeforeTrial=(int)data.difficulty;}
        UpdateVolumeLabel(data.volume);
    }
    private SettingsData ReadControls() => new SettingsData
    {
        resolutionIndex = resolutionDropdown.value,
        windowed = windowToggle.isOn,
        volume = audioSlider.value,
        language = (GameLanguage)languageDropdown.value
        ,difficulty = difficultyDropdown?(GameDifficulty)difficultyDropdown.value:GameSettings.Current.difficulty
    };
    public void OpenSettings()
    {
        if (mainMenuPanel) mainMenuPanel.SetActive(false);
        if (settingsButton) settingsButton.SetActive(false);
        settingsMenuPanel.SetActive(true);
    }
    public void ExitSettings()
    {
        if (!Ready) return;
        if (!hasEdits) { Close(); return; }
        if (!confirmationPanel) { Debug.LogError("Missing settings confirmation panel", this); return; }
        confirmationPanel.SetActive(true);
        foreach (var control in GetComponentsInChildren<Selectable>(true))
        {
            if (control.transform.IsChildOf(confirmationPanel.transform) || blocked.ContainsKey(control)) continue;
            blocked[control] = control.interactable;
            control.interactable = false;
        }
        var first = confirmationPanel.GetComponentsInChildren<Button>().FirstOrDefault();
        if (first && EventSystem.current) EventSystem.current.SetSelectedGameObject(first.gameObject);
    }
    public void ConfirmApplyAndExit()
    {
        if(trialWarning)return;
        GameSettings.SaveAndApply(ReadControls());
        sessionOpen = false;
        Close();
    }
    public void DiscardAndExit()
    {
        GameSettings.CancelPreview();
        sessionOpen = false;
        Close();
    }
    public void CancelConfirmation()
    {
        if (confirmationPanel) confirmationPanel.SetActive(false);
        RestoreControls();
        if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
    }
    private void Close()
    {
        CancelTrial();
        CancelProgressReset();LastCloseFrame = Time.frameCount;
        sessionOpen = false;
        CancelConfirmation();
        if (settingsMenuPanel) settingsMenuPanel.SetActive(false);
        if (mainMenuPanel) mainMenuPanel.SetActive(true);
        if (settingsButton) settingsButton.SetActive(true);
    }
}
