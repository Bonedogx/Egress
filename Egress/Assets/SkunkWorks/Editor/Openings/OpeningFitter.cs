using SkunkWorks.Booleans;
using SkunkWorks.Core;
using SkunkWorks.Runtime;
using SkunkWorks.Tools.Brush;
using UnityEditor;
using UnityEngine;

namespace SkunkWorks.Openings {
    /// <summary>
    /// Makes an opening pass exactly through a wall: depth = wall thickness (+ overshoot on both sides), centred in the wall,
    /// and (optionally) limited to cutting just that wall. This is the "clip to tunnel" behaviour - the cutter stops at the wall
    /// instead of punching through whatever is behind it.
    /// </summary>
    internal static class OpeningFitter {
        public static bool Fit(SkunkOpening opening, SkunkBrush wall) {
            if (opening == null || wall == null || opening.Cutter == null) return false;

            SkunkBrush cutterBrush = opening.Cutter.GetComponent<SkunkBrush>();
            if (cutterBrush == null) return false;

            Vector3 forward = opening.transform.forward;
            int axis = BrushPicker.AxisIndex(forward);
            if (Mathf.Abs(forward[axis]) < 0.999f) {
                SkunkLog.Warning($"'{opening.name}' isn't lined up with a world axis, so its depth can't be fitted. Rotate it to face along X, Y or Z first.");
                return false;
            }

            Bounds wallBounds = BrushBounds.World(wall);

            Undo.RecordObjects(new Object[] { opening, opening.transform, opening.Cutter, cutterBrush }, "Fit Opening");

            Vector3 position = opening.transform.position;
            position[axis] = wallBounds.center[axis];
            opening.transform.position = position;

            opening.SetDepth(wallBounds.size[axis] + 2f * opening.Overshoot);

            if (opening.RestrictToWall) cutterBrush.SetTargets(new[] { wall });
            else cutterBrush.SetTargets(new SkunkBrush[0]);

            // Targets and scale changes aren't visible to the rebuilder's bounds check on their own, say so explicitly.
            BrushRebuilder.Invalidate(cutterBrush);
            BrushRebuilder.Invalidate(wall);
            return true;
        }

        /// <summary>For an opening that's already in the scene: finds the solid its cutter sits inside and fits to it.</summary>
        public static bool FitToSurroundingWall(SkunkOpening opening) {
            if (opening == null || opening.Cutter == null) return false;

            SkunkBrush wall = FindWall(opening.Cutter.position);
            if (wall == null) {
                SkunkLog.Info($"'{opening.name}' isn't inside any solid brush, so there's no wall to fit to.");
                return false;
            }

            return Fit(opening, wall);
        }

        private static SkunkBrush FindWall(Vector3 point) {
            SkunkBrush best = null;
            float bestVolume = float.MaxValue;

            foreach (SkunkBrush brush in SkunkBrush.Active) {
                if (brush == null || brush.Operation != BrushOperation.Add || brush.Role != BrushRole.Geometry) continue;

                Bounds bounds = BrushBounds.World(brush);
                bounds.Expand(0.02f);
                if (!bounds.Contains(point)) continue;

                float volume = bounds.size.x * bounds.size.y * bounds.size.z;
                if (volume < bestVolume) {
                    bestVolume = volume;
                    best = brush;
                }
            }

            return best;
        }
    }
}