using System;
using System.Linq;
using System.Collections.Generic;
using Blackbox.Runtime.AI.Graphs;
using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;

namespace Blackbox.Editor.AI.Graphs {
    public class AIGraphView : GraphView {
        private readonly AIGraphAsset graphAsset;
        private readonly AIGraphEditorAdapter adapter;

        private readonly Dictionary<string, AIGraphNodeView> nodeViews = new();

        public event Action<AIGraphNodeData> NodeSelectionChanged;

        public event Action<IReadOnlyList<AIGraphValidationIssue>> DiagnosticsChanged;

        public AIGraphView(AIGraphAsset asset) {
            graphAsset = asset;

            adapter = AIGraphEditorAdapterRegistry.GetAdapter(graphAsset.GraphType);

            style.flexGrow = 1;

            SetupZoom(ContentZoomer.DefaultMinScale, ContentZoomer.DefaultMaxScale);

            UnityEngine.UIElements.VisualElementExtensions.AddManipulator(
                this, new ContentDragger());

            UnityEngine.UIElements.VisualElementExtensions.AddManipulator(
                this, new SelectionDragger());

            UnityEngine.UIElements.VisualElementExtensions.AddManipulator(
                this, new RectangleSelector());

            GridBackground grid = new GridBackground();

            Insert(0, grid);
            grid.StretchToParentSize();

            viewDataKey = graphAsset.GraphId;

            graphViewChanged = HandleGraphViewChanged;

            LoadGraph();
        }

        #region Loading

        public void LoadGraph() {
            graphViewChanged = null;

            foreach (GraphElement element in graphElements.ToList()) {
                if (element is Edge edge) {
                    edge.input?.Disconnect(edge);
                    edge.output?.Disconnect(edge);
                }

                RemoveElement(element);
            }

            nodeViews.Clear();

            foreach (AIGraphNodeData nodeData in graphAsset.Nodes) {
                AIGraphNodeView nodeView =
                    adapter.CreateNodeView(nodeData);

                nodeView.SelectionStateChanged =
                    HandleNodeSelectionChanged;

                if (nodeViews.ContainsKey(nodeData.Id))
                    continue;

                nodeViews.Add(nodeData.Id, nodeView);

                AddElement(nodeView);
            }

            foreach (AIGraphEdgeData edgeData in graphAsset.Edges) {
                if (!nodeViews.TryGetValue(
                        edgeData.OutputNodeId,
                        out AIGraphNodeView outputNode))
                    continue;

                if (!nodeViews.TryGetValue(
                        edgeData.InputNodeId,
                        out AIGraphNodeView inputNode))
                    continue;

                if (outputNode.OutputPort == null ||
                    inputNode.InputPort == null)
                    continue;

                Edge edge = outputNode.OutputPort.ConnectTo(
                    inputNode.InputPort);

                edge.userData = edgeData.Id;

                AddElement(edge);
            }

            graphViewChanged = HandleGraphViewChanged;

            RefreshDiagnostics();
        }

        #endregion

        #region Node Creation

        public override void BuildContextualMenu(
            ContextualMenuPopulateEvent evt) {
            base.BuildContextualMenu(evt);

            Vector2 position =
                contentViewContainer.WorldToLocal(evt.mousePosition);

            evt.menu.AppendSeparator();

            adapter.PopulateContextualMenu(
                graphAsset,
                evt,
                position,
                AddNode);
        }

        private void AddNode(
            AIGraphNodeDescriptor descriptor,
            Vector2 position) {
            if (!adapter.CanCreateNode(graphAsset, descriptor))
                return;

            Undo.RecordObject(
                graphAsset,
                "Add AI Graph Node");

            AIGraphNodeData nodeData = graphAsset.AddNode(
                descriptor.TypeId,
                descriptor.DisplayName,
                position,
                descriptor.CreateSettings());

            AIGraphNodeView nodeView =
                adapter.CreateNodeView(nodeData);

            nodeView.SelectionStateChanged =
                HandleNodeSelectionChanged;

            nodeViews.Add(nodeData.Id, nodeView);

            AddElement(nodeView);

            EditorUtility.SetDirty(graphAsset);

            RefreshDiagnostics();
        }

        #endregion

        #region Selection

        private void HandleNodeSelectionChanged() {
            List<AIGraphNodeView> selectedNodes = selection
                .OfType<AIGraphNodeView>()
                .ToList();

            AIGraphNodeData selectedNode =
                selectedNodes.Count == 1
                    ? selectedNodes[0].Data
                    : null;

            NodeSelectionChanged?.Invoke(selectedNode);
        }

        public void SelectNode(string nodeId) {
            if (string.IsNullOrWhiteSpace(nodeId))
                return;

            if (!nodeViews.TryGetValue(
                    nodeId,
                    out AIGraphNodeView nodeView))
                return;

            ClearSelection();

            AddToSelection(nodeView);

            FrameSelection();
        }

        #endregion

        #region Diagnostics

        public IReadOnlyList<AIGraphValidationIssue> ValidateGraph() {
            return adapter.Validate(graphAsset);
        }

        public void RefreshDiagnostics() {
            DiagnosticsChanged?.Invoke(ValidateGraph());
        }

        #endregion

        #region Connections

        public override List<Port> GetCompatiblePorts(
            Port startPort,
            NodeAdapter nodeAdapter) {
            return ports.ToList().Where(port =>
                adapter.CanConnect(
                    graphAsset,
                    startPort,
                    port)
            ).ToList();
        }

        #endregion

        #region Graph Changes

        private GraphViewChange HandleGraphViewChanged(
            GraphViewChange change) {
            bool hasChanges =
                (change.edgesToCreate?.Count > 0) ||
                (change.elementsToRemove?.Count > 0) ||
                (change.movedElements?.Count > 0);

            if (!hasChanges)
                return change;

            Undo.RecordObject(
                graphAsset,
                "Modify AI Graph");

            // Save connections.

            if (change.edgesToCreate != null) {
                foreach (Edge edge in change.edgesToCreate) {
                    if (edge.output?.node is not AIGraphNodeView outputNode)
                        continue;

                    if (edge.input?.node is not AIGraphNodeView inputNode)
                        continue;

                    AIGraphEdgeData edgeData = graphAsset.AddEdge(
                        outputNode.Data.Id,
                        edge.output.viewDataKey,
                        inputNode.Data.Id,
                        edge.input.viewDataKey);

                    edge.userData = edgeData.Id;
                }
            }

            // Remove nodes and edges.

            if (change.elementsToRemove != null) {
                foreach (GraphElement element in change.elementsToRemove) {
                    if (element is Edge edge &&
                        edge.userData is string edgeId) {
                        graphAsset.RemoveEdge(edgeId);
                    }

                    if (element is AIGraphNodeView node) {
                        graphAsset.RemoveNode(node.Data.Id);
                        nodeViews.Remove(node.Data.Id);
                    }
                }
            }

            // Save node positions.

            if (change.movedElements != null) {
                foreach (GraphElement element in change.movedElements) {
                    if (element is not AIGraphNodeView node)
                        continue;

                    graphAsset.SetNodePosition(
                        node.Data.Id,
                        node.GetPosition().position);
                }
            }

            EditorUtility.SetDirty(graphAsset);

            RefreshDiagnostics();

            return change;
        }

        #endregion
    }
}