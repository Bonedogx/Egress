using System.Collections.Generic;
using UnityEngine;

namespace SkunkWorks.Runtime {
    /// <summary>Shows or hides a GameObject in response to inputs - a quick way to make a trigger switch something on or off.</summary>
    [PointEntity("Object Toggle")]
    public sealed class ObjectToggle : SkunkEntity {
        private static readonly string[] Inputs = { "Enable", "Disable", "Toggle", "ActivateObject", "DeactivateObject", "ToggleObject" };

        [SerializeField] private GameObject target;

        public override IReadOnlyList<string> InputNames => Inputs;
        public override Color GizmoColor => new(0.9f, 0.8f, 0.3f, 1f);

        protected override void HandleInput(string input, string parameter, GameObject activator) {
            if (target == null) return;

            switch (input) {
                case "ActivateObject":
                    target.SetActive(true);
                    break;
                case "DeactivateObject":
                    target.SetActive(false);
                    break;
                case "ToggleObject":
                    target.SetActive(!target.activeSelf);
                    break;
            }
        }
    }
}