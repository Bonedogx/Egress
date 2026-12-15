using System;
using System.Collections.Generic;
using Blackbox.Runtime.AI.Graphs;
using UnityEditor;
using UnityEngine;

namespace Blackbox.Editor.AI.Graphs {
    [InitializeOnLoad]
    public static class AIGraphEditorAdapterRegistry {
        private static readonly Dictionary<AIGraphType, AIGraphEditorAdapter>
            adapters = new();

        private static readonly Dictionary<AIGraphType, AIGraphEditorAdapter>
            fallbackAdapters = new();

        private static bool initialized;

        static AIGraphEditorAdapterRegistry() {
            Refresh();
        }

        public static void Refresh() {
            adapters.Clear();
            fallbackAdapters.Clear();

            initialized = true;

            foreach (Type type in
                     TypeCache.GetTypesDerivedFrom<AIGraphEditorAdapter>()) {
                if (type.IsAbstract ||
                    type.ContainsGenericParameters ||
                    type == typeof(DefaultAIGraphEditorAdapter))
                    continue;

                if (type.GetConstructor(Type.EmptyTypes) == null) {
                    Debug.LogError(
                        $"AI graph adapter '{type.FullName}' " +
                        "requires a public parameterless constructor.");

                    continue;
                }

                AIGraphEditorAdapter adapter;

                try {
                    adapter = (AIGraphEditorAdapter)
                        Activator.CreateInstance(type);
                }
                catch (Exception exception) {
                    Debug.LogException(exception);
                    continue;
                }

                if (adapters.ContainsKey(adapter.GraphType)) {
                    Debug.LogError(
                        $"Multiple AI graph adapters registered for " +
                        $"{adapter.GraphType}. Adapter: {type.FullName}");

                    continue;
                }

                adapters.Add(adapter.GraphType, adapter);
            }
        }

        public static AIGraphEditorAdapter GetAdapter(
            AIGraphType graphType) {
            EnsureInitialized();

            if (adapters.TryGetValue(graphType, out var adapter))
                return adapter;

            if (!fallbackAdapters.TryGetValue(
                    graphType, out adapter)) {
                adapter = new DefaultAIGraphEditorAdapter(graphType);
                fallbackAdapters.Add(graphType, adapter);
            }

            return adapter;
        }

        private static void EnsureInitialized() {
            if (!initialized)
                Refresh();
        }
    }
}