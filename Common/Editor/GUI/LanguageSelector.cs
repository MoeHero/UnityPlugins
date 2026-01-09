using System;
using MoeGarden.Common.Editor.Localization;
using UnityEditor;
using UnityEngine;

namespace MoeGarden.Common.Editor.GUI
{
    public static class LanguageSelector
    {
        private static readonly string[] DefaultLanguageCodes = { "en", "zh", "ja", "ko" };
        private static readonly string[] DefaultLanguageOptions = { "English", "中文", "日本語", "한국어" };

        public static void Draw<T>(Localization<T> localization, Action onLanguageChanged = null, string languageLabelKey = "Language") where T : ILocalizationConfig, new() {
            Draw(localization, DefaultLanguageCodes, DefaultLanguageOptions, onLanguageChanged, languageLabelKey);
        }

        public static void Draw<T>(Localization<T> localization, string[] languageCodes, string[] languageOptions, Action onLanguageChanged = null, string languageLabelKey = "Language") where T : ILocalizationConfig, new()  {
            new LanguageSelector<T>(localization, languageCodes, languageOptions).Draw(onLanguageChanged, languageLabelKey);
        }
    }

    public class LanguageSelector<T> where T : ILocalizationConfig, new()
    {
        private readonly string[] _languageCodes;
        private readonly string[] _languageOptions;
        private int _selectedLanguageIndex;
        private readonly Localization<T> _localization;

        public LanguageSelector(Localization<T> localization, string[] languageCodes, string[] languageOptions) {
            _localization = localization;
            _languageCodes = languageCodes;
            _languageOptions = languageOptions;
            _selectedLanguageIndex = Array.IndexOf(_languageCodes, _localization.CurrentLanguage);
        }

        public void Draw(Action onLanguageChanged = null, string languageLabelKey = "Language") {
            EditorGUILayout.BeginHorizontal();

            GUILayout.Label(_localization.GetText(languageLabelKey), EditorStyles.boldLabel);
            var newLanguageIndex = EditorGUILayout.Popup(_selectedLanguageIndex, _languageOptions, GUILayout.Width(100));
            if(newLanguageIndex != _selectedLanguageIndex) {
                _selectedLanguageIndex = newLanguageIndex;
                _localization.SetLanguage(_languageCodes[_selectedLanguageIndex]);
                onLanguageChanged?.Invoke();
            }

            EditorGUILayout.EndHorizontal();
        }
    }
}