using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Blackbox.Runtime.AI.BehaviourTree.Graphs {
    [AutoStaticsCleanup]
    public static class BehaviourTreeStrategyRegistry {
        private static readonly Dictionary<string,
            Func<BehaviourTreeBuildContext, IStrategy>> actions = new();

        private static readonly Dictionary<string,
            Func<BehaviourTreeBuildContext, IStrategy>> conditions = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() {
            actions.Clear();
            conditions.Clear();
        }

        public static void RegisterAction(
            string id,
            Func<BehaviourTreeBuildContext, IStrategy> factory) {
            Register(actions, id, factory, "action");
        }

        public static void RegisterCondition(
            string id,
            Func<BehaviourTreeBuildContext, IStrategy> factory) {
            Register(conditions, id, factory, "condition");
        }

        public static IStrategy CreateAction(
            string id,
            BehaviourTreeBuildContext context) {
            return Create(actions, id, context, "action");
        }

        public static IStrategy CreateCondition(
            string id,
            BehaviourTreeBuildContext context) {
            return Create(conditions, id, context, "condition");
        }

        private static void Register(
            Dictionary<string, Func<BehaviourTreeBuildContext, IStrategy>> registry,
            string id,
            Func<BehaviourTreeBuildContext, IStrategy> factory,
            string category) {
            if (string.IsNullOrWhiteSpace(id))
                throw new ArgumentException("Registry ID cannot be empty.");

            if (factory == null)
                throw new ArgumentNullException(nameof(factory));

            if (registry.ContainsKey(id))
            {
                throw new InvalidOperationException(
                    $"A Behavior Tree {category} with ID '{id}' is already registered.");
            }

            registry.Add(id, factory);
        }

        private static IStrategy Create(
            Dictionary<string, Func<BehaviourTreeBuildContext, IStrategy>> registry,
            string id,
            BehaviourTreeBuildContext context,
            string category) {
            if (string.IsNullOrWhiteSpace(id))
                throw new InvalidOperationException(
                    $"A Behavior Tree {category} has no assigned ID.");

            if (!registry.TryGetValue(id, out var factory)) {
                throw new InvalidOperationException(
                    $"No Behavior Tree {category} factory is registered with ID '{id}'.");
            }

            return factory(context) ??
                   throw new InvalidOperationException(
                       $"The Behavior Tree {category} factory '{id}' returned null.");
        }
    }
}