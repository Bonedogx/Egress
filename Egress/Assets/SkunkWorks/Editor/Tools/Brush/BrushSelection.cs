using System.Collections.Generic;
using SkunkWorks.Runtime;
using UnityEditor;
using UnityEngine;

namespace SkunkWorks.Tools.Brush {
    internal static class BrushSelection {
        /// <summary>The selected Add brushes (solids). Clip applies to these.</summary>
        public static List<SkunkBrush> GetSelectedSolids() {
            var solids = new List<SkunkBrush>();
            foreach (GameObject go in Selection.gameObjects) {
                if (go.TryGetComponent(out SkunkBrush brush) && brush.Operation == BrushOperation.Add) solids.Add(brush);
            }

            return solids;
        }
    }
}
