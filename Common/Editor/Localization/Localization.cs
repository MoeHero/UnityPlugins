using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Newtonsoft.Json;
using UnityEditor;

namespace MoeGarden.Common.Editor.Localization
{
    public class Localization<T> where T : ILocalizationConfig, new()
    {
        public string CurrentLanguage { get; private set; }
        private Dictionary<string, string> _localizedTexts = new();
        private readonly string _rootPath;
        private readonly string _prefKey;

        public Localization() {
            var config = new T();
            _rootPath = AssetDatabase.GUIDToAssetPath(config.Guid);
            _prefKey = config.PrefKey;

            var language = CultureInfo.CurrentCulture.TwoLetterISOLanguageName;
            CurrentLanguage = EditorPrefs.GetString(_prefKey, IsValidLanguage(language) ? language : "en").ToLowerInvariant();
            Load(CurrentLanguage);
        }

        private bool IsValidLanguage(string code) {
            var filename = Path.Combine(_rootPath, $"{code}.json");
            return File.Exists(filename);
        }

        private void Load(string code) {
            var filename = Path.Combine(_rootPath, $"{code}.json");
            if(!File.Exists(filename)) {
                if(code == "en") {
                    _localizedTexts = new Dictionary<string, string>();
                    return;
                }
                Load("en");
            }
            
            try {
                var text = File.ReadAllText(filename);
                _localizedTexts = JsonConvert.DeserializeObject<Dictionary<string, string>>(text);
            } catch {
                _localizedTexts = new Dictionary<string, string>();
            }
        }

        public string GetText(string key) {
            var newKey = key[..1].ToLower() + key[1..].Replace(" ", "");
            return _localizedTexts.GetValueOrDefault(newKey, key);
        }

        public void SetLanguage(string code) {
            if(!IsValidLanguage(code)) return;
            CurrentLanguage = code;
            EditorPrefs.SetString(_prefKey, code);
            Load(code);
        }
    }
}