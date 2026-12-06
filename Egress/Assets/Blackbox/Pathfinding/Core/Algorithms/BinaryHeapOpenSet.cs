using System;

namespace Blackbox.Pathfinding.Algorithms {
    /// <summary>An entry in the A* open set. F = G + H.</summary>
    public readonly struct OpenEntry {
        public readonly int Node;
        public readonly long G;
        public readonly long H;
        public long F => G + H;

        public OpenEntry(int node, long g, long h) {
            Node = node;
            G = g;
            H = h;
        }
    }

    /// <summary>
    /// Array-backed min-heap ordered by F, then lower H (prefers entries closer to the goal),
    /// then lower node id so ordering is fully deterministic.
    /// </summary>
    public sealed class BinaryHeapOpenSet {
        private OpenEntry[] items = new OpenEntry[64];
        private int count;

        public int Count => count;

        public void Clear() => count = 0;

        public void Push(OpenEntry entry) {
            if (count == items.Length) Array.Resize(ref items, count * 2);

            int i = count++;
            while (i > 0) {
                int parent = (i - 1) >> 1;
                if (!Less(entry, items[parent])) break;
                items[i] = items[parent];
                i = parent;
            }

            items[i] = entry;
        }

        public bool TryPop(out OpenEntry entry) {
            if (count == 0) {
                entry = default;
                return false;
            }

            entry = items[0];
            OpenEntry last = items[--count];

            if (count > 0) {
                int i = 0;
                int half = count >> 1;
                while (i < half) {
                    int child = 2 * i + 1;
                    int right = child + 1;
                    if (right < count && Less(items[right], items[child])) child = right;
                    if (!Less(items[child], last)) break;
                    items[i] = items[child];
                    i = child;
                }

                items[i] = last;
            }

            return true;
        }

        private static bool Less(in OpenEntry a, in OpenEntry b) {
            long fa = a.F, fb = b.F;
            if (fa != fb) return fa < fb;
            if (a.H != b.H) return a.H < b.H;
            return a.Node < b.Node;
        }
    }
}