using System.Collections.Generic;

namespace Blackbox.Runtime.AI.StateMachine.Graphs {
    public sealed class StateMachineCompilationResult {
        public StateMachineRuntime Machine { get; }
        public IReadOnlyList<string> Errors { get; }

        public bool Succeeded => Machine != null && Errors.Count == 0;

        public StateMachineCompilationResult(
            StateMachineRuntime machine,
            IReadOnlyList<string> errors) {
            Machine = machine;
            Errors = errors;
        }

        public static StateMachineCompilationResult Failure(
            IReadOnlyList<string> errors) {
            return new StateMachineCompilationResult(null, errors);
        }

        public static StateMachineCompilationResult Success(
            StateMachineRuntime machine) {
            return new StateMachineCompilationResult(machine, new List<string>());
        }
    }
}
