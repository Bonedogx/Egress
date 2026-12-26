using Blackbox.Runtime.AI.Graphs;

namespace Blackbox.Editor.AI.Graphs {
    internal sealed class DefaultAIGraphEditorAdapter
        : AIGraphEditorAdapter {
        private readonly AIGraphType graphType;

        internal DefaultAIGraphEditorAdapter(AIGraphType graphType) {
            this.graphType = graphType;
        }

        public override AIGraphType GraphType => graphType;
    }
}