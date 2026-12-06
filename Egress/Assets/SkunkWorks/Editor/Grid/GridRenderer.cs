using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace SkunkWorks.Grid {
    /// <summary>Draws the working grid around the Scene view pivot. Call during Repaint only.</summary>
    internal static class GridRenderer {
        private const int HalfCells = 32;
        private const int MajorEvery = 8;

        private static readonly Color MinorColor = new(1f, 1f, 1f, 0.07f);
        private static readonly Color MajorColor = new(0.85f, 0.54f, 0.17f, 0.4f);

        public static void Draw(SceneView sceneView, float cellSize, float planeY = 0f) {
            Vector3 center = GridMath.Snap(sceneView.pivot, cellSize);
            int centerX = Mathf.RoundToInt(center.x / cellSize);
            int centerZ = Mathf.RoundToInt(center.z / cellSize);
            float extent = HalfCells * cellSize;

            Color previousColor = Handles.color;
            CompareFunction previousZTest = Handles.zTest;
            Handles.zTest = CompareFunction.LessEqual;

            for (int i = -HalfCells; i <= HalfCells; i++) {
                int xIndex = centerX + i;
                int zIndex = centerZ + i;

                Handles.color = IsMajor(xIndex) ? MajorColor : MinorColor;
                float x = xIndex * cellSize;
                Handles.DrawLine(new Vector3(x, planeY, center.z - extent), new Vector3(x, planeY, center.z + extent));

                Handles.color = IsMajor(zIndex) ? MajorColor : MinorColor;
                float z = zIndex * cellSize;
                Handles.DrawLine(new Vector3(center.x - extent, planeY, z), new Vector3(center.x + extent, planeY, z));
            }

            Handles.zTest = previousZTest;
            Handles.color = previousColor;
        }

        private static bool IsMajor(int index) => Mathf.Abs(index) % MajorEvery == 0;
    }
}
