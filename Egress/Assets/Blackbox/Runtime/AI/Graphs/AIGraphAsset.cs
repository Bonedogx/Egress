using System;
using System.Collections.Generic;
using UnityEngine;

namespace Blackbox.Runtime.AI.Graphs {
    [CreateAssetMenu(fileName = "New AI Graph", menuName = "Blackbox/AI/Graph")]
    public class AIGraphAsset : ScriptableObject {
        [SerializeField] private AIGraphType graphType = AIGraphType.BehaviourTree;

        [SerializeField] private string graphId;

        [SerializeField] private List<AIGraphNodeData> nodes = new();

        [SerializeField] private List<AIGraphEdgeData> edges = new();

        public AIGraphType GraphType => graphType;
        public string GraphId => graphId;

        public IReadOnlyList<AIGraphNodeData> Nodes => nodes;
        public IReadOnlyList<AIGraphEdgeData> Edges => edges;

        private void OnValidate() {
            EnsureGraphId();
        }

        public void EnsureGraphId() {
            if (string.IsNullOrWhiteSpace(graphId))
                graphId = Guid.NewGuid().ToString("N");
        }

        public void SetGraphType(AIGraphType type) {
            graphType = type;
        }

        public AIGraphNodeData AddNode(string typeId, string displayName, Vector2 position, AIGraphNodeSettings settings = null) {
            AIGraphNodeData node = new(typeId, displayName, position, settings);
            nodes.Add(node);
            return node;
        }

        public AIGraphEdgeData AddEdge(
            string outputNodeId,
            string outputPortId,
            string inputNodeId,
            string inputPortId) {
            if (!ContainsNode(outputNodeId) || !ContainsNode(inputNodeId)) {
                throw new ArgumentException("Both connected nodes must belong to this graph.");
            }

            AIGraphEdgeData edge = new(outputNodeId, outputPortId, inputNodeId, inputPortId);
            edges.Add(edge);
            return edge;
        }

        public void SetNodePosition(string nodeId, Vector2 position) {
            foreach (AIGraphNodeData node in nodes) {
                if (node.Id != nodeId)
                    continue;

                node.SetPosition(position);
                return;
            }
        }

        public bool RemoveNode(string nodeId) {
            int removed = nodes.RemoveAll(node => node.Id == nodeId);

            edges.RemoveAll(edge => edge.OutputNodeId == nodeId || edge.InputNodeId == nodeId);

            return removed > 0;
        }

        public bool RemoveEdge(string edgeId) {
            return edges.RemoveAll(edge => edge.Id == edgeId) > 0;
        }

        private bool ContainsNode(string nodeId) {
            return nodes.Exists(node => node.Id == nodeId);
        }
    }
}