namespace Blackbox.Pathfinding.Requests {
    /// <summary>Outcome of a path calculation. Every failure has its own status.</summary>
    public enum PathStatus {
        /// <summary>A complete route from start to end was found.</summary>
        Success,
        /// <summary>Reserved: a route to the closest reachable node. Not produced yet.</summary>
        Partial,
        /// <summary>The start node id does not exist in the graph.</summary>
        InvalidStart,
        /// <summary>The end node id does not exist in the graph.</summary>
        InvalidEnd,
        /// <summary>The start node is unwalkable or its tag is forbidden by the filter.</summary>
        StartBlocked,
        /// <summary>The end node is unwalkable or its tag is forbidden by the filter.</summary>
        EndBlocked,
        /// <summary>Both endpoints are valid but no route connects them.</summary>
        NoPath,
        /// <summary>The search stopped at its configured node-expansion limit.</summary>
        SearchLimitReached,
        /// <summary>The request was cancelled before it was solved. Delivered once, on the next manager Process call.</summary>
        Cancelled,
        /// <summary>No graph was assigned to the request manager when the request was solved.</summary>
        GraphNotReady
    }
}