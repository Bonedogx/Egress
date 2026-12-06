using System;
using System.Collections.Generic;
using Blackbox.Core.Extensions;
using Blackbox.Runtime.AI.EQS;
using UnityEngine;
using UnityEngine.AI;

namespace Blackbox.Runtime.AI.BehaviourTree {
    public interface IStrategy {
        Node.Status Process();

        void Reset() {
            // Noop
        }
    }

    public class PrepareAttackStrategy : IStrategy {
        readonly float duration;
        readonly Action onBegin;
        readonly Action onComplete;

        float elapsed;
        bool started;

        public PrepareAttackStrategy(float duration, Action onBegin = null, Action onComplete = null) {
            this.duration = duration;
            this.onBegin = onBegin;
            this.onComplete = onComplete;
        }

        public Node.Status Process() {
            if (!started) {
                started = true;
                elapsed = 0f;
                onBegin?.Invoke();
            }

            elapsed += Time.deltaTime;

            if (elapsed >= duration) {
                onComplete?.Invoke();
                return Node.Status.Success;
            }

            return Node.Status.Running;
        }

        public void Reset() {
            started = false;
            elapsed = 0f;
        }
    }

    public class MoveToPositionStrategy : IStrategy {
        readonly NavMeshAgent agent;
        readonly Transform entity;
        readonly Func<Vector3> getPosition;
        readonly float stoppingDistance;

        public MoveToPositionStrategy(
            NavMeshAgent agent,
            Transform entity,
            Func<Vector3> getPosition,
            float stoppingDistance = 0.5f) {
            this.agent = agent;
            this.entity = entity;
            this.getPosition = getPosition;
            this.stoppingDistance = stoppingDistance;
        }

        public Node.Status Process() {
            var pos = getPosition();
            if (pos == Vector3.zero) return Node.Status.Failure;

            agent.SetDestination(pos);
            var lookTarget = new Vector3(pos.x, entity.position.y, pos.z);
            entity.LookAt(agent.nextPosition);

            return Vector3.Distance(entity.position, pos) <= stoppingDistance
                ? Node.Status.Success
                : Node.Status.Running;
        }
    }

    public class EQSMoveStrategy : IStrategy {
        readonly NavMeshAgent agent;
        readonly Transform querier;
        readonly EnvironmentQueryAsset queryAsset;
        readonly Func<Transform> getTarget;
        readonly float stoppingDistance;
        readonly float updateInterval;
        readonly Action onArrived;

        Vector3 cachedDestination;
        bool hasDestination;
        float nextUpdateTime;

        public EQSMoveStrategy(
            NavMeshAgent agent,
            Transform querier,
            EnvironmentQueryAsset queryAsset,
            Func<Transform> getTarget = null,
            float stoppingDistance = 1f,
            float updateInterval = 0.4f,
            Action onArrived = null) {
            this.agent = agent;
            this.querier = querier;
            this.queryAsset = queryAsset;
            this.getTarget = getTarget;
            this.stoppingDistance = stoppingDistance;
            this.updateInterval = updateInterval;
            this.onArrived = onArrived;
        }

        public Node.Status Process() {
            if (queryAsset == null) return Node.Status.Failure;

            // Re-run the query on interval to keep the destination current.
            if (!hasDestination || Time.time >= nextUpdateTime) {
                var target = getTarget?.Invoke();
                var ctx = EQSContext.From(querier, target);
                var result = queryAsset.Run(ctx);

                if (!result.Success) return Node.Status.Failure;

                cachedDestination = result.BestPosition;
                hasDestination = true;
                nextUpdateTime = Time.time + updateInterval;
                agent.SetDestination(cachedDestination);
            }

            if (Vector3.Distance(querier.position, cachedDestination) <= stoppingDistance) {
                onArrived?.Invoke();
                Reset();
                return Node.Status.Success;
            }

            return Node.Status.Running;
        }

        public void Reset() {
            hasDestination = false;
            nextUpdateTime = 0f;
        }
    }


    public class AttackStrategy : IStrategy {
        readonly NavMeshAgent _agent;
        readonly Transform entity;
        readonly Func<Transform> _getTarget;
        readonly float stoppingDistance;

        public AttackStrategy(NavMeshAgent agent, Transform entity, Func<Transform> getTarget,
            float stoppingDistance = 0.5f) {
            _agent = agent;
            this.entity = entity;
            _getTarget = getTarget;
            this.stoppingDistance = stoppingDistance;
        }

        public Node.Status Process() {
            var target = _getTarget();
            if (target == null) return Node.Status.Failure; // safe guard

            var destination = target.position;
            _agent.SetDestination(destination);
            entity.LookAt(destination.With(y: entity.position.y));

            return Vector3.Distance(entity.position, destination) <= stoppingDistance
                ? Node.Status.Success
                : Node.Status.Running;
        }

        public void Reset() {
        }
    }
    
    /// <summary> Returns Running until the duration has elapsed, then Success. Resets with the sequence. </summary>
    public class WaitStrategy : IStrategy {
        private readonly float _duration;
        private float _elapsed;

        public WaitStrategy(float duration) => _duration = duration;

        public Node.Status Process() {
            _elapsed += Time.deltaTime;
            if (_elapsed < _duration) return Node.Status.Running;

            _elapsed = 0f;
            return Node.Status.Success;
        }

        public void Reset() => _elapsed = 0f;
    }


    public class ActionStrategy : IStrategy {
        private readonly Action _doSomething;

        public ActionStrategy(Action doSomething) {
            this._doSomething = doSomething;
        }

        public Node.Status Process() {
            _doSomething();
            return Node.Status.Success;
        }
    }

    public class Condition : IStrategy {
        readonly Func<bool> predicate;

        public Condition(Func<bool> predicate) {
            this.predicate = predicate;
        }

        public Node.Status Process() => predicate() ? Node.Status.Success : Node.Status.Failure;
    }

    public class PatrolStrategy : IStrategy {
        readonly Transform entity;
        readonly NavMeshAgent agent;
        readonly List<Transform> patrolPoints;
        readonly float patrolSpeed;
        int currentIndex;
        bool isPathCalculated;

        public PatrolStrategy(Transform entity, NavMeshAgent agent, List<Transform> patrolPoints,
            float patrolSpeed = 2f) {
            this.entity = entity;
            this.agent = agent;
            this.patrolPoints = patrolPoints;
            this.patrolSpeed = patrolSpeed;
        }

        public Node.Status Process() {
            if (currentIndex == patrolPoints.Count) return Node.Status.Success;

            var target = patrolPoints[currentIndex];
            agent.SetDestination(target.position);
            entity.LookAt(target.position.With(y: entity.position.y));

            if (isPathCalculated && agent.remainingDistance < 0.1f) {
                currentIndex++;
                isPathCalculated = false;
            }

            if (agent.pathPending) {
                isPathCalculated = true;
            }

            return Node.Status.Running;
        }

        public void Reset() => currentIndex = 0;
    }

    public class MoveToTargetTransform : IStrategy {
        readonly Transform entity;
        readonly NavMeshAgent agent;
        readonly Transform target;
        private bool isPathCalculated;

        public MoveToTargetTransform(Transform entity, NavMeshAgent agent, Transform target, bool isPathCalculated) {
            this.entity = entity;
            this.agent = agent;
            this.target = target;
            this.isPathCalculated = isPathCalculated;
        }

        public Node.Status Process() {
            if (Vector3.Distance(entity.position, target.position) < 1f) {
                return Node.Status.Success;
            }

            agent.SetDestination(target.position);
            entity.LookAt(target.position.With(y: entity.position.y));

            if (agent.pathPending) {
                isPathCalculated = true;
            }

            return Node.Status.Running;
        }

        public void Reset() => isPathCalculated = false;
    }
    
    public class MoveToTargetVector3 : IStrategy {
        readonly Transform entity;
        readonly NavMeshAgent agent;
        readonly Vector3 target;
        private bool isPathCalculated;

        public MoveToTargetVector3(Transform entity, NavMeshAgent agent, Vector3 target, bool isPathCalculated) {
            this.entity = entity;
            this.agent = agent;
            this.target = target;
            this.isPathCalculated = isPathCalculated;
        }

        public Node.Status Process() {
            if (Vector3.Distance(entity.position, target) < 1f) {
                return Node.Status.Success;
            }

            agent.SetDestination(target);
            entity.LookAt(target.With(y: entity.position.y));

            if (agent.pathPending) {
                isPathCalculated = true;
            }

            return Node.Status.Running;
        }

        public void Reset() => isPathCalculated = false;
    }
}