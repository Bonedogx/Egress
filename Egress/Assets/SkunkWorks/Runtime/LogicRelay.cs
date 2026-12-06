using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace SkunkWorks.Runtime {
    /// <summary>
    /// Hammer's logic_relay: receives "Trigger", then invokes a UnityEvent and fires its OnTrigger output.
    /// This is the bridge between the I/O system and your own code - hook any method to the UnityEvent.
    /// </summary>
    [PointEntity("Logic Relay")]
    public sealed class LogicRelay : SkunkEntity {
        private static readonly string[] Outputs = { "OnTrigger" };
        private static readonly string[] Inputs = { "Enable", "Disable", "Toggle", "Trigger" };

        [SerializeField] private UnityEvent onTrigger = new();

        public override IReadOnlyList<string> OutputNames => Outputs;
        public override IReadOnlyList<string> InputNames => Inputs;
        public override Color GizmoColor => new(0.4f, 0.8f, 1f, 1f);

        protected override void HandleInput(string input, string parameter, GameObject activator) {
            if (input != "Trigger") return;

            onTrigger.Invoke();
            
            FireOutput("OnTrigger", activator);
        }
    }
}