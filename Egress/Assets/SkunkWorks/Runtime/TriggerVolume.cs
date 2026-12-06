using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace SkunkWorks.Runtime {
    /// <summary>
    /// A brush entity: put it on a brush with the Trigger role (SkunkWorks adds it for you). Fires outputs when
    /// objects enter or leave. Needs a Rigidbody on at least one of the two objects, as with any Unity trigger.
    /// </summary>
    public sealed class TriggerVolume : SkunkEntity {
        private static readonly string[] Outputs = { "OnStartTouch", "OnEndTouch", "OnStartTouchAll", "OnEndTouchAll" };
        private static readonly string[] Inputs = { "Enable", "Disable", "Toggle" };

        [Tooltip("Only objects with this tag trigger the volume. Leave empty to accept any.")]
        [SerializeField] private string requiredTag = "";

        [Tooltip("Only objects on these layers trigger the volume.")]
        [SerializeField] private LayerMask layers = ~0;

        private readonly HashSet<Collider> inside = new();

        public override IReadOnlyList<string> OutputNames => Outputs;
        public override IReadOnlyList<string> InputNames => Inputs;
        public override Color GizmoColor => new(0.3f, 0.9f, 0.4f, 1f);

        protected override void OnDisable() {
            base.OnDisable();
            inside.Clear();
        }

        private void OnTriggerEnter(Collider other) {
            if (!EntityEnabled || !Passes(other)) return;

            inside.RemoveWhere(static c => c == null);
            bool wasEmpty = inside.Count == 0;
            if (!inside.Add(other)) return;

            FireOutput("OnStartTouch", other.gameObject);
            if (wasEmpty) FireOutput("OnStartTouchAll", other.gameObject);
        }

        private void OnTriggerExit(Collider other) {
            if (!inside.Remove(other)) return;

            inside.RemoveWhere(static c => c == null);
            FireOutput("OnEndTouch", other.gameObject);
            if (inside.Count == 0) FireOutput("OnEndTouchAll", other.gameObject);
        }

        private bool Passes(Collider other) {
            if ((layers.value & (1 << other.gameObject.layer)) == 0) return false;
            return string.IsNullOrEmpty(requiredTag) || other.CompareTag(requiredTag);
        }
    }
}