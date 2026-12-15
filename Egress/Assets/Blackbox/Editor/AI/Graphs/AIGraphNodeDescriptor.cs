using System;
using Blackbox.Runtime.AI.Graphs;

namespace Blackbox.Editor.AI.Graphs {
    public sealed class AIGraphNodeDescriptor {
        public Type SettingsType { get; }
        public AIGraphNodeAttribute Attribute { get; }

        public string TypeId => Attribute.TypeId;
        public string DisplayName => Attribute.DisplayName;
        public string Category => Attribute.Category;
        public int Order => Attribute.Order;

        public bool HasInput => Attribute.HasInput;
        public bool HasOutput => Attribute.HasOutput;

        public AIGraphNodeDescriptor(
            Type settingsType,
            AIGraphNodeAttribute attribute) {
            SettingsType = settingsType;
            Attribute = attribute;
        }

        public AIGraphNodeSettings CreateSettings() {
            return (AIGraphNodeSettings)
                Activator.CreateInstance(SettingsType);
        }
    }
}