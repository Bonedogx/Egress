using System;
using UnityEngine;

namespace Blackbox.Runtime.AI.Graphs {
    [Serializable]
    public class AIGraphEdgeData {
        [SerializeField] private string id;
        [SerializeField] private string outputNodeId;
        [SerializeField] private string outputPortId;
        [SerializeField] private string inputNodeId;
        [SerializeField] private string inputPortId;

        public string Id => id;
        public string OutputNodeId => outputNodeId;
        public string OutputPortId => outputPortId;
        public string InputNodeId => inputNodeId;
        public string InputPortId => inputPortId;

        public AIGraphEdgeData(string outputNodeId, string outputPortId, string inputNodeId, string inputPortId) {
            id = Guid.NewGuid().ToString("N");
            this.outputNodeId = outputNodeId;
            this.outputPortId = outputPortId;
            this.inputNodeId = inputNodeId;
            this.inputPortId = inputPortId;
        }
    }
}