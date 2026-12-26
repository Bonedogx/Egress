using System;
using System.Collections.Generic;
using System.Reflection;
using Blackbox.Runtime.AI.BehaviourTree;
using Blackbox.Runtime.AI.BehaviourTree.Blackboard;
using Blackbox.Runtime.AI.BehaviourTree.Graphs;
using Blackbox.Runtime.AI.Graphs;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Blackbox.AI.Tests.EditMode {
    public sealed class BehaviourTreeGraphCompilerTests {
        // The strategy registry is static, so registrations persist for the
        // whole domain. Use unique IDs per test and clear the shared sink.
        private static readonly List<string> ExecutionOrder = new();

        private readonly List<AIGraphAsset> CreatedAssets = new();
        private readonly List<GameObject> CreatedObjects = new();

        [SetUp]
        public void SetUp() {
            ExecutionOrder.Clear();
        }

        [TearDown]
        public void TearDown() {
            foreach (AIGraphAsset asset in CreatedAssets) {
                if (asset != null) {
                    Object.DestroyImmediate(asset);
                }
            }

            CreatedAssets.Clear();

            foreach (GameObject gameObject in CreatedObjects) {
                if (gameObject != null) {
                    Object.DestroyImmediate(gameObject);
                }
            }

            CreatedObjects.Clear();
        }

        #region Helpers

        private AIGraphAsset CreateGraph(
            AIGraphType graphType = AIGraphType.BehaviourTree) {
            AIGraphAsset asset = ScriptableObject.CreateInstance<AIGraphAsset>();
            asset.SetGraphType(graphType);
            asset.EnsureGraphId();
            CreatedAssets.Add(asset);
            return asset;
        }

        private GameObject CreateAgent(
            bool withNavMeshAgent = false) {
            GameObject agent = new("TestAgent");

            if (withNavMeshAgent) {
                agent.AddComponent<UnityEngine.AI.NavMeshAgent>();
            }

            CreatedObjects.Add(agent);
            return agent;
        }

        private BehaviourTreeBuildContext CreateContext(
            GameObject agent = null,
            Blackboard blackboard = null) {
            return new BehaviourTreeBuildContext(
                agent ?? CreateAgent(),
                blackboard ?? new Blackboard());
        }

        private AIGraphNodeData AddActionNode(
            AIGraphAsset asset,
            string actionId,
            Vector2 position) {
            ActionNodeSettings action = new();
            SetPrivateField(action, "actionId", actionId);

            return asset.AddNode(
                "bt.action",
                "Action",
                position,
                action);
        }

        private static void SetPrivateField(
            object target,
            string fieldName,
            object value) {
            FieldInfo field = target.GetType().GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);

            Assert.That(
                field,
                Is.Not.Null,
                $"Field '{fieldName}' was not found on {target.GetType().Name}.");

            field.SetValue(target, value);
        }

        private static void RegisterActionOnce(
            string actionId,
            string marker) {
            try {
                BehaviourTreeStrategyRegistry.RegisterAction(
                    actionId,
                    _ => new ActionStrategy(() => ExecutionOrder.Add(marker)));
            }
            catch (InvalidOperationException) {
                // Already registered by an earlier run in this domain.
            }
        }

        #endregion

        #region Failure Cases

        [Test]
        public void Compile_NullAsset_Fails() {
            BehaviourTreeCompilationResult result =
                BehaviourTreeGraphCompiler.Compile(null, CreateContext());

            Assert.That(result.Succeeded, Is.False);
            Assert.That(result.Errors, Has.Some.Contains("Behavior Tree graph asset is null."));
        }

        [Test]
        public void Compile_NonBehaviourTreeGraph_Fails() {
            AIGraphAsset asset = CreateGraph(AIGraphType.UtilityAI);
            asset.AddNode("bt.root", "Root", Vector2.zero, new RootNodeSettings());

            BehaviourTreeCompilationResult result =
                BehaviourTreeGraphCompiler.Compile(asset, CreateContext());

            Assert.That(result.Succeeded, Is.False);
            Assert.That(result.Errors, Has.Some.Contains("Cannot compile a graph that is not a Behavior Tree."));
        }

        [Test]
        public void Compile_EmptyGraph_Fails() {
            AIGraphAsset asset = CreateGraph();

            BehaviourTreeCompilationResult result =
                BehaviourTreeGraphCompiler.Compile(asset, CreateContext());

            Assert.That(result.Succeeded, Is.False);
            Assert.That(result.Errors, Has.Some.Contains("Behavior Tree contains no nodes."));
        }

        [Test]
        public void Compile_MissingRoot_Fails() {
            AIGraphAsset asset = CreateGraph();
            asset.AddNode("bt.sequence", "Sequence", Vector2.zero, new SequenceNodeSettings());

            BehaviourTreeCompilationResult result =
                BehaviourTreeGraphCompiler.Compile(asset, CreateContext());

            Assert.That(result.Succeeded, Is.False);
            Assert.That(result.Errors, Has.Some.Contains("Behavior Tree must have exactly one Root node."));
        }

        [Test]
        public void Compile_MultipleRoots_Fails() {
            AIGraphAsset asset = CreateGraph();
            asset.AddNode("bt.root", "Root A", Vector2.zero, new RootNodeSettings());
            asset.AddNode("bt.root", "Root B", new Vector2(0f, 200f), new RootNodeSettings());

            BehaviourTreeCompilationResult result =
                BehaviourTreeGraphCompiler.Compile(asset, CreateContext());

            Assert.That(result.Succeeded, Is.False);
            Assert.That(result.Errors, Has.Some.Contains("Behavior Tree must have exactly one Root node."));
        }

        [Test]
        public void Compile_NodeWithoutBuilder_Fails() {
            AIGraphAsset asset = CreateGraph();
            AIGraphNodeData root =
                asset.AddNode("bt.root", "Root", Vector2.zero, new RootNodeSettings());
            AIGraphNodeData dummy = asset.AddNode(
                "test.dummy",
                "Dummy",
                new Vector2(200f, 0f),
                new BuilderLessNodeSettings());
            asset.AddEdge(root.Id, "output", dummy.Id, "input");

            BehaviourTreeCompilationResult result =
                BehaviourTreeGraphCompiler.Compile(asset, CreateContext());

            Assert.That(result.Succeeded, Is.False);
            Assert.That(result.Errors, Has.Some.Contains("has no valid runtime builder"));
        }

        [Test]
        public void Compile_ActionWithUnregisteredId_Fails() {
            AIGraphAsset asset = CreateGraph();
            AIGraphNodeData root =
                asset.AddNode("bt.root", "Root", Vector2.zero, new RootNodeSettings());
            AIGraphNodeData action =
                AddActionNode(asset, "test.never.registered.id", new Vector2(200f, 0f));
            asset.AddEdge(root.Id, "output", action.Id, "input");

            BehaviourTreeCompilationResult result =
                BehaviourTreeGraphCompiler.Compile(asset, CreateContext());

            Assert.That(result.Succeeded, Is.False);
            Assert.That(result.Errors, Has.Some.Contains("Runtime compilation failed"));
            Assert.That(result.Errors, Has.Some.Contains("test.never.registered.id"));
        }

        [Test]
        public void Compile_InvalidPortReference_Fails() {
            AIGraphAsset asset = CreateGraph();
            AIGraphNodeData root =
                asset.AddNode("bt.root", "Root", Vector2.zero, new RootNodeSettings());
            AIGraphNodeData sequence = asset.AddNode(
                "bt.sequence",
                "Sequence",
                new Vector2(200f, 0f),
                new SequenceNodeSettings());
            asset.AddEdge(root.Id, "output", sequence.Id, "output");

            BehaviourTreeCompilationResult result =
                BehaviourTreeGraphCompiler.Compile(asset, CreateContext());

            Assert.That(result.Succeeded, Is.False);
            Assert.That(result.Errors, Has.Some.Contains("references an invalid port"));
        }

        [Test]
        public void Compile_DuplicateConnection_Fails() {
            AIGraphAsset asset = CreateGraph();
            AIGraphNodeData root =
                asset.AddNode("bt.root", "Root", Vector2.zero, new RootNodeSettings());
            AIGraphNodeData sequence = asset.AddNode(
                "bt.sequence",
                "Sequence",
                new Vector2(200f, 0f),
                new SequenceNodeSettings());
            AIGraphNodeData leaf = asset.AddNode(
                "bt.blackboard.set-value",
                "Set Blackboard Value",
                new Vector2(400f, 0f),
                new BlackboardSetValueNodeSettings());

            asset.AddEdge(root.Id, "output", sequence.Id, "input");
            asset.AddEdge(sequence.Id, "output", leaf.Id, "input");
            asset.AddEdge(sequence.Id, "output", leaf.Id, "input");

            BehaviourTreeCompilationResult result =
                BehaviourTreeGraphCompiler.Compile(asset, CreateContext());

            Assert.That(result.Succeeded, Is.False);
            Assert.That(result.Errors, Has.Some.Contains("Duplicate connection detected."));
        }

        [Test]
        public void Compile_NodeWithMultipleParents_Fails() {
            AIGraphAsset asset = CreateGraph();
            AIGraphNodeData root =
                asset.AddNode("bt.root", "Root", Vector2.zero, new RootNodeSettings());
            AIGraphNodeData sequence = asset.AddNode(
                "bt.sequence",
                "Sequence",
                new Vector2(200f, 0f),
                new SequenceNodeSettings());
            AIGraphNodeData selector = asset.AddNode(
                "bt.selector",
                "Selector",
                new Vector2(200f, 200f),
                new SelectorNodeSettings());
            AIGraphNodeData leaf = asset.AddNode(
                "bt.blackboard.set-value",
                "Set Blackboard Value",
                new Vector2(400f, 0f),
                new BlackboardSetValueNodeSettings());

            asset.AddEdge(root.Id, "output", sequence.Id, "input");
            asset.AddEdge(sequence.Id, "output", leaf.Id, "input");
            asset.AddEdge(selector.Id, "output", leaf.Id, "input");

            BehaviourTreeCompilationResult result =
                BehaviourTreeGraphCompiler.Compile(asset, CreateContext());

            Assert.That(result.Succeeded, Is.False);
            Assert.That(result.Errors, Has.Some.Contains("exactly one parent"));
        }

        [Test]
        public void Compile_RootWithParent_Fails() {
            AIGraphAsset asset = CreateGraph();
            AIGraphNodeData root =
                asset.AddNode("bt.root", "Root", Vector2.zero, new RootNodeSettings());
            AIGraphNodeData sequence = asset.AddNode(
                "bt.sequence",
                "Sequence",
                new Vector2(200f, 0f),
                new SequenceNodeSettings());

            asset.AddEdge(root.Id, "output", sequence.Id, "input");
            asset.AddEdge(sequence.Id, "output", root.Id, "input");

            BehaviourTreeCompilationResult result =
                BehaviourTreeGraphCompiler.Compile(asset, CreateContext());

            Assert.That(result.Succeeded, Is.False);
            Assert.That(result.Errors, Has.Some.Contains("Root cannot have a parent."));
        }

        [Test]
        public void Compile_Cycle_Fails() {
            // A cycle in which every node has exactly one parent can never
            // hang off the Root, so this pairs a valid Root -> leaf chain with
            // a detached two-node cycle. All earlier validation stages pass,
            // letting the test reach the compiler's cycle check.
            AIGraphAsset asset = CreateGraph();
            AIGraphNodeData root =
                asset.AddNode("bt.root", "Root", Vector2.zero, new RootNodeSettings());
            AIGraphNodeData leaf = asset.AddNode(
                "bt.blackboard.set-value",
                "Set Blackboard Value",
                new Vector2(200f, 0f),
                new BlackboardSetValueNodeSettings());
            AIGraphNodeData cycleSequence = asset.AddNode(
                "bt.sequence",
                "Cycle Sequence",
                new Vector2(0f, 300f),
                new SequenceNodeSettings());
            AIGraphNodeData cycleSelector = asset.AddNode(
                "bt.selector",
                "Cycle Selector",
                new Vector2(200f, 300f),
                new SelectorNodeSettings());

            asset.AddEdge(root.Id, "output", leaf.Id, "input");
            asset.AddEdge(cycleSequence.Id, "output", cycleSelector.Id, "input");
            asset.AddEdge(cycleSelector.Id, "output", cycleSequence.Id, "input");

            BehaviourTreeCompilationResult result =
                BehaviourTreeGraphCompiler.Compile(asset, CreateContext());

            Assert.That(result.Succeeded, Is.False);
            Assert.That(result.Errors, Has.Some.Contains("circular connections"));
        }

        [Test]
        public void Compile_DisconnectedNode_Fails() {
            // Every non-Root node must have exactly one parent, so a node that
            // is not connected to the Root is rejected by the parent-count
            // check before the reachability check can run. ("is not connected
            // to Root" is a defensive fallback the earlier checks make
            // unreachable for well-formed graphs.)
            AIGraphAsset asset = CreateGraph();
            AIGraphNodeData root =
                asset.AddNode("bt.root", "Root", Vector2.zero, new RootNodeSettings());
            AIGraphNodeData sequence = asset.AddNode(
                "bt.sequence",
                "Sequence",
                new Vector2(200f, 0f),
                new SequenceNodeSettings());
            asset.AddNode(
                "bt.blackboard.set-value",
                "Orphan",
                new Vector2(200f, 300f),
                new BlackboardSetValueNodeSettings());

            asset.AddEdge(root.Id, "output", sequence.Id, "input");

            BehaviourTreeCompilationResult result =
                BehaviourTreeGraphCompiler.Compile(asset, CreateContext());

            Assert.That(result.Succeeded, Is.False);
            Assert.That(result.Errors, Has.Some.Contains("'Orphan'"));
        }

        [Test]
        public void Compile_SequenceWithoutChildren_Fails() {
            AIGraphAsset asset = CreateGraph();
            AIGraphNodeData root =
                asset.AddNode("bt.root", "Root", Vector2.zero, new RootNodeSettings());
            asset.AddNode(
                "bt.sequence",
                "Sequence",
                new Vector2(200f, 0f),
                new SequenceNodeSettings());

            asset.AddEdge(root.Id, "output", asset.Nodes[1].Id, "input");

            BehaviourTreeCompilationResult result =
                BehaviourTreeGraphCompiler.Compile(asset, CreateContext());

            Assert.That(result.Succeeded, Is.False);
            Assert.That(result.Errors, Has.Some.Contains("Sequence must have at least one child."));
        }

        [Test]
        public void Compile_InvestigateWithoutNavMeshAgent_Fails() {
            AIGraphAsset asset = CreateGraph();
            AIGraphNodeData root =
                asset.AddNode("bt.root", "Root", Vector2.zero, new RootNodeSettings());
            AIGraphNodeData sequence = asset.AddNode(
                "bt.sequence",
                "Sequence",
                new Vector2(200f, 0f),
                new SequenceNodeSettings());
            AIGraphNodeData investigate = asset.AddNode(
                "bt.investigate",
                "Investigate",
                new Vector2(400f, 0f),
                new InvestigateNodeSettings());

            asset.AddEdge(root.Id, "output", sequence.Id, "input");
            asset.AddEdge(sequence.Id, "output", investigate.Id, "input");

            BehaviourTreeCompilationResult result =
                BehaviourTreeGraphCompiler.Compile(asset, CreateContext(CreateAgent(withNavMeshAgent: false)));

            Assert.That(result.Succeeded, Is.False);
            Assert.That(result.Errors, Has.Some.Contains("NavMeshAgent"));
        }

        #endregion

        #region Success Cases

        [Test]
        public void Compile_ValidGraph_Succeeds() {
            AIGraphAsset asset = CreateGraph();
            AIGraphNodeData root =
                asset.AddNode("bt.root", "Root", Vector2.zero, new RootNodeSettings());
            AIGraphNodeData sequence = asset.AddNode(
                "bt.sequence",
                "Sequence",
                new Vector2(200f, 0f),
                new SequenceNodeSettings());
            AIGraphNodeData leaf = asset.AddNode(
                "bt.blackboard.set-value",
                "Set Blackboard Value",
                new Vector2(400f, 0f),
                new BlackboardSetValueNodeSettings());

            asset.AddEdge(root.Id, "output", sequence.Id, "input");
            asset.AddEdge(sequence.Id, "output", leaf.Id, "input");

            BehaviourTreeCompilationResult result =
                BehaviourTreeGraphCompiler.Compile(asset, CreateContext());

            Assert.That(result.Succeeded, Is.True, string.Join(" | ", result.Errors));
            Assert.That(result.Tree, Is.Not.Null);
            Assert.That(result.Errors, Is.Empty);
        }

        [Test]
        public void Compile_InvestigateWithNavMeshAgent_Succeeds() {
            AIGraphAsset asset = CreateGraph();
            AIGraphNodeData root =
                asset.AddNode("bt.root", "Root", Vector2.zero, new RootNodeSettings());
            AIGraphNodeData sequence = asset.AddNode(
                "bt.sequence",
                "Sequence",
                new Vector2(200f, 0f),
                new SequenceNodeSettings());
            AIGraphNodeData investigate = asset.AddNode(
                "bt.investigate",
                "Investigate",
                new Vector2(400f, 0f),
                new InvestigateNodeSettings());

            asset.AddEdge(root.Id, "output", sequence.Id, "input");
            asset.AddEdge(sequence.Id, "output", investigate.Id, "input");

            BehaviourTreeCompilationResult result =
                BehaviourTreeGraphCompiler.Compile(asset, CreateContext(CreateAgent(withNavMeshAgent: true)));

            Assert.That(result.Succeeded, Is.True, string.Join(" | ", result.Errors));
        }

        [Test]
        public void Compile_OrdersSequenceChildrenByVisualPosition() {
            RegisterActionOnce("test.order.first", "first");
            RegisterActionOnce("test.order.middle", "middle");
            RegisterActionOnce("test.order.last", "last");

            AIGraphAsset asset = CreateGraph();
            AIGraphNodeData root =
                asset.AddNode("bt.root", "Root", new Vector2(-200f, 0f), new RootNodeSettings());
            AIGraphNodeData sequence = asset.AddNode(
                "bt.sequence",
                "Sequence",
                Vector2.zero,
                new SequenceNodeSettings());

            // Edges are added out of order on purpose: the compiler must sort
            // children by visual position (Y first, then X), not by edge order.
            AIGraphNodeData last =
                AddActionNode(asset, "test.order.last", new Vector2(200f, 200f));
            AIGraphNodeData middle =
                AddActionNode(asset, "test.order.middle", new Vector2(200f, 50f));
            AIGraphNodeData first =
                AddActionNode(asset, "test.order.first", new Vector2(200f, -100f));

            asset.AddEdge(root.Id, "output", sequence.Id, "input");
            asset.AddEdge(sequence.Id, "output", last.Id, "input");
            asset.AddEdge(sequence.Id, "output", middle.Id, "input");
            asset.AddEdge(sequence.Id, "output", first.Id, "input");

            BehaviourTreeCompilationResult result =
                BehaviourTreeGraphCompiler.Compile(asset, CreateContext());

            Assert.That(result.Succeeded, Is.True, string.Join(" | ", result.Errors));

            // A Sequence advances one child per Process() call.
            result.Tree.Process();
            result.Tree.Process();
            result.Tree.Process();

            Assert.That(ExecutionOrder, Is.EqualTo(new[] { "first", "middle", "last" }));
        }

        [Test]
        public void Compile_BlackboardSetValueNode_WritesValueOnProcess() {
            Blackboard blackboard = new();

            AIGraphAsset asset = CreateGraph();
            AIGraphNodeData root =
                asset.AddNode("bt.root", "Root", Vector2.zero, new RootNodeSettings());
            AIGraphNodeData sequence = asset.AddNode(
                "bt.sequence",
                "Sequence",
                new Vector2(200f, 0f),
                new SequenceNodeSettings());
            AIGraphNodeData leaf = asset.AddNode(
                "bt.blackboard.set-value",
                "Set Blackboard Value",
                new Vector2(400f, 0f),
                new BlackboardSetValueNodeSettings());

            asset.AddEdge(root.Id, "output", sequence.Id, "input");
            asset.AddEdge(sequence.Id, "output", leaf.Id, "input");

            BehaviourTreeCompilationResult result =
                BehaviourTreeGraphCompiler.Compile(asset, CreateContext(blackboard: blackboard));

            Assert.That(result.Succeeded, Is.True, string.Join(" | ", result.Errors));

            result.Tree.Process();

            // BlackboardSetValueNodeSettings defaults: key "TargetVisible", value true.
            BlackboardKey key = blackboard.GetOrRegisterKey("TargetVisible");

            Assert.That(blackboard.TryGetValue(key, out bool value), Is.True);
            Assert.That(value, Is.True);
        }

        #endregion

        /// <summary>
        /// Settings type that intentionally does not implement
        /// <see cref="IBehaviourTreeGraphNodeBuilder"/>.
        /// </summary>
        private sealed class BuilderLessNodeSettings : AIGraphNodeSettings { }
    }
}
