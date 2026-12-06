using System.Globalization;
using UnityEngine;

namespace SkunkWorks.Grid {
    /// <summary>Pure grid math. No editor state, no UI.</summary>
    public static class GridMath {
        public static float Snap(float value, float cellSize) => Mathf.Round(value / cellSize) * cellSize;

        public static Vector3 Snap(Vector3 point, float cellSize) =>
            new(Snap(point.x, cellSize), Snap(point.y, cellSize), Snap(point.z, cellSize));

        public static string Format(float cellSize) => cellSize.ToString("0.####", CultureInfo.InvariantCulture);
    }
}
