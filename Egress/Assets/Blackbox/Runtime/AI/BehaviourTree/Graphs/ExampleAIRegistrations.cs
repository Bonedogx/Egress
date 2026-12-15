using Blackbox.Core.Logger;
using Blackbox.Runtime.AI.BehaviourTree;
using Blackbox.Runtime.AI.BehaviourTree.Graphs;
using UnityEngine;

public static class ExampleAIRegistrations {
    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register() {
        CustomLogger.Log(
            true,
            "[AI Registration] Register callback executing.");

        BehaviourTreeStrategyRegistry.RegisterAction(
            "debug.log",
            context => new ActionStrategy(() => {
                CustomLogger.Log(
                    true,
                    $"[AI] {context.Agent.name} executed debug.log.");
            }));

        BehaviourTreeStrategyRegistry.RegisterCondition(
            "agent.active",
            context => new Condition(() =>
                context.Agent != null &&
                context.Agent.activeInHierarchy));

        CustomLogger.Log(
            true,
            "[AI Registration] Successfully registered test actions and conditions.");

        BehaviourTreeStrategyRegistry.RegisterCondition(
            "agent.on_positive_x",
            context => new Condition(() =>
                context.Agent != null &&
                context.Agent.transform.position.x > 0f));

        BehaviourTreeStrategyRegistry.RegisterAction(
            "debug.fallback",
            context => new ActionStrategy(() => {
                CustomLogger.Log(
                    true,
                    $"[AI] {context.Agent.name} executed fallback.");
            }));
    }
}