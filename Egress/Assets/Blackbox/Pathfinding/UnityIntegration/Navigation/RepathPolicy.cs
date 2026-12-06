using System;
using UnityEngine;

namespace Blackbox.Pathfinding.Navigation {
    /// <summary>Why a new path should be requested.</summary>
    public enum RepathReason {
        None,
        /// <summary>First request for a newly assigned destination.</summary>
        Initial,
        /// <summary>Explicitly forced, for example after a teleport.</summary>
        Forced,
        /// <summary>The graph was rescanned or replaced since the last request.</summary>
        GraphChanged,
        /// <summary>The destination moved further than the threshold since the last request.</summary>
        TargetMoved,
        /// <summary>The periodic repath interval elapsed.</summary>
        Periodic
    }

    /// <summary>
    /// Tuning for <see cref="RepathPolicy"/>. Use <see cref="Default"/> or the explicit constructor:
    /// <c>new RepathSettings()</c> and <c>default</c> give all zeros (no throttle, any movement repaths, no
    /// graph-change repath), not the defaults below.
    /// </summary>
    public readonly struct RepathSettings {
        /// <summary>0.5 s throttle, 0.5 m move threshold, no periodic repath, repath on graph change.</summary>
        public static RepathSettings Default => new RepathSettings(0.5f, 0.5f, 0f, true);

        /// <summary>Minimum seconds between requests (throttle). Initial and forced requests ignore it.</summary>
        public float MinInterval { get; }

        /// <summary>The destination must move more than this many metres to trigger a repath. 0 means any movement.</summary>
        public float MoveThreshold { get; }

        /// <summary>Repath this often while following even if nothing moved. 0 disables periodic repaths.</summary>
        public float PeriodicInterval { get; }

        /// <summary>Repath when the graph is rescanned or replaced.</summary>
        public bool RepathOnGraphChange { get; }

        /// <exception cref="ArgumentOutOfRangeException">A time or distance is negative or not finite.</exception>
        public RepathSettings(float minInterval = 0.5f, float moveThreshold = 0.5f, float periodicInterval = 0f,
            bool repathOnGraphChange = true) {
            Check(minInterval, nameof(minInterval));
            Check(moveThreshold, nameof(moveThreshold));
            Check(periodicInterval, nameof(periodicInterval));
            MinInterval = minInterval;
            MoveThreshold = moveThreshold;
            PeriodicInterval = periodicInterval;
            RepathOnGraphChange = repathOnGraphChange;
        }

        private static void Check(float value, string name) {
            if (!(value >= 0f) || float.IsInfinity(value))
                throw new ArgumentOutOfRangeException(name, value, "Must be a finite number >= 0.");
        }
    }

    /// <summary>Everything the policy needs to know about the agent right now.</summary>
    public readonly struct RepathContext {
        public readonly bool HasDestination;
        public readonly NavigationState State;
        /// <summary>A request for this agent is already queued.</summary>
        public readonly bool RequestPending;
        /// <summary>No request has been made yet for the current destination.</summary>
        public readonly bool NeedsInitialRequest;
        /// <summary>The caller demands a fresh path now (teleport).</summary>
        public readonly bool ForceRepath;
        public readonly bool GraphChanged;
        public readonly float Now;
        public readonly float LastRequestTime;
        public readonly Vector3 Destination;
        public readonly Vector3 LastRequestedDestination;

        public RepathContext(bool hasDestination, NavigationState state, bool requestPending, bool needsInitialRequest,
            bool forceRepath, bool graphChanged, float now, float lastRequestTime, Vector3 destination,
            Vector3 lastRequestedDestination) {
            HasDestination = hasDestination;
            State = state;
            RequestPending = requestPending;
            NeedsInitialRequest = needsInitialRequest;
            ForceRepath = forceRepath;
            GraphChanged = graphChanged;
            Now = now;
            LastRequestTime = lastRequestTime;
            Destination = destination;
            LastRequestedDestination = lastRequestedDestination;
        }
    }

    /// <summary>Decides when an agent should ask for a new path. Pure logic.</summary>
    /// <remarks>
    /// Rules, in order: no destination -> None. Forced -> Forced (ignores pending and throttle). A request already
    /// pending -> None (it will be solved against the current graph anyway). First request for a destination ->
    /// Initial (ignores the throttle). Within the minimum interval -> None. Graph changed -> GraphChanged (not while
    /// Arrived). Destination moved beyond the threshold -> TargetMoved. Failed or Arrived agents never repath
    /// periodically, so a failure retries only on graph change or target movement. Otherwise the periodic interval,
    /// if enabled, triggers Periodic.
    /// </remarks>
    public static class RepathPolicy {
        public static RepathReason Decide(RepathSettings settings, in RepathContext context) {
            if (!context.HasDestination) return RepathReason.None;
            if (context.ForceRepath) return RepathReason.Forced;
            if (context.RequestPending) return RepathReason.None;
            if (context.NeedsInitialRequest) return RepathReason.Initial;

            float sinceLast = context.Now - context.LastRequestTime;
            if (sinceLast < settings.MinInterval) return RepathReason.None;

            if (settings.RepathOnGraphChange && context.GraphChanged && context.State != NavigationState.Arrived)
                return RepathReason.GraphChanged;

            float threshold = settings.MoveThreshold;
            Vector3 moved = context.Destination - context.LastRequestedDestination;
            if (moved.sqrMagnitude > threshold * threshold) return RepathReason.TargetMoved;

            if (context.State == NavigationState.Failed || context.State == NavigationState.Arrived) return RepathReason.None;

            if (settings.PeriodicInterval > 0f && sinceLast >= settings.PeriodicInterval) return RepathReason.Periodic;
            return RepathReason.None;
        }
    }
}