using System.Collections.Generic;
using Blackbox.Runtime.AI.BehaviourTree;

namespace Blackbox.Runtime.AI.BehaviourTree.Graphs {
    public sealed class BehaviourTreeCompilationResult {
        public BehaviourTree Tree { get; }
        public IReadOnlyList<string> Errors { get; }

        public bool Succeeded => Tree != null && Errors.Count == 0;

        public BehaviourTreeCompilationResult(
            BehaviourTree tree,
            IReadOnlyList<string> errors) {
            Tree = tree;
            Errors = errors;
        }

        public static BehaviourTreeCompilationResult Failure(
            IReadOnlyList<string> errors) {
            return new BehaviourTreeCompilationResult(null, errors);
        }
    }
}