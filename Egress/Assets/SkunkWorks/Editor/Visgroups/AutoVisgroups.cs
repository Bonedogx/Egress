using System;
using System.Collections.Generic;
using SkunkWorks.Runtime;
using UnityEngine;

namespace SkunkWorks.SkunkWorks.Editor.Visgroups {
    /// <summary>Hammer's automatic visgroups: groups worked out from what things are, so you can hide all cutters or all triggers in one click.</summary>
    internal static class AutoVisgroups {
        internal sealed class Group {
            public readonly string Name;
            public readonly Func<List<GameObject>> Collect;

            public Group(string name, Func<List<GameObject>> collect) {
                Name = name;
                Collect = collect;
            }
        }

        public static readonly Group[] All = {
            new("Geometry", () => Brushes(b => b.Operation == BrushOperation.Add && b.Role == BrushRole.Geometry)),
            new("Cutters", () => Brushes(b => b.Operation == BrushOperation.Subtract)),
            new("Collision", () => Brushes(b => b.Operation == BrushOperation.Add && b.Role == BrushRole.CollisionOnly)),
            new("Triggers", () => Brushes(b => b.Operation == BrushOperation.Add && b.Role == BrushRole.Trigger)),
            new("Entities", Entities),
            new("Openings", Openings)
        };

        private static List<GameObject> Brushes(Func<SkunkBrush, bool> predicate) {
            var list = new List<GameObject>();
            foreach (SkunkBrush brush in SkunkBrush.Active) {
                if (brush != null && predicate(brush)) list.Add(brush.gameObject);
            }

            return list;
        }

        // Trigger volumes are brushes, so they already belong to "Triggers".
        private static List<GameObject> Entities() {
            var list = new List<GameObject>();
            foreach (SkunkEntity entity in UnityEngine.Object.FindObjectsByType<SkunkEntity>(FindObjectsInactive.Include)) {
                if (entity is not TriggerVolume) list.Add(entity.gameObject);
            }

            return list;
        }

        private static List<GameObject> Openings() {
            var list = new List<GameObject>();
            foreach (SkunkOpening opening in UnityEngine.Object.FindObjectsByType<SkunkOpening>(FindObjectsInactive.Include)) {
                list.Add(opening.gameObject);
            }

            return list;
        }
    }
}