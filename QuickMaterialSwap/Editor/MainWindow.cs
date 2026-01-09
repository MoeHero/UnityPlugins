using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MoeGarden.Common.Editor.GUI;
using MoeGarden.Common.Editor.Localization;
using UnityEditor;
using UnityEngine;

namespace MoeGarden.QuickMaterialSwap.Editor
{
    public class MainWindow : EditorWindow
    {
        private const string Version = "1.0.0";
        private Localization<LocalizationConfig> _localization;

        private GameObject _rootObject;
        private ViewMode _currentViewMode = ViewMode.ByMaterials;
        private SwapMode _currentSwapMode = SwapMode.None;
        private Vector2 _scrollPosition;

        private enum ViewMode
        {
            ByMaterials,
            ByGameObjects,
        }

        private enum SwapMode
        {
            None,
            SameFolder,
            SiblingFolder,
        }

        private void OnEnable() {
            _localization = new Localization<LocalizationConfig>();
        }

        [MenuItem("Tools/MoeGarden/Quick Material Swap")]
        public static void ShowWindow() {
            var window = GetWindow<MainWindow>(false);
            window.InitializeLanguage();
        }

        private void InitializeLanguage() {
            titleContent.text = $"{_localization.GetText("WindowTitle")} - v{Version}";
        }

        private void OnGUI() {
            var columnWidth = EditorGUIUtility.currentViewWidth / 2f - 16f - 8f;

            LanguageSelector.Draw(_localization, InitializeLanguage);
            DrawObjectSelector();
            DrawSwapModeSelector();

            GUILayout.Space(8);

            if(_rootObject) {
                DrawViewModeSelector();
                DrawMaterialEditor(columnWidth);
            } else {
                DrawHelpBox("SelectObjectHelp");
            }
        }

        private void DrawObjectSelector() {
            EditorGUILayout.BeginHorizontal();

            GUILayout.Label(_localization.GetText("RootObject"), EditorStyles.boldLabel);
            _rootObject = (GameObject)EditorGUILayout.ObjectField(_rootObject, typeof(GameObject), true);

            EditorGUILayout.EndHorizontal();
        }

        private void DrawSwapModeSelector() {
            EditorGUILayout.BeginHorizontal();

            GUILayout.Label(_localization.GetText("SwapMode"), EditorStyles.boldLabel);
            var swapModeNames = new[] {
                _localization.GetText("SwapModeNone"),
                _localization.GetText("SwapModeSameFolder"),
                _localization.GetText("SwapModeSiblingFolder"),
            };
            var currentSwapModeIndex = (int)_currentSwapMode;
            var newSwapModeIndex = EditorGUILayout.Popup(currentSwapModeIndex, swapModeNames, GUILayout.Width(120));
            if(newSwapModeIndex != currentSwapModeIndex) {
                _currentSwapMode = (SwapMode)newSwapModeIndex;
            }

            EditorGUILayout.EndHorizontal();
        }

        private void DrawViewModeSelector() {
            EditorGUILayout.BeginHorizontal();

            var viewModeOptions = new[] {
                _localization.GetText(nameof(ViewMode.ByMaterials)),
                _localization.GetText(nameof(ViewMode.ByGameObjects)),
            };
            var currentViewModeIndex = (int)_currentViewMode;
            var newViewModeIndex = EditorGUILayout.Popup(currentViewModeIndex, viewModeOptions, GUILayout.Width(200));
            if(newViewModeIndex != currentViewModeIndex) {
                _currentViewMode = (ViewMode)newViewModeIndex;
            }

            EditorGUILayout.EndHorizontal();
        }

        private void DrawMaterialEditor(float columnWidth) {
            switch(_currentViewMode) {
                case ViewMode.ByMaterials:
                    DrawMaterialsView(columnWidth);
                    break;
                case ViewMode.ByGameObjects:
                    DrawGameObjectsView(columnWidth);
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        private void DrawColumnHeaders(float columnWidth, string leftKey, string rightKey) {
            EditorGUILayout.BeginHorizontal();

            EditorGUILayout.LabelField(_localization.GetText(leftKey), EditorStyles.boldLabel, GUILayout.Width(columnWidth));
            GUILayout.Space(24);
            EditorGUILayout.LabelField(_localization.GetText(rightKey), EditorStyles.boldLabel, GUILayout.Width(columnWidth));

            EditorGUILayout.EndHorizontal();
        }

        private void DrawMaterialsView(float columnWidth) {
            DrawColumnHeaders(columnWidth, "Materials", "GameObjects");

            _scrollPosition = GUILayout.BeginScrollView(_scrollPosition, false, true, GUIStyle.none, GUI.skin.verticalScrollbar);

            var materials = GetDistinctMaterials();
            foreach(var material in materials) {
                EditorGUILayout.BeginVertical("box");

                EditorGUILayout.BeginHorizontal();

                var newMaterial = DrawMaterialField(material, columnWidth);
                GUILayout.Label("→", GUILayout.Width(16));

                EditorGUILayout.BeginVertical();
                var gameObjects = GetGameObjectsUsingMaterial(material);
                foreach(var gameObject in gameObjects) {
                    EditorGUILayout.ObjectField(gameObject, typeof(GameObject), true, GUILayout.Width(columnWidth));
                }

                EditorGUILayout.EndVertical();

                EditorGUILayout.EndHorizontal();

                EditorGUILayout.EndVertical();

                if(newMaterial != material) {
                    ReplaceMaterial(material, newMaterial);
                }
            }

            GUILayout.EndScrollView();

            DrawHelpBox("MaterialViewHelp");
        }

        private void DrawGameObjectsView(float columnWidth) {
            DrawColumnHeaders(columnWidth, "GameObjects", "Materials");

            _scrollPosition = GUILayout.BeginScrollView(_scrollPosition, false, true, GUIStyle.none, GUI.skin.verticalScrollbar);

            var renderers = _rootObject.GetComponentsInChildren<Renderer>().ToList();
            foreach(var renderer in renderers) {
                EditorGUILayout.BeginVertical("box");

                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.ObjectField(renderer.gameObject, typeof(GameObject), true, GUILayout.Width(columnWidth));
                GUILayout.Label("→", GUILayout.Width(16));

                EditorGUILayout.BeginVertical();
                var newMaterials = new Material[renderer.sharedMaterials.Length];
                for(var i = 0; i < renderer.sharedMaterials.Length; i++) {
                    var oldMaterial = renderer.sharedMaterials[i];
                    newMaterials[i] = DrawMaterialField(oldMaterial, columnWidth);
                    if(newMaterials[i] != oldMaterial) {
                        Undo.RecordObject(renderer, "Material Changed");
                    }
                }

                renderer.sharedMaterials = newMaterials;
                EditorGUILayout.EndVertical();

                EditorGUILayout.EndHorizontal();

                EditorGUILayout.EndVertical();
            }

            GUILayout.EndScrollView();

            DrawHelpBox("GameObjectViewHelp");
        }

        private Material DrawMaterialField(Material material, float columnWidth) {
            const float buttonWidth = 18f;
            const float spaceWidth = 3f;
            var totalButtonWidth = _currentSwapMode != SwapMode.None ? buttonWidth * 2 : 0;

            EditorGUILayout.BeginHorizontal();

            var fieldWidth = columnWidth - totalButtonWidth;
            switch(_currentSwapMode) {
                case SwapMode.SiblingFolder: {
                    var materialPath = AssetDatabase.GetAssetPath(material);
                    var folderPath = Path.GetDirectoryName(materialPath);
                    var folderName = Path.GetFileName(folderPath);

                    var content = $"{folderName}/";
                    var labelWidth = GUI.skin.label.CalcSize(new GUIContent(content)).x;
                    fieldWidth -= labelWidth + spaceWidth * 3;

                    GUILayout.Label(content, EditorStyles.label, GUILayout.Width(labelWidth));
                    break;
                }
                case SwapMode.SameFolder:
                    fieldWidth -= spaceWidth * 2;
                    break;
                case SwapMode.None:
                default:
                    break;
            }

            var newMaterial = (Material)EditorGUILayout.ObjectField(material, typeof(Material), false, GUILayout.Width(fieldWidth));

            if(_currentSwapMode != SwapMode.None) {
                if(GUILayout.Button("◀", GUILayout.Width(buttonWidth), GUILayout.Height(EditorGUIUtility.singleLineHeight))) {
                    newMaterial = GetMaterialBySwapMode(material, true);
                }
                if(GUILayout.Button("▶", GUILayout.Width(buttonWidth), GUILayout.Height(EditorGUIUtility.singleLineHeight))) {
                    newMaterial = GetMaterialBySwapMode(material, false);
                }
            }

            EditorGUILayout.EndHorizontal();

            return newMaterial;
        }

        private void DrawHelpBox(string key) {
            EditorGUILayout.HelpBox(_localization.GetText(key), MessageType.Info);
        }

        private List<Material> GetDistinctMaterials() {
            return _rootObject.GetComponentsInChildren<Renderer>()
                .SelectMany(r => r.sharedMaterials)
                .Where(m => m)
                .Distinct()
                .ToList();
        }

        private List<GameObject> GetGameObjectsUsingMaterial(Material material) {
            return _rootObject.GetComponentsInChildren<Renderer>()
                .Where(r => r.sharedMaterials.Contains(material))
                .Select(r => r.gameObject)
                .ToList();
        }

        private void ReplaceMaterial(Material oldMaterial, Material newMaterial) {
            var renderers = _rootObject.GetComponentsInChildren<Renderer>();
            foreach(var renderer in renderers) {
                Undo.RecordObject(renderer, "Material Swapped");
                var materials = renderer.sharedMaterials;
                for(var i = 0; i < materials.Length; i++) {
                    if(materials[i] != oldMaterial) continue;
                    materials[i] = newMaterial;
                }

                renderer.sharedMaterials = materials;
            }

            Undo.FlushUndoRecordObjects();
        }

        private Material GetMaterialBySwapMode(Material currentMaterial, bool isPrevious) {
            return _currentSwapMode switch {
                SwapMode.SameFolder => isPrevious ? GetPreviousMaterialInSameFolder(currentMaterial) : GetNextMaterialInSameFolder(currentMaterial),
                SwapMode.SiblingFolder => isPrevious ? GetPreviousMaterialInSiblingFolder(currentMaterial) : GetNextMaterialInSiblingFolder(currentMaterial),
                _ => currentMaterial,
            };
        }

        private static Material GetPreviousMaterialInSameFolder(Material currentMaterial) {
            var materialsInFolder = GetMaterialsInSameFolder(currentMaterial);
            if(materialsInFolder.Count <= 1) return currentMaterial;

            var currentIndex = materialsInFolder.IndexOf(currentMaterial);
            return currentIndex <= 0 ? materialsInFolder[^1] : materialsInFolder[currentIndex - 1];
        }

        private static Material GetNextMaterialInSameFolder(Material currentMaterial) {
            var materialsInFolder = GetMaterialsInSameFolder(currentMaterial);
            if(materialsInFolder.Count <= 1) return currentMaterial;

            var currentIndex = materialsInFolder.IndexOf(currentMaterial);
            return currentIndex >= materialsInFolder.Count - 1 ? materialsInFolder[0] : materialsInFolder[currentIndex + 1];
        }

        private static List<Material> GetMaterialsInSameFolder(Material material) {
            var materialPath = AssetDatabase.GetAssetPath(material);
            var folderPath = Path.GetDirectoryName(materialPath);

            var guids = AssetDatabase.FindAssets("t:Material", new[] { folderPath });
            var materials = guids
                .Select(AssetDatabase.GUIDToAssetPath)
                .Select(AssetDatabase.LoadAssetAtPath<Material>)
                .Where(mat => mat)
                .ToList();

            materials.Sort((x, y) => string.Compare(AssetDatabase.GetAssetPath(x), AssetDatabase.GetAssetPath(y), StringComparison.OrdinalIgnoreCase));

            return materials;
        }

        private static Material GetPreviousMaterialInSiblingFolder(Material currentMaterial) {
            return GetMaterialInSiblingFolder(currentMaterial, true);
        }

        private static Material GetNextMaterialInSiblingFolder(Material currentMaterial) {
            return GetMaterialInSiblingFolder(currentMaterial, false);
        }

        private static Material GetMaterialInSiblingFolder(Material currentMaterial, bool isPrevious) {
            var materialPath = AssetDatabase.GetAssetPath(currentMaterial);
            var folderPath = Path.GetDirectoryName(materialPath);
            var parentFolderPath = Path.GetDirectoryName(folderPath);
            var currentFolderName = Path.GetFileName(folderPath);
            var materialName = currentMaterial.name;

            if(string.IsNullOrEmpty(parentFolderPath)) return currentMaterial;

            var siblingFolders = Directory.GetDirectories(parentFolderPath);
            var sortedFolders = siblingFolders.OrderBy(Path.GetFileName).ToArray();
            var currentFolderIndex = Array.FindIndex(sortedFolders, f => Path.GetFileName(f) == currentFolderName);

            if(currentFolderIndex == -1) return currentMaterial;

            int targetFolderIndex;
            if(isPrevious) {
                targetFolderIndex = (currentFolderIndex - 1 + sortedFolders.Length) % sortedFolders.Length;
            } else {
                targetFolderIndex = (currentFolderIndex + 1) % sortedFolders.Length;
            }

            var targetFolderPath = sortedFolders[targetFolderIndex];

            var targetMaterialPath = Path.Combine(targetFolderPath, materialName + ".mat");
            var targetMaterial = AssetDatabase.LoadAssetAtPath<Material>(targetMaterialPath);

            if(targetMaterial) return targetMaterial;
            var guids = AssetDatabase.FindAssets("t:Material", new[] { targetFolderPath });
            if(guids.Length <= 0) return targetMaterial;
            var firstMaterialPath = AssetDatabase.GUIDToAssetPath(guids[0]);
            targetMaterial = AssetDatabase.LoadAssetAtPath<Material>(firstMaterialPath);

            return targetMaterial;
        }
    }
}
