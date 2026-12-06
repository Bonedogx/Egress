using System;
using Blackbox.Pathfinding.Requests;

namespace Blackbox.Pathfinding.Navigation {
    /// <summary>What a navigation agent is doing.</summary>
    public enum NavigationState {
        /// <summary>No destination.</summary>
        Idle,
        /// <summary>A destination is set but no path has arrived for it yet.</summary>
        WaitingForPath,
        /// <summary>Following a path (also while a repath is pending, so the agent does not stall).</summary>
        Following,
        /// <summary>Reached the destination (within the stopping distance of the end of the path).</summary>
        Arrived,
        /// <summary>The last path request failed; see the failure status.</summary>
        Failed
    }

    /// <summary>
    /// The agent's state machine, kept free of engine code so every transition can be unit tested.
    /// </summary>
    /// <remarks>
    /// Transitions: DestinationSet -> WaitingForPath (from anywhere); PathSucceeded -> Following (from
    /// anywhere with a destination, so a moving target can leave Arrived/Failed); PathFailed -> Failed;
    /// DestinationReached -> Arrived (only from Following); Teleported -> WaitingForPath (the old path is
    /// no longer valid); DestinationCleared -> Idle. Events for a cleared destination are ignored, so a
    /// late result cannot revive an agent that was stopped.
    /// </remarks>
    public sealed class NavigationStateTracker {
        public NavigationState State { get; private set; } = NavigationState.Idle;

        public bool HasDestination { get; private set; }

        /// <summary>Why the last request failed; <see cref="PathStatus.Success"/> when it did not.</summary>
        public PathStatus FailureStatus { get; private set; } = PathStatus.Success;

        /// <summary>Raised with (old, new) whenever the state actually changes.</summary>
        public event Action<NavigationState, NavigationState> Changed;

        public void DestinationSet() {
            HasDestination = true;
            FailureStatus = PathStatus.Success;
            Set(NavigationState.WaitingForPath);
        }

        public void DestinationCleared() {
            HasDestination = false;
            FailureStatus = PathStatus.Success;
            Set(NavigationState.Idle);
        }

        public void PathSucceeded() {
            if (!HasDestination) return;
            FailureStatus = PathStatus.Success;
            Set(NavigationState.Following);
        }

        /// <exception cref="ArgumentException">Status is Success.</exception>
        public void PathFailed(PathStatus status) {
            if (status == PathStatus.Success) throw new ArgumentException("A failure needs a failure status.", nameof(status));
            if (!HasDestination) return;
            FailureStatus = status;
            Set(NavigationState.Failed);
        }

        public void DestinationReached() {
            if (State == NavigationState.Following) Set(NavigationState.Arrived);
        }

        public void Teleported() {
            if (HasDestination) {
                FailureStatus = PathStatus.Success;
                Set(NavigationState.WaitingForPath);
            }
        }

        private void Set(NavigationState next) {
            if (State == next) return;
            NavigationState previous = State;
            State = next;
            Changed?.Invoke(previous, next);
        }
    }
}