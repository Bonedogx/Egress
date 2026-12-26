using System;
using System.Collections.Generic;
using System.Reflection;
using Blackbox.Runtime.AI.BehaviourTree;
using Blackbox.Runtime.AI.BehaviourTree.Blackboard;
using Blackbox.Runtime.AI.BehaviourTree.Graphs;
using Blackbox.Runtime.AI.Graphs;
using Blackbox.Runtime.AI.StateMachine.Graphs;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Blackbox.AI.Tests.EditMode {
    public sealed class StateMachineGraphCompilerTests {
        private readonly List<AIGraphAsset> CreatedAssets = new();
        private readonly List<GameObject> CreatedObjects = new();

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

        private AIGraphAsset CreateStateMachine() {
            AIGraphAsset asset = ScriptableObject.CreateInstance<AIGraphAsset>();
            asset.SetGraphType(AIGraphType.StateMachine);
            asset.EnsureGraphId();
            CreatedAssets.Add(asset);
            return asset;
        }

        private GameObject CreateAgent() {
            GameObject agent = new("TestAgent");
            CreatedObjects.Add(agent);
            return agent;
        }

        private StateMachineBuildContext CreateContext(
            GameObject agent = null,
            Blackboard blackboard = null) {
            return new StateMachineBuildContext(
                agent ?? CreateAgent(),
                blackboard ?? new Blackboard());
        }

        private AIGraphNodeData AddState(
            AIGraphAsset asset,
            string name,
            Vector2 position,
            string stateName = null) {
            StateNodeSettings settings = new();

            if (stateName != null) {
                SetPrivateField(settings, "stateName", stateName);
            }

            return asset.AddNode("sm.state", name, position, settings);
        }

        private AIGraphNodeData AddTransition(
            AIGraphAsset asset,
            string name,
            Vector2 position,
            string targetStateId,
            TransitionCondition condition = TransitionCondition.Always,
            string keyName = null,
            BlackboardComparisonOperator op = BlackboardComparisonOperator.Equal,
            AnyValue? expected = null) {
            TransitionNodeSettings settings = new();
            SetPrivateField(settings, "targetStateNodeId", targetStateId);
            SetPrivateField(settings, "condition", condition);

            if (keyName != null) {
                SetPrivateField(settings, "keyName", keyName);
            }

            if (expected.HasValue) {
                SetPrivateField(settings, "comparisonOperator", op);
                SetPrivateField(settings, "expectedValue", expected.Value);
            }

            return asset.AddNode("sm.transition", name, position, settings);
        }

        private AIGraphNodeData AddBlackboardAction(
            AIGraphAsset asset,
            string keyName,
            AnyValue value,
            Vector2 position) {
            BlackboardSetValueNodeSettings settings = new();
            SetPrivateField(settings, "keyName", keyName);
            SetPrivateField(settings, "assignedValue", value);

            return asset.AddNode(
                "bt.blackboard.set-value",
                "Set Value",
                position,
                settings);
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

        #endregion

        #region Failure Cases

        [Test]
        public void Compile_NullAsset_Fails() {
            StateMachineCompilationResult result =
                StateMachineGraphCompiler.Compile(null, CreateContext());

            Assert.That(result.Succeeded, Is.False);
            Assert.That(result.Errors, Has.Some.Contains("State Machine graph asset is null."));
        }

        [Test]
        public void Compile_NullContext_Fails() {
            AIGraphAsset asset = CreateStateMachine();
            AddState(asset, "State", Vector2.zero);

            StateMachineCompilationResult result =
                StateMachineGraphCompiler.Compile(asset, null);

            Assert.That(result.Succeeded, Is.False);
            Assert.That(result.Errors, Has.Some.Contains("State Machine build context is null."));
        }

        [Test]
        public void Compile_NonStateMachineGraph_Fails() {
            AIGraphAsset asset = ScriptableObject.CreateInstance<AIGraphAsset>();
            asset.SetGraphType(AIGraphType.BehaviourTree);
            asset.EnsureGraphId();
            CreatedAssets.Add(asset);

            StateMachineCompilationResult result =
                StateMachineGraphCompiler.Compile(asset, CreateContext());

            Assert.That(result.Succeeded, Is.False);
            Assert.That(result.Errors, Has.Some.Contains("Cannot compile a graph that is not a State Machine."));
        }

        [Test]
        public void Compile_EmptyGraph_Fails() {
            AIGraphAsset asset = CreateStateMachine();

            StateMachineCompilationResult result =
                StateMachineGraphCompiler.Compile(asset, CreateContext());

            Assert.That(result.Succeeded, Is.False);
            Assert.That(result.Errors, Has.Some.Contains("State Machine contains no nodes."));
        }

        [Test]
        public void Compile_NoStates_Fails() {
            AIGraphAsset asset = CreateStateMachine();
            asset.AddNode(
                "bt.blackboard.set-value",
                "Stray",
                Vector2.zero,
                new BlackboardSetValueNodeSettings());

            StateMachineCompilationResult result =
                StateMachineGraphCompiler.Compile(asset, CreateContext());

            Assert.That(result.Succeeded, Is.False);
            Assert.That(result.Errors, Has.Some.Contains("State Machine must contain at least one state."));
        }

        [Test]
        public void Compile_TransitionWithoutTarget_Fails() {
            AIGraphAsset asset = CreateStateMachine();
            AddState(asset, "Idle", Vector2.zero);
            AddTransition(asset, "Transition", new Vector2(200f, 0f), null);

            StateMachineCompilationResult result =
                StateMachineGraphCompiler.Compile(asset, CreateContext());

            Assert.That(result.Succeeded, Is.False);
            Assert.That(result.Errors, Has.Some.Contains("has no target state"));
        }

        [Test]
        public void Compile_TransitionWithMissingTarget_Fails() {
            AIGraphAsset asset = CreateStateMachine();
            AddState(asset, "Idle", Vector2.zero);
            AddTransition(asset, "Transition", new Vector2(200f, 0f), "nonexistent-id");

            StateMachineCompilationResult result =
                StateMachineGraphCompiler.Compile(asset, CreateContext());

            Assert.That(result.Succeeded, Is.False);
            Assert.That(result.Errors, Has.Some.Contains("targets missing state"));
        }

        [Test]
        public void Compile_UnsupportedBlackboardOperator_Fails() {
            AIGraphAsset asset = CreateStateMachine();
            AIGraphNodeData state = AddState(asset, "Idle", Vector2.zero);
            AddTransition(
                asset,
                "Transition",
                new Vector2(200f, 0f),
                state.Id,
                TransitionCondition.BlackboardComparison,
                keyName: "SomeKey",
                op: BlackboardComparisonOperator.GreaterThan,
                expected: new AnyValue { type = AnyValue.ValueType.Bool, boolValue = true });

            StateMachineCompilationResult result =
                StateMachineGraphCompiler.Compile(asset, CreateContext());

            Assert.That(result.Succeeded, Is.False);
            Assert.That(result.Errors, Has.Some.Contains("is not supported"));
        }

        [Test]
        public void Compile_TransitionWithMultipleSources_Fails() {
            AIGraphAsset asset = CreateStateMachine();
            AIGraphNodeData stateA = AddState(asset, "A", Vector2.zero);
            AIGraphNodeData stateB = AddState(asset, "B", new Vector2(0f, 200f));
            AIGraphNodeData transition = AddTransition(
                asset,
                "Transition",
                new Vector2(200f, 0f),
                stateA.Id);

            asset.AddEdge(stateA.Id, "output", transition.Id, "input");
            asset.AddEdge(stateB.Id, "output", transition.Id, "input");

            StateMachineCompilationResult result =
                StateMachineGraphCompiler.Compile(asset, CreateContext());

            Assert.That(result.Succeeded, Is.False);
            Assert.That(result.Errors, Has.Some.Contains("multiple source states"));
        }

        [Test]
        public void Compile_StateWithTooManyChildren_Fails() {
            AIGraphAsset asset = CreateStateMachine();
            AIGraphNodeData state = AddState(asset, "State", Vector2.zero);

            AIGraphNodeData child1 = AddBlackboardAction(
                asset, "Key1",
                new AnyValue { type = AnyValue.ValueType.Int, intValue = 1 },
                new Vector2(100f, -75f));
            AIGraphNodeData child2 = AddBlackboardAction(
                asset, "Key2",
                new AnyValue { type = AnyValue.ValueType.Int, intValue = 2 },
                new Vector2(100f, -25f));
            AIGraphNodeData child3 = AddBlackboardAction(
                asset, "Key3",
                new AnyValue { type = AnyValue.ValueType.Int, intValue = 3 },
                new Vector2(100f, 25f));
            AIGraphNodeData child4 = AddBlackboardAction(
                asset, "Key4",
                new AnyValue { type = AnyValue.ValueType.Int, intValue = 4 },
                new Vector2(100f, 75f));

            asset.AddEdge(state.Id, "output", child1.Id, "input");
            asset.AddEdge(state.Id, "output", child2.Id, "input");
            asset.AddEdge(state.Id, "output", child3.Id, "input");
            asset.AddEdge(state.Id, "output", child4.Id, "input");

            StateMachineCompilationResult result =
                StateMachineGraphCompiler.Compile(asset, CreateContext());

            Assert.That(result.Succeeded, Is.False);
            Assert.That(result.Errors, Has.Some.Contains("at most three child action nodes"));
        }

        [Test]
        public void Compile_StateWithNestedState_Fails() {
            AIGraphAsset asset = CreateStateMachine();
            AIGraphNodeData outer = AddState(asset, "Outer", Vector2.zero);
            AIGraphNodeData inner = AddState(asset, "Inner", new Vector2(100f, 0f));

            asset.AddEdge(outer.Id, "output", inner.Id, "input");

            StateMachineCompilationResult result =
                StateMachineGraphCompiler.Compile(asset, CreateContext());

            Assert.That(result.Succeeded, Is.False);
            Assert.That(result.Errors, Has.Some.Contains("cannot contain another state or transition"));
        }

        #endregion

        #region Success Cases

        [Test]
        public void Compile_SimpleStateMachine_Succeeds() {
            AIGraphAsset asset = CreateStateMachine();
            AddState(asset, "Idle", Vector2.zero, "IdleState");
            AddState(asset, "Patrol", new Vector2(0f, 200f), "PatrolState");

            StateMachineCompilationResult result =
                StateMachineGraphCompiler.Compile(asset, CreateContext());

            Assert.That(result.Succeeded, Is.True);
            Assert.That(result.Machine, Is.Not.Null);
            Assert.That(result.Machine.CurrentState.Name, Is.EqualTo("IdleState"));
        }

        [Test]
        public void Compile_TransitionWithTarget_Succeeds() {
            AIGraphAsset asset = CreateStateMachine();
            AIGraphNodeData idle = AddState(asset, "Idle", Vector2.zero);
            AIGraphNodeData patrol = AddState(asset, "Patrol", new Vector2(0f, 200f));
            AddTransition(asset, "Go", new Vector2(100f, 100f), patrol.Id);

            StateMachineCompilationResult result =
                StateMachineGraphCompiler.Compile(asset, CreateContext());

            Assert.That(result.Succeeded, Is.True);
        }

        [Test]
        public void Compile_StateWithActions_Succeeds() {
            AIGraphAsset asset = CreateStateMachine();
            AIGraphNodeData state = AddState(asset, "State", Vector2.zero);
            AddBlackboardAction(
                asset,
                "Counter",
                new AnyValue { type = AnyValue.ValueType.Int, intValue = 42 },
                new Vector2(100f, 0f));

            // Wire the action as a child of the state.
            AIGraphNodeData action = asset.Nodes[asset.Nodes.Count - 1];
            asset.AddEdge(state.Id, "output", action.Id, "input");

            StateMachineCompilationResult result =
                StateMachineGraphCompiler.Compile(asset, CreateContext());

            Assert.That(result.Succeeded, Is.True);
        }

        [Test]
        public void Compile_ThreeActions_Succeeds() {
            AIGraphAsset asset = CreateStateMachine();
            AIGraphNodeData state = AddState(asset, "State", Vector2.zero);

            AIGraphNodeData enter = AddBlackboardAction(
                asset, "OnEnter",
                new AnyValue { type = AnyValue.ValueType.Int, intValue = 1 },
                new Vector2(100f, -50f));
            AIGraphNodeData update = AddBlackboardAction(
                asset, "OnUpdate",
                new AnyValue { type = AnyValue.ValueType.Int, intValue = 2 },
                new Vector2(100f, 0f));
            AIGraphNodeData exit = AddBlackboardAction(
                asset, "OnExit",
                new AnyValue { type = AnyValue.ValueType.Int, intValue = 3 },
                new Vector2(100f, 50f));

            asset.AddEdge(state.Id, "output", enter.Id, "input");
            asset.AddEdge(state.Id, "output", update.Id, "input");
            asset.AddEdge(state.Id, "output", exit.Id, "input");

            StateMachineCompilationResult result =
                StateMachineGraphCompiler.Compile(asset, CreateContext());

            Assert.That(result.Succeeded, Is.True);
        }

        [Test]
        public void Compile_GlobalTransition_Succeeds() {
            AIGraphAsset asset = CreateStateMachine();
            AIGraphNodeData idle = AddState(asset, "Idle", Vector2.zero);
            AIGraphNodeData patrol = AddState(asset, "Patrol", new Vector2(0f, 200f));

            // Transition with no source edge = global (fires from any state).
            AddTransition(asset, "Always", new Vector2(100f, 100f), patrol.Id);

            StateMachineCompilationResult result =
                StateMachineGraphCompiler.Compile(asset, CreateContext());

            Assert.That(result.Succeeded, Is.True);
        }

        [Test]
        public void Compile_SourceQualifiedTransition_Succeeds() {
            AIGraphAsset asset = CreateStateMachine();
            AIGraphNodeData idle = AddState(asset, "Idle", Vector2.zero);
            AIGraphNodeData patrol = AddState(asset, "Patrol", new Vector2(0f, 200f));
            AIGraphNodeData transition = AddTransition(
                asset, "Go", new Vector2(100f, 100f), patrol.Id);

            asset.AddEdge(idle.Id, "output", transition.Id, "input");

            StateMachineCompilationResult result =
                StateMachineGraphCompiler.Compile(asset, CreateContext());

            Assert.That(result.Succeeded, Is.True);
        }

        #endregion

        #region Runtime Behaviour

        [Test]
        public void Runtime_Start_EntersInitialState() {
            List<string> order = new();
            StateRuntime state = new(
                "state-1",
                "TestState",
                new List<IStrategy> { new ActionStrategy(() => order.Add("enter")) },
                new List<IStrategy> { new ActionStrategy(() => order.Add("update")) },
                new List<IStrategy> { new ActionStrategy(() => order.Add("exit")) });

            StateMachineRuntime machine = new(
                new List<StateRuntime> { state },
                new List<StateTransition>(),
                0);

            machine.Start();

            Assert.That(order, Is.EqualTo(new[] { "enter" }));
        }

        [Test]
        public void Runtime_Tick_RunsUpdateActions() {
            List<string> order = new();
            StateRuntime state = new(
                "state-1",
                "TestState",
                new List<IStrategy>(),
                new List<IStrategy> {
                    new ActionStrategy(() => order.Add("update1")),
                    new ActionStrategy(() => order.Add("update2"))
                },
                new List<IStrategy>());

            StateMachineRuntime machine = new(
                new List<StateRuntime> { state },
                new List<StateTransition>(),
                0);

            machine.Tick();

            Assert.That(order, Is.EqualTo(new[] { "update1", "update2" }));
        }

        [Test]
        public void Runtime_Transition_FiresWhenConditionTrue() {
            List<string> order = new();
            StateRuntime idle = new(
                "idle", "Idle",
                new List<IStrategy> { new ActionStrategy(() => order.Add("idle-enter")) },
                new List<IStrategy>(),
                new List<IStrategy> { new ActionStrategy(() => order.Add("idle-exit")) });

            StateRuntime patrol = new(
                "patrol", "Patrol",
                new List<IStrategy> { new ActionStrategy(() => order.Add("patrol-enter")) },
                new List<IStrategy>(),
                new List<IStrategy>());

            StateTransition transition = new(0, 1, () => true);

            StateMachineRuntime machine = new(
                new List<StateRuntime> { idle, patrol },
                new List<StateTransition> { transition },
                0);

            machine.Start();
            bool fired = machine.Tick();

            Assert.That(fired, Is.True);
            Assert.That(machine.CurrentState.Name, Is.EqualTo("Patrol"));
            Assert.That(order, Is.EqualTo(new[] { "idle-enter", "idle-exit", "patrol-enter" }));
        }

        [Test]
        public void Runtime_Transition_DoesNotFireWhenConditionFalse() {
            StateRuntime idle = new("idle", "Idle",
                new List<IStrategy>(), new List<IStrategy>(), new List<IStrategy>());
            StateRuntime patrol = new("patrol", "Patrol",
                new List<IStrategy>(), new List<IStrategy>(), new List<IStrategy>());

            StateTransition transition = new(0, 1, () => false);

            StateMachineRuntime machine = new(
                new List<StateRuntime> { idle, patrol },
                new List<StateTransition> { transition },
                0);

            bool fired = machine.Tick();

            Assert.That(fired, Is.False);
            Assert.That(machine.CurrentState.Name, Is.EqualTo("Idle"));
        }

        [Test]
        public void Runtime_SourceQualifiedTransition_OnlyFiresFromSourceState() {
            StateRuntime idle = new("idle", "Idle",
                new List<IStrategy>(), new List<IStrategy>(), new List<IStrategy>());
            StateRuntime patrol = new("patrol", "Patrol",
                new List<IStrategy>(), new List<IStrategy>(), new List<IStrategy>());
            StateRuntime attack = new("attack", "Attack",
                new List<IStrategy>(), new List<IStrategy>(), new List<IStrategy>());

            // idle -> patrol (source = idle, index 0)
            StateTransition idleToPatrol = new(0, 1, () => true);
            // patrol -> attack (source = patrol, index 1)
            StateTransition patrolToAttack = new(1, 2, () => true);

            StateMachineRuntime machine = new(
                new List<StateRuntime> { idle, patrol, attack },
                new List<StateTransition> { idleToPatrol, patrolToAttack },
                0);

            machine.Tick();
            Assert.That(machine.CurrentState.Name, Is.EqualTo("Patrol"));

            machine.Tick();
            Assert.That(machine.CurrentState.Name, Is.EqualTo("Attack"));
        }

        [Test]
        public void Runtime_GlobalTransition_FiresFromAnyState() {
            StateRuntime a = new("a", "A",
                new List<IStrategy>(), new List<IStrategy>(), new List<IStrategy>());
            StateRuntime b = new("b", "B",
                new List<IStrategy>(), new List<IStrategy>(), new List<IStrategy>());

            // Global transition: source index -1.
            StateTransition global = new(-1, 1, () => true);

            StateMachineRuntime machine = new(
                new List<StateRuntime> { a, b },
                new List<StateTransition> { global },
                0);

            bool fired = machine.Tick();

            Assert.That(fired, Is.True);
            Assert.That(machine.CurrentState.Name, Is.EqualTo("B"));
        }

        [Test]
        public void Runtime_SourceQualifiedPreferredOverGlobal() {
            List<string> order = new();
            StateRuntime a = new("a", "A",
                new List<IStrategy>(), new List<IStrategy>(), new List<IStrategy>());
            StateRuntime b = new("b", "B",
                new List<IStrategy>(), new List<IStrategy>(), new List<IStrategy>());
            StateRuntime c = new("c", "C",
                new List<IStrategy> { new ActionStrategy(() => order.Add("c-enter")) },
                new List<IStrategy>(), new List<IStrategy>());

            // Global: A -> B (always)
            StateTransition global = new(-1, 1, () => true);
            // Source-qualified: A -> C (always)
            StateTransition qualified = new(0, 2, () => true);

            StateMachineRuntime machine = new(
                new List<StateRuntime> { a, b, c },
                new List<StateTransition> { global, qualified },
                0);

            machine.Tick();

            // Qualified transition should win over global.
            Assert.That(machine.CurrentState.Name, Is.EqualTo("C"));
            Assert.That(order, Is.EqualTo(new[] { "c-enter" }));
        }

        [Test]
        public void Runtime_TransitionTo_SameState_NoOp() {
            List<string> order = new();
            StateRuntime state = new("s", "S",
                new List<IStrategy> { new ActionStrategy(() => order.Add("enter")) },
                new List<IStrategy>(), new List<IStrategy>());

            StateMachineRuntime machine = new(
                new List<StateRuntime> { state },
                new List<StateTransition>(),
                0);

            machine.TransitionTo(0);

            Assert.That(order, Is.Empty);
        }

        [Test]
        public void Runtime_TransitionTo_InvalidIndex_Throws() {
            StateRuntime state = new("s", "S",
                new List<IStrategy>(), new List<IStrategy>(), new List<IStrategy>());

            StateMachineRuntime machine = new(
                new List<StateRuntime> { state },
                new List<StateTransition>(),
                0);

            Assert.That(
                () => machine.TransitionTo(99),
                Throws.ArgumentNullException);
        }

        [Test]
        public void Runtime_MultipleTransitions_FirstMatchWins() {
            StateRuntime a = new("a", "A",
                new List<IStrategy>(), new List<IStrategy>(), new List<IStrategy>());
            StateRuntime b = new("b", "B",
                new List<IStrategy>(), new List<IStrategy>(), new List<IStrategy>());
            StateRuntime c = new("c", "C",
                new List<IStrategy>(), new List<IStrategy>(), new List<IStrategy>());

            // Both qualified from A, but only the second matches.
            StateTransition first = new(0, 1, () => false);
            StateTransition second = new(0, 2, () => true);

            StateMachineRuntime machine = new(
                new List<StateRuntime> { a, b, c },
                new List<StateTransition> { first, second },
                0);

            machine.Tick();

            Assert.That(machine.CurrentState.Name, Is.EqualTo("C"));
        }

        #endregion
    }
}
