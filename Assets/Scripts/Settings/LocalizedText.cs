using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LocalizedText : MonoBehaviour
{
    [SerializeField] private string localizationKey;
    public string Key => localizationKey;
    public void SetKey(string key) { localizationKey = key; RefreshText(GameSettings.RuntimeLanguage); }
    private void OnEnable() { GameSettings.Initialize(); GameSettings.LanguageChanged += RefreshText; RefreshText(GameSettings.RuntimeLanguage); }
    private void OnDisable() { GameSettings.LanguageChanged -= RefreshText; }
    public void RefreshText(GameLanguage language)
    {
        // Runtime labels receive their key immediately after AddComponent/OnEnable.
        if (string.IsNullOrEmpty(localizationKey)) return;
        string value = AternaLocalization.Get(localizationKey, language);
        var tmp = GetComponent<TMP_Text>(); if (tmp) tmp.text = value;
        var old = GetComponent<Text>(); if (old) old.text = value;
    }
}
