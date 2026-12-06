using System;
using System.Collections.Generic;

namespace Blackbox.Runtime.Weather {
    /// <summary>Declares that this module needs another module type (or anything assignable to it) in the same hub.</summary>
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = true, Inherited = true)]
    public sealed class RequiresWeatherModuleAttribute : Attribute {
        public Type ModuleType { get; }

        public RequiresWeatherModuleAttribute(Type moduleType) {
            if (moduleType == null || !typeof(IWeatherModule).IsAssignableFrom(moduleType))
                throw new ArgumentException("Type must implement IWeatherModule.", nameof(moduleType));
            ModuleType = moduleType;
        }
    }

    /// <summary>
    /// Declares that this module cannot coexist with another module type. The module that declares
    /// the conflict is the one rejected.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = true, Inherited = true)]
    public sealed class ConflictsWithWeatherModuleAttribute : Attribute {
        public Type ModuleType { get; }

        public ConflictsWithWeatherModuleAttribute(Type moduleType) {
            if (moduleType == null || !typeof(IWeatherModule).IsAssignableFrom(moduleType))
                throw new ArgumentException("Type must implement IWeatherModule.", nameof(moduleType));
            ModuleType = moduleType;
        }
    }

    /// <summary>Cached reflection lookups for the module attributes.</summary>
    internal static class WeatherModuleRules {
        private static readonly Dictionary<Type, Type[]> Required = new();
        private static readonly Dictionary<Type, Type[]> Conflicts = new();

        internal static Type[] GetRequired(Type moduleType) =>
            Read<RequiresWeatherModuleAttribute>(moduleType, Required, static a => a.ModuleType);

        internal static Type[] GetConflicts(Type moduleType) =>
            Read<ConflictsWithWeatherModuleAttribute>(moduleType, Conflicts, static a => a.ModuleType);

        private static Type[] Read<TAttribute>(Type type, Dictionary<Type, Type[]> cache, Func<TAttribute, Type> select)
            where TAttribute : Attribute {
            if (cache.TryGetValue(type, out Type[] cached)) return cached;

            var list = new List<Type>();
            foreach (object attribute in type.GetCustomAttributes(typeof(TAttribute), true))
                list.Add(select((TAttribute)attribute));

            Type[] result = list.ToArray();
            cache[type] = result;
            return result;
        }
    }
}