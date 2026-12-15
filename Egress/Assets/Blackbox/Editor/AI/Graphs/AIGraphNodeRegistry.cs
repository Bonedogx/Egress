using System;
using System.Collections.Generic;
using System.Linq;
using Blackbox.Runtime.AI.Graphs;
using UnityEditor;
using UnityEngine;

namespace Blackbox.Editor.AI.Graphs {
    public static class AIGraphNodeRegistry {
        private static readonly Dictionary<string, AIGraphNodeDescriptor>
            registeredNodes = new();

        private static bool initialized;

        public static void Refresh() {
            registeredNodes.Clear();
            initialized = false;

            Initialize();
        }

        public static IReadOnlyList<AIGraphNodeDescriptor> GetNodes(
            AIGraphType graphType) {
            Initialize();

            return registeredNodes.Values
                .Where(node => node.Attribute.GraphType == graphType)
                .OrderBy(node => node.Category)
                .ThenBy(node => node.Order)
                .ThenBy(node => node.DisplayName)
                .ToArray();
        }

        public static bool TryGetNode(
            AIGraphType graphType,
            string typeId,
            out AIGraphNodeDescriptor descriptor) {
            Initialize();

            return registeredNodes.TryGetValue(
                GetKey(graphType, typeId),
                out descriptor);
        }

        private static void Initialize() {
            if (initialized)
                return;

            initialized = true;

            foreach (Type type in
                     TypeCache.GetTypesDerivedFrom<AIGraphNodeSettings>()) {
                if (type.IsAbstract || type.ContainsGenericParameters)
                    continue;

                AIGraphNodeAttribute attribute =
                    Attribute.GetCustomAttribute(
                        type,
                        typeof(AIGraphNodeAttribute),
                        false) as AIGraphNodeAttribute;

                if (attribute == null)
                    continue;

                if (string.IsNullOrWhiteSpace(attribute.TypeId) ||
                    string.IsNullOrWhiteSpace(attribute.DisplayName)) {
                    Debug.LogError(
                        $"Invalid AI node registration on {type.FullName}.");

                    continue;
                }

                if (type.GetConstructor(Type.EmptyTypes) == null) {
                    Debug.LogError(
                        $"AI node settings '{type.FullName}' " +
                        "must have a public parameterless constructor.");

                    continue;
                }

                string key = GetKey(
                    attribute.GraphType,
                    attribute.TypeId);

                if (registeredNodes.ContainsKey(key)) {
                    Debug.LogError(
                        $"Duplicate AI node registration: " +
                        $"{attribute.GraphType}/{attribute.TypeId}");

                    continue;
                }

                registeredNodes.Add(
                    key,
                    new AIGraphNodeDescriptor(type, attribute));
            }
        }

        private static string GetKey(
            AIGraphType graphType,
            string typeId) {
            return $"{graphType}:{typeId}";
        }
    }
}