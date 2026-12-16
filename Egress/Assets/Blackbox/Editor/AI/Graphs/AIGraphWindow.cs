using System;
using System.Collections.Generic;
using Blackbox.Runtime.AI.Graphs;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Blackbox.Editor.AI.Graphs {
    public class AIGraphWindow : EditorWindow {
        [SerializeField] private AIGraphAsset graphAsset;

        private ObjectField graphField;
        private EnumField graphTypeField;

        private VisualElement workspaceContainer;
        private VisualElement graphColumn;
        private VisualElement graphContainer;

        private AIGraphView graphView;
        private AIGraphNodeInspector nodeInspector;
        private AIGraphDiagnosticsView diagnosticsView;

        [MenuItem("Tools/Blackbox/AI Graph Editor")]
        public static void Open() {
            AIGraphWindow window =
                GetWindow<AIGraphWindow>();

            window.titleContent =
                new GUIContent("Blackbox AI");

            window.Show();
        }

        private void OnEnable() {
            Undo.undoRedoPerformed += OnUndoRedo;
        }

        private void OnDisable() {
            Undo.undoRedoPerformed -= OnUndoRedo;
        }

        public void CreateGUI() {
            rootVisualElement.Clear();

            rootVisualElement.style.flexDirection =
                FlexDirection.Column;

            CreateToolbar();
            CreateWorkspace();

            RefreshGraph();
        }

        #region Toolbar

        private void CreateToolbar() {
            Toolbar toolbar = new();

            graphField = new ObjectField("Graph") {
                objectType = typeof(AIGraphAsset),
                allowSceneObjects = false
            };

            graphField.style.minWidth = 260;

            graphField.RegisterValueChangedCallback(evt => { SelectGraph(evt.newValue as AIGraphAsset); });

            toolbar.Add(graphField);

            graphTypeField = new EnumField(
                "Type",
                AIGraphType.BehaviourTree);

            graphTypeField.RegisterValueChangedCallback(
                OnGraphTypeChanged);

            toolbar.Add(graphTypeField);

            toolbar.Add(new ToolbarButton(CreateGraph) {
                text = "New Graph"
            });

            toolbar.Add(new ToolbarButton(SaveGraph) {
                text = "Save"
            });

            toolbar.Add(new ToolbarButton(FrameAll) {
                text = "Frame All"
            });

            rootVisualElement.Add(toolbar);
        }

        private void OnGraphTypeChanged(
            ChangeEvent<System.Enum> evt) {
            if (graphAsset == null)
                return;

            Undo.RecordObject(
                graphAsset,
                "Change AI Graph Type");

            graphAsset.SetGraphType(
                (AIGraphType)evt.newValue);

            EditorUtility.SetDirty(graphAsset);

            RefreshGraph();
        }

        #endregion

        #region Workspace

        private void CreateWorkspace() {
            workspaceContainer = new VisualElement();

            workspaceContainer.style.flexDirection =
                FlexDirection.Row;

            workspaceContainer.style.flexGrow = 1;

            // Canvas and diagnostics column.

            graphColumn = new VisualElement();

            graphColumn.style.flexDirection =
                FlexDirection.Column;

            graphColumn.style.flexGrow = 1;
            graphColumn.style.minWidth = 300;

            graphContainer = new VisualElement {
                name = "GraphContainer"
            };

            graphContainer.style.flexGrow = 1;

            diagnosticsView =
                new AIGraphDiagnosticsView(OnDiagnosticSelected);

            // Inspector column.

            nodeInspector = new AIGraphNodeInspector(() => graphView?.RefreshDiagnostics());

            graphColumn.Add(graphContainer);
            graphColumn.Add(diagnosticsView);

            workspaceContainer.Add(graphColumn);
            workspaceContainer.Add(nodeInspector);

            rootVisualElement.Add(workspaceContainer);
        }

        private void OnNodeSelectionChanged(
            AIGraphNodeData nodeData) {
            if (nodeData == null) {
                nodeInspector.ClearSelection();
                return;
            }

            nodeInspector.ShowNode(graphAsset, nodeData);
        }

        private void OnGraphDiagnosticsChanged(
            IReadOnlyList<AIGraphValidationIssue> issues) {
            diagnosticsView.SetIssues(issues);
        }

        private void OnDiagnosticSelected(string nodeId) {
            graphView?.SelectNode(nodeId);
        }

        #endregion

        #region Asset Management

        private void CreateGraph() {
            string path = EditorUtility.SaveFilePanelInProject(
                "Create Blackbox AI Graph",
                "New AI Graph",
                "asset",
                "Choose where to save the new AI graph.");

            if (string.IsNullOrEmpty(path))
                return;

            AIGraphAsset newAsset =
                ScriptableObject.CreateInstance<AIGraphAsset>();

            newAsset.SetGraphType(
                AIGraphType.BehaviourTree);

            newAsset.EnsureGraphId();

            AssetDatabase.CreateAsset(newAsset, path);
            AssetDatabase.SaveAssets();

            SelectGraph(newAsset);

            EditorGUIUtility.PingObject(newAsset);
        }

        private void SelectGraph(AIGraphAsset asset) {
            graphAsset = asset;

            if (graphAsset != null) {
                graphAsset.EnsureGraphId();
                EditorUtility.SetDirty(graphAsset);
            }

            if (graphField != null)
                graphField.SetValueWithoutNotify(graphAsset);

            RefreshGraph();
        }

        private void SaveGraph() {
            if (graphAsset == null)
                return;

            EditorUtility.SetDirty(graphAsset);

            AssetDatabase.SaveAssets();
        }

        #endregion

        #region Graph View

        private void RefreshGraph() {
            if (graphContainer == null)
                return;

            graphContainer.Clear();

            graphView = null;

            nodeInspector?.ClearSelection();

            diagnosticsView?.SetIssues(
                Array.Empty<AIGraphValidationIssue>());

            graphTypeField?.SetEnabled(graphAsset != null);

            if (graphAsset == null) {
                graphContainer.Add(new HelpBox(
                    "Create a new AI Graph or assign an existing graph asset.",
                    HelpBoxMessageType.Info));

                return;
            }

            graphTypeField?.SetValueWithoutNotify(
                graphAsset.GraphType);

            graphView = new AIGraphView(graphAsset);

            graphView.NodeSelectionChanged +=
                OnNodeSelectionChanged;

            graphView.DiagnosticsChanged +=
                OnGraphDiagnosticsChanged;

            graphContainer.Add(graphView);

            // The initial validation occurs in the graph view constructor,
            // before the diagnostics event is subscribed.
            diagnosticsView.SetIssues(
                graphView.ValidateGraph());
        }

        private void FrameAll() {
            graphView?.FrameAll();
        }

        private void OnUndoRedo() {
            RefreshGraph();
        }

        #endregion
    }
}