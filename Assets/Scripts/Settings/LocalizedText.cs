
using System.Collections.Generic;
using TMPro;
using UnityEngine;

[RequireComponent(typeof(TMP_Text))]
public class LocalizedText : MonoBehaviour
{
    [SerializeField] private string localizationKey;

    private TMP_Text label;

    private static readonly Dictionary<string, string[]> Translations =
        new Dictionary<string, string[]>
        {
            { "menu.start", new[] { "Начать", "Start" } },
            { "menu.settings", new[] { "Настройки", "Settings" } },
            { "menu.exit", new[] { "Выход", "Exit" } },

            { "settings.title", new[] { "Настройки", "Settings" } },
            { "settings.resolution", new[] { "Разрешение экрана", "Screen resolution" } },
            { "settings.windowed", new[] { "Оконный режим", "Windowed mode" } },
            { "settings.volume", new[] { "Громкость", "Volume" } },
            { "settings.language", new[] { "Язык", "Language" } },
            { "settings.back", new[] { "Назад", "Back" } },

            { "settings.confirm.title", new[] { "Сохранить изменения?", "Save changes?" } },
            { "settings.confirm.message", new[] { "Применить настройки перед выходом?", "Apply settings before leaving?" } },
            { "settings.confirm.yes", new[] { "Да", "Yes" } },
            { "settings.confirm.no", new[] { "Нет", "No" } },
            { "settings.confirm.cancel", new[] { "Отмена", "Cancel" } }
        };

    private void Awake()
    {
        label = GetComponent<TMP_Text>();
    }

    private void OnEnable()
    {
        GameSettings.Initialize();

        GameSettings.LanguageChanged += OnLanguageChanged;

        RefreshText(GameSettings.Current.language);
    }

    private void OnDisable()
    {
        GameSettings.LanguageChanged -= OnLanguageChanged;
    }

    private void OnLanguageChanged(GameLanguage language)
    {
        RefreshText(language);
    }

    private void RefreshText(GameLanguage language)
    {
        if (label == null)
            label = GetComponent<TMP_Text>();

        if (string.IsNullOrWhiteSpace(localizationKey))
            return;

        if (!Translations.TryGetValue(
            localizationKey, out string[] translations))
        {
            Debug.LogWarning(
                "LocalizedText: неизвестный ключ '" +
                localizationKey + "'.",
                this
            );

            return;
        }

        int languageIndex = language == GameLanguage.English ? 1 : 0;

        label.text = translations[languageIndex];
    }
}
