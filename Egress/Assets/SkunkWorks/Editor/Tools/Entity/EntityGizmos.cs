using SkunkWorks.Runtime;
using UnityEditor;
using UnityEngine;

namespace SkunkWorks.Entities {
    /// <summary>
    /// Scene view drawing for entities: a clickable marker for point entities, a name label, and an arrow for every I/O
    /// connection (labelled with output > input while the entity is selected), like Hammer's connection lines.
    /// </summary>
    internal static class EntityGizmos {
        private const float MarkerRadius = 0.2f;

        [DrawGizmo(GizmoType.Pickable | GizmoType.Selected | GizmoType.NonSelected)]
        private static void Draw(SkunkEntity entity, GizmoType gizmoType) {
            bool selected = (gizmoType & GizmoType.Selected) != 0;
            Vector3 position = entity.transform.position;
            Color color = entity.GizmoColor;

            // Trigger volumes are already visible brushes, so only point entities get a marker.
            if (entity is not TriggerVolume) {
                Gizmos.color = color;
                Gizmos.DrawSphere(position, MarkerRadius);
                Gizmos.color = Color.white;
                Gizmos.DrawWireSphere(position, MarkerRadius);
            }

            string label = string.IsNullOrEmpty(entity.TargetName) ? entity.name : $"{entity.name}  [{entity.TargetName}]";
            Handles.color = color;
            Handles.Label(position + Vector3.up * (MarkerRadius + 0.15f), label);

            DrawConnections(entity, position, color, selected);
        }

        private static void DrawConnections(SkunkEntity entity, Vector3 from, Color color, bool selected) {
            foreach (EntityConnection connection in entity.Connections) {
                if (connection == null || connection.target == null) continue;

                Vector3 to = connection.target.transform.position;
                Vector3 direction = to - from;
                if (direction.sqrMagnitude < 0.0001f) continue;

                Handles.color = selected ? color : new Color(color.r, color.g, color.b, 0.35f);
                Handles.DrawLine(from, to);

                Vector3 arrowPosition = Vector3.Lerp(from, to, 0.75f);
                float size = HandleUtility.GetHandleSize(arrowPosition) * 0.12f;
                Handles.ConeHandleCap(0, arrowPosition, Quaternion.LookRotation(direction), size, EventType.Repaint);

                if (selected) {
                    Handles.Label(Vector3.Lerp(from, to, 0.5f), $"{connection.outputName} > {connection.inputName}");
                }
            }
        }
    }
}