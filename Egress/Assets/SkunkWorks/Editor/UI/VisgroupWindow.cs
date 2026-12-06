using System.Collections.Generic;
using SkunkWorks.Core;
using SkunkWorks.SkunkWorks.Editor.Visgroups;
using SkunkWorks.Visgroups;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace SkunkWorks.UI {
    /// <summary>
    /// Visgroup panel. Your groups (made from the current selection) and the automatic groups each get a row: a visibility
    /// toggle, the member count, and buttons to select the members, add or remove the selection, or delete the group.
    /// </summary>
    public sealed class VisgroupWindow : EditorWindow {
        private TextField groupNameField;
        private VisualElement customList;
        private VisualElement autoList;
        private bool refreshQueued;

        [MenuItem("Tools/SkunkWorks/Open Visgroups Panel")]
        private static void Open() {
            var window = GetWindow<VisgroupWindow>();
            window.titleContent = new GUIContent("Visgroups");
            window.minSize = new Vector2(260f, 420f);
        }

        private void CreateGUI() {
            VisualElement root = rootVisualElement;
            var tree = AssetLocator.Load<VisualTreeAsset>("VisgroupWindow");
            if (tree == null) {
                root.Add(new HelpBox("VisgroupWindow.uxml could not be found.", HelpBoxMessageType.Error));
                return;
            }

            tree.CloneTree(root);

            groupNameField = root.Q<TextField>("groupNameField");
            customList = root.Q("customList");
            autoList = root.Q("autoList");

            root.Q<Button>("createButton").clicked += CreateFromSelection;
            root.Q<Button>("hideSelectedButton").clicked += () => {
                VisgroupService.SetVisible(Selection.gameObjects, false);
                QueueRefresh();
            };
            root.Q<Button>("showAllButton").clicked += () => {
                SceneVisibilityManager.instance.ShowAll();
                QueueRefresh();
            };

            Subscribe();
            Refresh();
        }

        private void OnDisable() => Unsubscribe();
        private void OnDestroy() => Unsubscribe();

        private void Subscribe() {
            Unsubscribe();
            EditorApplication.hierarchyChanged += QueueRefresh;
            Undo.undoRedoPerformed += QueueRefresh;
            SceneVisibilityManager.visibilityChanged += QueueRefresh;
        }

        private void Unsubscribe() {
            EditorApplication.hierarchyChanged -= QueueRefresh;
            Undo.undoRedoPerformed -= QueueRefresh;
            SceneVisibilityManager.visibilityChanged -= QueueRefresh;
        }

        /// <summary>The hierarchy changes constantly while you work, so rebuild at most once per burst.</summary>
        private void QueueRefresh() {
            if (refreshQueued || customList == null) return;
            refreshQueued = true;
            rootVisualElement.schedule.Execute(Refresh).ExecuteLater(100);
        }

        private void Refresh() {
            refreshQueued = false;
            if (customList == null) return;

            customList.Clear();
            autoList.Clear();

            SortedDictionary<string, List<GameObject>> groups = VisgroupService.CollectGroups();
            if (groups.Count == 0) {
                var empty = new Label("No groups yet. Select objects, type a name above and click Create.");
                empty.style.whiteSpace = WhiteSpace.Normal;
                empty.style.opacity = 0.7f;
                customList.Add(empty);
            }

            foreach (KeyValuePair<string, List<GameObject>> pair in groups) customList.Add(BuildRow(pair.Key, pair.Value, true));

            foreach (AutoVisgroups.Group auto in AutoVisgroups.All) {
                List<GameObject> members = auto.Collect();
                if (members.Count > 0) autoList.Add(BuildRow(auto.Name, members, false));
            }
        }

        private VisualElement BuildRow(string groupName, List<GameObject> members, bool custom) {
            bool anyVisible = VisgroupService.IsAnyVisible(members);
            bool partial = anyVisible && !VisgroupService.IsAllVisible(members);

            var row = new VisualElement();
            row.AddToClassList("sw-row");
            row.style.marginBottom = 2;

            var visibleToggle = new Toggle { value = anyVisible, tooltip = "Show or hide this group in the Scene view." };
            visibleToggle.RegisterValueChangedCallback(evt => {
                VisgroupService.SetVisible(members, evt.newValue);
                QueueRefresh();
            });
            row.Add(visibleToggle);

            var label = new Label($"{groupName} ({members.Count}){(partial ? "  - partly hidden" : string.Empty)}");
            label.style.flexGrow = 1;
            label.style.overflow = Overflow.Hidden;
            row.Add(label);

            row.Add(SmallButton("Sel", "Select every object in this group.", () => Selection.objects = members.ToArray()));

            if (custom) {
                row.Add(SmallButton("+", "Add the selected objects to this group.", () => {
                    VisgroupService.AddTo(groupName, Selection.gameObjects);
                    QueueRefresh();
                }));
                row.Add(SmallButton("-", "Remove the selected objects from this group.", () => {
                    VisgroupService.RemoveFrom(groupName, Selection.gameObjects);
                    QueueRefresh();
                }));
                row.Add(SmallButton("x", "Delete this group. The objects stay, only the grouping goes.", () => {
                    if (!EditorUtility.DisplayDialog("Delete Visgroup", $"Delete '{groupName}'? The objects are kept.", "Delete", "Cancel")) return;
                    VisgroupService.Delete(groupName, members);
                    QueueRefresh();
                }));
            }

            return row;
        }

        private static Button SmallButton(string text, string tooltip, System.Action onClick) {
            var button = new Button(onClick) { text = text, tooltip = tooltip };
            button.style.width = 30;
            button.style.marginLeft = 2;
            button.style.marginRight = 0;
            return button;
        }

        private void CreateFromSelection() {
            string groupName = groupNameField.value.Trim();
            if (string.IsNullOrEmpty(groupName)) {
                SkunkLog.Info("Type a name for the visgroup first.");
                return;
            }

            GameObject[] selection = Selection.gameObjects;
            if (selection.Length == 0) {
                SkunkLog.Info("Select the objects you want in the group first.");
                return;
            }

            VisgroupService.AddTo(groupName, selection);
            groupNameField.value = string.Empty;
            QueueRefresh();
        }
    }
}