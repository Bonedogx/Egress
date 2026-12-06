using System.Collections.Generic;
using UnityEngine;

namespace SkunkWorks.Runtime {
    /// <summary>
    /// Marks a ProBuilder object as a SkunkWorks brush. Add brushes are solids; Subtract brushes are cutters.
    /// Cutters are never destroyed or baked into the solid - they stay editable and the editor rebuilds the cut result from them.
    /// </summary>
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class SkunkBrush : MonoBehaviour {
        private static readonly List<SkunkBrush> active = new();

        [SerializeField] private BrushOperation operation = BrushOperation.Add;
        [SerializeField] private List<SkunkBrush> targets = new();
        [SerializeField] private BrushRole role = BrushRole.Geometry;
        [SerializeField] private bool collides = true;

        /// <summary>Every enabled brush in the loaded scenes (works in edit mode too).</summary>
        public static IReadOnlyList<SkunkBrush> Active => active;

        /// <summary>If not empty, a Subtract brush only cuts these solids (used by Clip and Carve). Empty = cuts everything it overlaps.</summary>
        public IReadOnlyList<SkunkBrush> Targets => targets;

        public void SetTargets(IEnumerable<SkunkBrush> newTargets) {
            targets.Clear();
            targets.AddRange(newTargets);
        }

        public bool Affects(SkunkBrush solid) {
            if (targets.Count == 0) return true;
            for (int i = 0; i < targets.Count; i++) {
                if (targets[i] == solid) return true;
            }

            return false;
        }

        /// <summary>Geometry brushes are visible; CollisionOnly and Trigger brushes are hidden in play mode (blue / green in the editor).</summary>
        public BrushRole Role {
            get => role;
            set => role = value;
        }

        /// <summary>Whether an Add/Geometry brush gets a collider. CollisionOnly brushes always collide; cutters never do.</summary>
        public bool Collides {
            get => collides;
            set => collides = value;
        }

        public BrushOperation Operation {
            get => operation;
            set => operation = value;
        }

        private void OnEnable() {
            active.Add(this);
            HideCutterInPlayMode();
        }

        private void OnDisable() => active.Remove(this);

        private void HideCutterInPlayMode() {
            bool hidden = operation == BrushOperation.Subtract || role != BrushRole.Geometry;
            if (!Application.isPlaying || !hidden) return;
            if (TryGetComponent(out MeshRenderer meshRenderer)) meshRenderer.enabled = false;
        }
    }
}