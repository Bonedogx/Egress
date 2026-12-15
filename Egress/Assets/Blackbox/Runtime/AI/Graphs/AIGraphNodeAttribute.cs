using System;

namespace Blackbox.Runtime.AI.Graphs {
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
    public sealed class AIGraphNodeAttribute : Attribute {
        public AIGraphType GraphType { get; }
        public string TypeId { get; }
        public string DisplayName { get; }
        public string Category { get; }

        public bool HasInput { get; }
        public bool HasOutput { get; }

        public int Order { get; }

        public AIGraphNodeAttribute(AIGraphType graphType, string typeId, 
            string displayName, string category = "General",
            bool hasInput = true, bool hasOutput = true, int order = 0) {
            GraphType = graphType;
            TypeId = typeId;
            DisplayName = displayName;
            Category = category;
            HasInput = hasInput;
            HasOutput = hasOutput;
            Order = order;
        }
    }
}