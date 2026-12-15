using System;
using UnityEngine;

namespace Blackbox.Runtime.AI.Graphs {
    [Serializable]
    public class AIGraphNodeData {
        [SerializeField] private string id;
        [SerializeField] private string typeId;
        [SerializeField] private string displayName;
        [SerializeField] private Vector2 position;

        [SerializeReference] private AIGraphNodeSettings settings;

        public string Id => id;
        public string TypeId => typeId;
        public string DisplayName => displayName;
        public Vector2 Position => position;
        public AIGraphNodeSettings Settings => settings;

        public AIGraphNodeData(string typeId, string displayName, Vector2 position, AIGraphNodeSettings settings = null) {
            id = Guid.NewGuid().ToString("N");
            this.typeId = typeId;
            this.displayName = displayName;
            this.position = position;
            this.settings = settings;
        }

        public void SetPosition(Vector2 newPosition) {
            position = newPosition;
        }
    }
}