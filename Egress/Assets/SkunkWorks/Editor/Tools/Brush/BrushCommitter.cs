using System.Collections.Generic;
using SkunkWorks.Booleans;
using SkunkWorks.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.ProBuilder;

namespace SkunkWorks.Tools.Brush {
    /// <summary>Turns a finished brush draft into a real scene object: stage placement, undo, selection, SkunkBrush tagging.</summary>
    internal static class BrushCommitter {
        public static GameObject Commit(IBrushFactory factory, Bounds bounds, BrushOperation operation,
            Quaternion? rotation = null, IReadOnlyList<SkunkBrush> targets = null, string nameOverride = null,
            BrushRole role = BrushRole.Geometry, bool collides = true) {
            ProBuilderMesh mesh = factory.Create(bounds);
            GameObject brush = mesh.gameObject;
            bool isCutter = operation == BrushOperation.Subtract;

            brush.name = nameOverride ?? DefaultName(isCutter, role);
            if (rotation.HasValue) brush.transform.rotation = rotation.Value; // The box is centred on its pivot, so this rotates in place.

            StageUtility.PlaceGameObjectInCurrentStage(brush);
            Undo.RegisterCreatedObjectUndo(brush, $"Create {brush.name}");

            SkunkBrush skunkBrush = Undo.AddComponent<SkunkBrush>(brush);
            skunkBrush.Operation = operation;
            skunkBrush.Role = isCutter ? BrushRole.Geometry : role;
            skunkBrush.Collides = collides;
            if (targets != null) skunkBrush.SetTargets(targets);

            // A trigger brush is also a TriggerVolume entity, so it can be wired up with outputs straight away.
            if (!isCutter && role == BrushRole.Trigger) Undo.AddComponent<TriggerVolume>(brush);

            BrushMaterials.Apply(skunkBrush);

            Selection.activeGameObject = brush;
            return brush;
        }

        private static string DefaultName(bool isCutter, BrushRole role) {
            if (isCutter) return "Cutter";

            return role switch {
                BrushRole.CollisionOnly => "Collision",
                BrushRole.Trigger => "Trigger",
                _ => "Brush"
            };
        }
    }
}