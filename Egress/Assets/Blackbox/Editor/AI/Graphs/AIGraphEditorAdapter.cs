using System;
using System.Collections.Generic;
using System.Linq;
using Blackbox.Runtime.AI.Graphs;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;

namespace Blackbox.Editor.AI.Graphs {
    public abstract class AIGraphEditorAdapter {
        public abstract AIGraphType GraphType { get; }

        public virtual string DisplayName => GraphType.ToString();

        public virtual IReadOnlyList<AIGraphNodeDescriptor> GetNodeDescriptors() {
            return AIGraphNodeRegistry.GetNodes(GraphType);
        }

        public virtual bool CanCreateNode(AIGraphAsset asset, AIGraphNodeDescriptor descriptor) {
            return true;
        }

        public virtual Port.Capacity GetPortCapacity(AIGraphNodeDescriptor descriptor, Direction direction) {
            return Port.Capacity.Multi;
        }

        public virtual AIGraphNodeView CreateNodeView(AIGraphNodeData data) {
            AIGraphNodeRegistry.TryGetNode(GraphType, data.TypeId, out AIGraphNodeDescriptor descriptor);

            Port.Capacity inputCapacity = descriptor == null
                ? Port.Capacity.Multi
                : GetPortCapacity(descriptor, Direction.Input);

            Port.Capacity outputCapacity = descriptor == null
                ? Port.Capacity.Multi
                : GetPortCapacity(descriptor, Direction.Output);

            return new AIGraphNodeView(data, descriptor, inputCapacity, outputCapacity);
        }

        public virtual bool CanConnect(AIGraphAsset asset, Port startPort, Port candidatePort) {
            if (startPort == null || candidatePort == null)
                return false;

            if (startPort.node == candidatePort.node)
                return false;

            if (startPort.direction == candidatePort.direction)
                return false;

            if (startPort.portType != candidatePort.portType)
                return false;

            Port outputPort = startPort.direction == Direction.Output
                ? startPort
                : candidatePort;

            Port inputPort = startPort.direction == Direction.Input
                ? startPort
                : candidatePort;

            if (outputPort.capacity == Port.Capacity.Single &&
                outputPort.connections.Any())
                return false;

            if (inputPort.capacity == Port.Capacity.Single &&
                inputPort.connections.Any())
                return false;

            return true;
        }

        public virtual void PopulateContextualMenu(
            AIGraphAsset asset,
            ContextualMenuPopulateEvent evt,
            Vector2 position,
            Action<AIGraphNodeDescriptor, Vector2> createNode) {
            IReadOnlyList<AIGraphNodeDescriptor> descriptors =
                GetNodeDescriptors();

            int availableCount = 0;

            foreach (AIGraphNodeDescriptor descriptor in descriptors) {
                if (!CanCreateNode(asset, descriptor))
                    continue;

                availableCount++;

                string path = string.IsNullOrWhiteSpace(descriptor.Category)
                    ? descriptor.DisplayName
                    : $"{descriptor.Category}/{descriptor.DisplayName}";

                evt.menu.AppendAction(
                    path,
                    _ => createNode(descriptor, position));
            }

            if (availableCount == 0) {
                evt.menu.AppendAction(
                    "No registered nodes",
                    _ => { },
                    DropdownMenuAction.Status.Disabled);
            }
        }

        public virtual IReadOnlyList<AIGraphValidationIssue> Validate(
            AIGraphAsset asset) {
            return Array.Empty<AIGraphValidationIssue>();
        }
    }

    public enum AIGraphValidationSeverity {
        Info,
        Warning,
        Error
    }

    public sealed class AIGraphValidationIssue {
        public AIGraphValidationSeverity Severity { get; }
        public string Message { get; }
        public string NodeId { get; }

        public AIGraphValidationIssue(
            AIGraphValidationSeverity severity,
            string message,
            string nodeId = null) {
            Severity = severity;
            Message = message;
            NodeId = nodeId;
        }
    }
}