// using System;
// using Blackbox.Core.Logger;
// using Blackbox.Runtime.SceneSystem;
// using UnityEditor;
// using UnityEngine;
//
// namespace Blackbox.Editor.Inspector.SceneSystem {
//     [CustomEditor(typeof(SceneLoader))]
//     public class SceneLoaderEditor : UnityEditor.Editor {
//         public override void OnInspectorGUI() {
//             DrawDefaultInspector();
//
//             if (!EditorApplication.isPlaying)
//                 return;
//
//             SceneLoader sceneLoader = (SceneLoader)target;
//
//             EditorGUILayout.Space(10);
//             EditorGUILayout.LabelField("Scene Loader Debug", EditorStyles.boldLabel);
//
//             if (GUILayout.Button("Load Configured Mode")) {
//                 LoadConfigured(sceneLoader);
//             }
//
//             if (GUILayout.Button("Load Single Scene")) {
//                 LoadSingleScene(sceneLoader);
//             }
//
//             DrawSceneGroupButtons(sceneLoader);
//         }
//
//         private void DrawSceneGroupButtons(SceneLoader sceneLoader) {
//             SerializedProperty groups = serializedObject.FindProperty("sceneGroups");
//
//             if (groups == null || !groups.isArray || groups.arraySize == 0)
//                 return;
//
//             EditorGUILayout.Space(5);
//
//             EditorGUILayout.LabelField("Scene Groups", EditorStyles.boldLabel);
//
//             for (int i = 0; i < groups.arraySize; i++) {
//                 SerializedProperty group = groups.GetArrayElementAtIndex(i);
//                 SerializedProperty groupName = group.FindPropertyRelative("groupName");
//
//                 string name = 
//                     groupName != null 
//                     && !string.IsNullOrWhiteSpace(groupName.stringValue) 
//                         ? groupName.stringValue : $"Scene Group {i}";
//
//                 int groupIndex = i;
//
//                 if (GUILayout.Button($"Load: {name}")) {
//                     LoadSceneGroup(sceneLoader, groupIndex);
//                 }
//             }
//         }
//
//         private static async void LoadConfigured(SceneLoader loader) {
//             try {
//                 await loader.Load();
//             }
//             catch (Exception exception) {
//                 CustomLogger.LogError(true, $"SceneLoaderEditor: Load failed. {exception}");
//             }
//         }
//
//         private static async void LoadSceneGroup(
//             SceneLoader loader,
//             int index) {
//             try {
//                 await loader.LoadSceneGroup(index);
//             }
//             catch (Exception exception) {
//                 CustomLogger.LogError(true, $"SceneLoaderEditor: Scene group load failed. {exception}");
//             }
//         }
//
//         private static async void LoadSingleScene(SceneLoader loader) {
//             try {
//                 await loader.LoadSingleScene();
//             }
//             catch (Exception exception) {
//                 CustomLogger.LogError(true, $"SceneLoaderEditor: Single scene load failed. {exception}");
//             }
//         }
//     }
// }