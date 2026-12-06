using System;
using System.Collections.Generic;
using SkunkWorks.Runtime;
using UnityEngine.ProBuilder;

namespace SkunkWorks.Tools.Surface {
    /// <summary>The faces currently being edited in Surface mode. Entries that no longer exist (mesh rebuilt, brush deleted) are dropped automatically.</summary>
    internal static class SurfaceSelection {
        internal sealed class Entry {
            public readonly SkunkBrush Brush;
            public readonly ProBuilderMesh Mesh;
            public readonly Face Face;

            public Entry(FacePick pick) {
                Brush = pick.Brush;
                Mesh = pick.Mesh;
                Face = pick.Face;
            }
        }

        private static readonly List<Entry> Selected = new();

        public static event Action Changed;

        public static IReadOnlyList<Entry> Entries {
            get {
                Selected.RemoveAll(e => e.Brush == null || e.Mesh == null || !e.Mesh.faces.Contains(e.Face));
                return Selected;
            }
        }

        public static int Count => Entries.Count;

        public static void SelectOnly(FacePick pick) {
            Selected.Clear();
            Selected.Add(new Entry(pick));
            RaiseChanged();
        }

        public static void Toggle(FacePick pick) {
            int index = Selected.FindIndex(e => e.Face == pick.Face);
            if (index >= 0) Selected.RemoveAt(index);
            else Selected.Add(new Entry(pick));
            RaiseChanged();
        }

        public static void Clear() {
            if (Selected.Count == 0) return;
            Selected.Clear();
            RaiseChanged();
        }

        public static void RaiseChanged() => Changed?.Invoke();
    }
}