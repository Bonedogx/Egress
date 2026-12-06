using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace SkunkWorks.Runtime {
    /// <summary>Marks an entity that can be placed by clicking in the Entity tool. DisplayName is what the type dropdown shows.</summary>
    [AttributeUsage(AttributeTargets.Class)]
    public sealed class PointEntityAttribute : Attribute {
        public string DisplayName { get; }

        public PointEntityAttribute(string displayName) => DisplayName = displayName;
    }

    /// <summary>
    /// One Hammer-style I/O link: when this entity fires <c>outputName</c>, the target receives <c>inputName</c>
    /// (with an optional parameter) after an optional delay.
    /// </summary>
    [Serializable]
    public sealed class EntityConnection {
        public string outputName;
        public SkunkEntity target;
        public string inputName;
        public string parameter;
        [Min(0f)] public float delay;
        public bool fireOnce;

        [NonSerialized] public bool hasFired;
    }

    /// <summary>
    /// Base for everything that takes part in the I/O system. Subclasses declare their outputs and inputs and call
    /// FireOutput; the connections list (edited in the inspector) decides what each output does.
    /// </summary>
    public abstract class SkunkEntity : MonoBehaviour {
        private static readonly string[] NoNames = Array.Empty<string>();
        private static readonly string[] BaseInputs = { "Enable", "Disable", "Toggle" };
        private static readonly List<SkunkEntity> Registry = new();

        [SerializeField] private string targetName;
        [SerializeField] private bool startEnabled = true;
        [SerializeField] private List<EntityConnection> connections = new();

        /// <summary>Every enabled entity in play mode.</summary>
        public static IReadOnlyList<SkunkEntity> Instances => Registry;

        public static SkunkEntity Find(string targetName) {
            foreach (SkunkEntity entity in Registry) {
                if (entity != null && entity.targetName == targetName) return entity;
            }

            return null;
        }

        public string TargetName => targetName;
        public bool EntityEnabled { get; private set; } = true;
        public IReadOnlyList<EntityConnection> Connections => connections;

        /// <summary>Outputs this entity can fire. Shown in the inspector's output dropdown.</summary>
        public virtual IReadOnlyList<string> OutputNames => NoNames;

        /// <summary>Inputs this entity accepts. Shown in the connection's input dropdown.</summary>
        public virtual IReadOnlyList<string> InputNames => BaseInputs;

        public virtual Color GizmoColor => new(0.85f, 0.54f, 0.17f, 1f);

        protected virtual void Awake() => EntityEnabled = startEnabled;
        protected virtual void OnEnable() => Registry.Add(this);
        protected virtual void OnDisable() => Registry.Remove(this);

        /// <summary>Delivers an input. Enable/Disable/Toggle are handled here; everything else goes to HandleInput while enabled.</summary>
        public void AcceptInput(string input, string parameter = null, GameObject activator = null) {
            switch (input) {
                case "Enable":
                    EntityEnabled = true;
                    return;
                case "Disable":
                    EntityEnabled = false;
                    return;
                case "Toggle":
                    EntityEnabled = !EntityEnabled;
                    return;
            }

            if (!EntityEnabled) return;
            HandleInput(input, parameter, activator);
        }

        protected virtual void HandleInput(string input, string parameter, GameObject activator) { }

        /// <summary>Fires every connection hooked to this output. Disabled entities fire nothing.</summary>
        public void FireOutput(string outputName, GameObject activator = null) {
            if (!EntityEnabled) return;

            for (int i = 0; i < connections.Count; i++) {
                EntityConnection connection = connections[i];
                if (connection == null || connection.target == null || connection.outputName != outputName) continue;
                if (connection.fireOnce && connection.hasFired) continue;

                connection.hasFired = true;

                if (connection.delay > 0f && isActiveAndEnabled) StartCoroutine(DeliverAfterDelay(connection, activator));
                else connection.target.AcceptInput(connection.inputName, connection.parameter, activator);
            }
        }

        private IEnumerator DeliverAfterDelay(EntityConnection connection, GameObject activator) {
            yield return new WaitForSeconds(connection.delay);
            if (connection.target != null) connection.target.AcceptInput(connection.inputName, connection.parameter, activator);
        }
    }
}