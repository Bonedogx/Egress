using System;
using Blackbox.Runtime.AI.Graphs;

[Serializable]
[AIGraphNode(
    AIGraphType.BehaviourTree,
    "bt.investigate",
    "Investigate",
    "Actions",
    true,
    false)]
public class InvestigateNodeSettings : AIGraphNodeSettings {
}