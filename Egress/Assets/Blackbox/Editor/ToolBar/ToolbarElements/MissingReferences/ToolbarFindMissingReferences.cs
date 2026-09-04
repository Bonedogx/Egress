using System.Collections.Generic;
using Blackbox.Editor.ToolBar.ToolbarElements.MissingReferences.Data;
using Blackbox.Editor.ToolBar.ToolbarElements.MissingReferences.Window;
using UnityEditor;
using UnityEditor.Toolbars;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Blackbox.Editor.ToolBar.ToolbarElements.MissingReferences {
    internal sealed class ToolbarFindMissingReferences : BaseToolbarElement {
        private GUIContent _buttonContent;
        private static bool _isScanning;
        private static int currentIndex;
        private static List<GameObject> allObjectsToScan;
        private static Dictionary<GameObject, List<MissingReferenceInfo>> scanResults;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState() {
            _isScanning = false;
            allObjectsToScan = null;
            scanResults = null;
            scanResults = new Dictionary<GameObject, List<MissingReferenceInfo>>();
            currentIndex = 0;
        }

        protected override string Name => "Find Missing References";
        protected override string Tooltip => "Scan the scene and opens a window with the missing references.";

        private static readonly HashSet<string> IgnoredComponentTypes = new() {
            "UniversalAdditionalCameraData", "UniversalAdditionalLightData",
        };

        private static readonly HashSet<string> IgnoredFieldNames = new() {
            "m_VolumeTrigger"
        };

        public override void OnInit() {
            EditorApplication.update -= UpdateScan;
            EditorApplication.update += UpdateScan;
        }
        
        public override IEnumerable<MainToolbarElement> GetDescriptors() {
            var icon = EditorGUIUtility.IconContent("d_Search Icon").image as Texture2D;
            string tooltip = _isScanning ? "Scanning in progress..." : Tooltip;
            yield return new MainToolbarButton(
                new MainToolbarContent(_isScanning ? "Scanning..." : "", icon, tooltip),
                StartScan) {
                enabled = !EditorApplication.isPlayingOrWillChangePlaymode && !_isScanning
            };
        }

        private static void StartScan() {
            if (_isScanning) {
                return;
            }

            Scene scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            GameObject[] allGameObjects = scene.GetRootGameObjects();

            allObjectsToScan = new List<GameObject>();

            foreach (GameObject rootGo in allGameObjects) {
                CollectAllGameObjects(rootGo, allObjectsToScan);
            }

            scanResults = new Dictionary<GameObject, List<MissingReferenceInfo>>();
            currentIndex = 0;
            _isScanning = true;
        }

        private static void UpdateScan() {
            if (!_isScanning) {
                return;
            }

            const int objectsPerFrame = 5;
            int endIndex = Mathf.Min(currentIndex + objectsPerFrame, allObjectsToScan.Count);

            for (int i = currentIndex; i < endIndex; i++) {
                float progress = (float)i / allObjectsToScan.Count;
                string progressText = $"Scanning objects... ({i + 1}/{allObjectsToScan.Count})";

                if (EditorUtility.DisplayCancelableProgressBar("Finding Missing References", progressText, progress)) {
                    FinishScan();

                    return;
                }

                ScanSingleGameObject(allObjectsToScan[i], scanResults);
            }

            currentIndex = endIndex;

            if (currentIndex >= allObjectsToScan.Count) {
                FinishScan();
            }
        }

        private static void FinishScan() {
            EditorUtility.ClearProgressBar();
            _isScanning = false;

            MissingReferencesWindow.ShowWindow(scanResults);

            allObjectsToScan = null;
            scanResults = null;
        }

        private static void CollectAllGameObjects(GameObject parent, List<GameObject> collection) {
            collection.Add(parent);

            foreach (Transform child in parent.transform) {
                CollectAllGameObjects(child.gameObject, collection);
            }
        }

        private static void ScanSingleGameObject(GameObject go,
            Dictionary<GameObject, List<MissingReferenceInfo>> results) {
            MonoBehaviour[] components = go.GetComponents<MonoBehaviour>();

            foreach (MonoBehaviour component in components) {
                if (component == null) {
                    AddResult(go, new MissingReferenceInfo { IsScriptMissing = true }, results);

                    continue;
                }

                if (IgnoredComponentTypes.Contains(component.GetType().Name)) {
                    continue;
                }

                var serializedObject = new SerializedObject(component);
                SerializedProperty property = serializedObject.GetIterator();

                while (property.NextVisible(true)) {
                    if (property.propertyType != SerializedPropertyType.ObjectReference ||
                        property.objectReferenceValue != null) {
                        continue;
                    }

                    if (IgnoredFieldNames.Contains(property.name)) {
                        continue;
                    }

                    AddResult(go, new MissingReferenceInfo {
                        ComponentName = component.GetType().Name,
                        FieldName = property.displayName,
                        IsScriptMissing = false
                    }, results);
                }
            }
        }

        private static void AddResult(GameObject go, MissingReferenceInfo info,
            Dictionary<GameObject, List<MissingReferenceInfo>> results) {
            if (!results.ContainsKey(go)) {
                results[go] = new List<MissingReferenceInfo>();
            }

            results[go].Add(info);
        }
    }
}