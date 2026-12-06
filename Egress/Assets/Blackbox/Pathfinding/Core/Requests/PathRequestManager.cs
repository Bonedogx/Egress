using System;
using System.Collections.Generic;
using Blackbox.Pathfinding.Core;

namespace Blackbox.Pathfinding.Requests {
    /// <summary>
    /// Queues path requests and solves them in priority order under a per-call budget. Pure C#:
    /// a Unity component is expected to call <see cref="Process"/> once per frame.
    /// </summary>
    /// <remarks>
    /// Guarantees:
    /// <list type="bullet">
    /// <item>Callbacks are never invoked from <see cref="Request"/>; only from <see cref="Process"/>.</item>
    /// <item>Every accepted request gets exactly one callback: its result, or a Cancelled result
    /// if it was cancelled first. Cancelled results are delivered on the next
    /// <see cref="Process"/> call and do not use up its budget.</item>
    /// <item>Higher priority first; equal priority in submission order.</item>
    /// <item>The graph is read when a request is solved, not when it was submitted. With no graph
    /// assigned, requests complete with <see cref="PathStatus.GraphNotReady"/>.</item>
    /// <item>If a callback (or the graph) throws, the exception propagates out of
    /// <see cref="Process"/>. The failing request has already been dequeued and the manager stays
    /// consistent; remaining requests are handled by the next call.</item>
    /// </list>
    /// Callbacks may safely submit or cancel requests. Not thread-safe.
    /// </remarks>
    public sealed class PathRequestManager {
        private sealed class Pending {
            public int Id;
            public PathRequest Request;
            public Action<PathResult> Callback;
            public QueueKey Key;
        }

        private readonly struct QueueKey {
            public readonly int Priority;
            public readonly int Sequence;
            public readonly int Id;

            public QueueKey(int priority, int sequence, int id) {
                Priority = priority;
                Sequence = sequence;
                Id = id;
            }
        }

        private sealed class QueueKeyComparer : IComparer<QueueKey> {
            public int Compare(QueueKey a, QueueKey b) {
                if (a.Priority != b.Priority) return b.Priority.CompareTo(a.Priority); // higher priority first
                return a.Sequence.CompareTo(b.Sequence);
            }
        }

        private readonly Dictionary<int, Pending> pending = new Dictionary<int, Pending>();
        private readonly SortedSet<QueueKey> queue = new SortedSet<QueueKey>(new QueueKeyComparer());
        private readonly Queue<KeyValuePair<int, Action<PathResult>>> cancelled = new Queue<KeyValuePair<int, Action<PathResult>>>();
        private readonly PathSolver solver = new PathSolver();
        private int nextId = 1;
        private int nextSequence;

        public PathRequestManager(ISpatialGraph graph = null) => Graph = graph;

        /// <summary>The graph requests are solved against. May be changed at any time.</summary>
        public ISpatialGraph Graph { get; set; }

        /// <summary>Requests waiting to be solved (excludes cancelled ones awaiting delivery).</summary>
        public int PendingCount => pending.Count;

        /// <summary>Queues a request. The callback runs later, from <see cref="Process"/>.</summary>
        /// <exception cref="ArgumentNullException">Request or callback is null.</exception>
        public RequestHandle Request(PathRequest request, Action<PathResult> onComplete) {
            if (request == null) throw new ArgumentNullException(nameof(request));
            if (onComplete == null) throw new ArgumentNullException(nameof(onComplete));

            int id = nextId++;
            var entry = new Pending {
                Id = id,
                Request = request,
                Callback = onComplete,
                Key = new QueueKey(request.Priority, nextSequence++, id)
            };

            pending.Add(id, entry);
            queue.Add(entry.Key);
            return new RequestHandle(id);
        }

        /// <summary>True while the request is queued and not yet solved or cancelled.</summary>
        public bool IsPending(RequestHandle handle) => pending.ContainsKey(handle.Id);

        /// <summary>
        /// Cancels a queued request. Returns false if it is unknown, already solved, or already
        /// cancelled. A cancelled request still receives one callback with status Cancelled.
        /// </summary>
        public bool Cancel(RequestHandle handle) {
            if (!pending.TryGetValue(handle.Id, out Pending entry)) return false;

            pending.Remove(handle.Id);
            queue.Remove(entry.Key);
            cancelled.Enqueue(new KeyValuePair<int, Action<PathResult>>(entry.Id, entry.Callback));
            return true;
        }

        /// <summary>
        /// Delivers pending cancellations, then solves up to <paramref name="maxRequests"/> queued
        /// requests. Returns how many requests were solved.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">maxRequests is less than 1.</exception>
        public int Process(int maxRequests) {
            if (maxRequests < 1)
                throw new ArgumentOutOfRangeException(nameof(maxRequests), maxRequests, "Budget must be at least 1.");

            DeliverCancelled();

            int solved = 0;
            while (solved < maxRequests && queue.Count > 0) {
                QueueKey key = queue.Min;
                queue.Remove(key);
                Pending entry = pending[key.Id];
                pending.Remove(key.Id);

                ISpatialGraph graph = Graph;
                PathResult result = graph == null
                    ? PathResult.Failure(PathStatus.GraphNotReady, "No graph is assigned to the request manager.")
                    : solver.Solve(graph, entry.Request);

                solved++;
                entry.Callback(result.WithRequestId(entry.Id));
                DeliverCancelled(); // cancellations made inside the callback
            }

            return solved;
        }

        private void DeliverCancelled() {
            while (cancelled.Count > 0) {
                KeyValuePair<int, Action<PathResult>> item = cancelled.Dequeue();
                item.Value(PathResult.Failure(PathStatus.Cancelled, "The request was cancelled.").WithRequestId(item.Key));
            }
        }
    }
}