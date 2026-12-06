using System;
using System.Collections.Generic;
using System.Reflection;
using SkunkWorks.Runtime;
using UnityEditor;

namespace SkunkWorks.Entities {
    /// <summary>Discovers placeable entity types: any non-abstract class marked [PointEntity("Name")]. Add a new entity and it shows up automatically.</summary>
    internal static class EntityTypes {
        internal sealed class Info {
            public readonly Type Type;
            public readonly string DisplayName;

            public Info(Type type, string displayName) {
                Type = type;
                DisplayName = displayName;
            }
        }

        private static List<Info> cached;

        public static IReadOnlyList<Info> All {
            get {
                if (cached != null) return cached;

                cached = new List<Info>();
                foreach (Type type in TypeCache.GetTypesWithAttribute<PointEntityAttribute>()) {
                    if (type.IsAbstract || !typeof(SkunkEntity).IsAssignableFrom(type)) continue;

                    var attribute = type.GetCustomAttribute<PointEntityAttribute>();
                    cached.Add(new Info(type, attribute.DisplayName));
                }

                cached.Sort(static (a, b) => string.Compare(a.DisplayName, b.DisplayName, StringComparison.Ordinal));
                return cached;
            }
        }

        /// <summary>Finds by full type name; falls back to the first entity type so there is always a valid choice.</summary>
        public static Info Find(string typeFullName) {
            foreach (Info info in All) {
                if (info.Type.FullName == typeFullName) return info;
            }

            return All.Count > 0 ? All[0] : null;
        }

        public static Info FindByDisplayName(string displayName) {
            foreach (Info info in All) {
                if (info.DisplayName == displayName) return info;
            }

            return null;
        }
    }
}