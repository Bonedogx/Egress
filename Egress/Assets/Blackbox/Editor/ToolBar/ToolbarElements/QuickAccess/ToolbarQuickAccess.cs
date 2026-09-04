using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Blackbox.Editor.ToolBar.ToolbarElements.QuickAccess.Data;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Toolbars;
using UnityEngine;
using Object = UnityEngine.Object;
using Scene = UnityEngine.SceneManagement.Scene;

namespace Blackbox.Editor.ToolBar.ToolbarElements.QuickAccess {
    internal sealed class ToolbarQuickAccess : BaseToolbarElement {
        private GUIContent _buttonContent;

        protected override string Name => "Quick Access";
        protected override string Tooltip => "Access recently selected assets, GameObjects and scenes.";
        private List<string> _elements;
        private string _buttonText;
        private string _buttonTooltip;
        private Texture2D _buttonIcon;


        public override IEnumerable<MainToolbarElement> GetDescriptors() {
            yield return new MainToolbarDropdown(
                new MainToolbarContent(_buttonText, _buttonIcon, _buttonTooltip),
                rect => BuildQuickAccessMenu().ShowAsContext());
        } 

        private static int GetCategorySortOrder(string category) {
            return category switch {
                "Scenes" => 0,
                "Hierarchy" => 1,
                "Prefabs" => 2,
                "Scripts" => 3,
                "ScriptableObjects" => 4,
                "Folders" => 5,
                "Animators" => 6,
                "Others" => 99,
                _ => 10,
            };
        }

        private static GenericMenu BuildQuickAccessMenu() {
            var menu = new GenericMenu();
            List<QuickAccessItem> recentItems = QuickAccessManager.Instance.GetRecentItems();

            if (recentItems.Count == 0) {
                menu.AddDisabledItem(new GUIContent("No recent items"));
            }
            else {
                IOrderedEnumerable<IGrouping<string, QuickAccessItem>> groupedItems = recentItems
                    .GroupBy(QuickAccessManager.GetCategoryKey)
                    .OrderBy(static g => GetCategorySortOrder(g.Key));

                foreach (IGrouping<string, QuickAccessItem> group in groupedItems) {
                    string category = group.Key;

                    foreach (QuickAccessItem item in group) {
                        AddMenuItem(menu, item, category);
                    }
                }
            }

            menu.AddSeparator("");
            menu.AddItem(new GUIContent("Clear History"), false, QuickAccessManager.Instance.ClearHistory);

            return menu;
        }

        private static void AddMenuItem(GenericMenu menu, QuickAccessItem item, string category) {
            Object obj = item.GetObject();

            if (obj == null) {
                return;
            }

            var content = new GUIContent($"{category}/{item.displayName}");

            bool isEnabled = true;

            if (item.ItemType == QuickAccessItemType.GameObject) {
                var go = (GameObject)obj;
                Scene scene = go.scene;

                if (!scene.isLoaded) {
                    content.text += $" ({scene.name})";
                    isEnabled = false;
                }
            }

            if (isEnabled) {
                menu.AddItem(content, false, () => SelectItem(item));
            }
            else {
                menu.AddDisabledItem(content);
            }
        }

        private static void SelectItem(QuickAccessItem item) {
            Object obj = item.GetObject();

            if (obj == null) {
                Debug.LogWarning($"[CustomToolbar] Quick Access item '{item.displayName}' could not be found.");

                return;
            }

            if (obj is DefaultAsset && AssetDatabase.IsValidFolder(AssetDatabase.GetAssetPath(obj))) {
                Type projectWindow = typeof(EditorWindow).Assembly.GetType("UnityEditor.ProjectBrowser");
                EditorWindow projectBrowser = EditorWindow.GetWindow(projectWindow);
                MethodInfo showFolderMethod = projectWindow.GetMethod("ShowFolderContents",
                    BindingFlags.Instance | BindingFlags.NonPublic);

                if (showFolderMethod != null) {
                    showFolderMethod.Invoke(projectBrowser, new object[] { obj.GetEntityId(), false });
                }
                else {
                    Selection.activeObject = obj;
                    EditorGUIUtility.PingObject(obj);
                }

                return;
            }

            switch (item.ItemType) {
                case QuickAccessItemType.Scene:
                    if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) {
                        EditorSceneManager.OpenScene(item.scenePath, OpenSceneMode.Single);
                    }

                    break;

                case QuickAccessItemType.Asset:
                    Selection.activeObject = obj;
                    EditorGUIUtility.PingObject(obj);

                    if (obj is GameObject) {
                        AssetDatabase.OpenAsset(obj);
                    }

                    break;

                case QuickAccessItemType.GameObject:
                    var go = (GameObject)obj;

                    if (go.scene.isLoaded) {
                        Selection.activeGameObject = go;
                        EditorGUIUtility.PingObject(go);
                        SceneView.FrameLastActiveSceneView();
                    }

                    break;
            }
        }
    }
}