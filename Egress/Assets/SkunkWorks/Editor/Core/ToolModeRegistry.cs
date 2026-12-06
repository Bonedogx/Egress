using System;
using System.Collections.Generic;
using UnityEditor;

namespace SkunkWorks.Core {
    /// <summary>Finds every IToolMode implementation via TypeCache (works across assemblies).</summary>
    public static class ToolModeRegistry {
        public static List<IToolMode> CreateAll() {
            var modes = new List<IToolMode>();

            foreach (Type type in TypeCache.GetTypesDerivedFrom<IToolMode>()) {
                if (type.IsAbstract || type.IsInterface || type.IsGenericTypeDefinition) continue;

                if (type.GetConstructor(Type.EmptyTypes) == null) {
                    SkunkLog.Warning($"{type.Name} implements IToolMode but has no public parameterless constructor - skipped.");
                    continue;
                }

                try {
                    modes.Add((IToolMode)Activator.CreateInstance(type));
                }
                catch (Exception exception) {
                    SkunkLog.Error($"Failed to create tool mode {type.Name}: {exception.Message}");
                }
            }

            modes.Sort(static (a, b) => a.Order.CompareTo(b.Order));
            return modes;
        }
    }
}
