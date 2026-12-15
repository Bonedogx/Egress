using System;
using Blackbox.Runtime.AI.Graphs;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;

namespace Blackbox.Editor.AI.Graphs {
    public class AIGraphNodeView : Node {
        public const string InputPortId = "input";
        public const string OutputPortId = "output";

        public AIGraphNodeData Data { get; }

        public Port InputPort { get; private set; }
        public Port OutputPort { get; private set; }
        
        public Action SelectionStateChanged { get; set; }

        public AIGraphNodeView(
            AIGraphNodeData data,
            AIGraphNodeDescriptor descriptor,
            Port.Capacity inputCapacity,
            Port.Capacity outputCapacity) {
            Data = data;

            bool hasInput = descriptor == null || descriptor.HasInput;
            bool hasOutput = descriptor == null || descriptor.HasOutput;

            title = descriptor == null
                ? $"{data.DisplayName} (Missing)"
                : descriptor.DisplayName;

            viewDataKey = data.Id;

            capabilities |=
                Capabilities.Movable |
                Capabilities.Deletable |
                Capabilities.Selectable;

            if (hasInput) {
                InputPort = CreatePort(
                    Direction.Input,
                    InputPortId,
                    "Input",
                    inputCapacity);

                inputContainer.Add(InputPort);
            }

            if (hasOutput) {
                OutputPort = CreatePort(
                    Direction.Output,
                    OutputPortId,
                    "Output",
                    outputCapacity);

                outputContainer.Add(OutputPort);
            }

            extensionContainer.Add(
                new Label($"Type: {data.TypeId}"));

            if (descriptor == null) {
                extensionContainer.Add(
                    new Label("Node definition could not be found."));
            }

            RefreshExpandedState();
            RefreshPorts();

            SetPosition(new Rect(
                data.Position,
                new Vector2(200f, 100f)));
        }

        private Port CreatePort(
            Direction direction,
            string portId,
            string portName,
            Port.Capacity capacity) {
            Port port = InstantiatePort(
                Orientation.Horizontal,
                direction,
                capacity,
                typeof(object));

            port.portName = portName;
            port.viewDataKey = portId;

            return port;
        }
        
        public override void OnSelected()
        {
            base.OnSelected();
            SelectionStateChanged?.Invoke();
        }

        public override void OnUnselected()
        {
            base.OnUnselected();
            SelectionStateChanged?.Invoke();
        }
    }
}