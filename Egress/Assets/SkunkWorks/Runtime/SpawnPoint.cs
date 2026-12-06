using System.Collections.Generic;
using UnityEngine;

namespace SkunkWorks.Runtime {
    /// <summary>A named spawn location (Hammer's info_player_start). Look one up with SpawnPoint.Find or enumerate SpawnPoint.Spawns.</summary>
    [PointEntity("Spawn Point")]
    public sealed class SpawnPoint : SkunkEntity {
        private static readonly List<SpawnPoint> SpawnList = new();

        public static IReadOnlyList<SpawnPoint> Spawns => SpawnList;

        public static SpawnPoint Find(string targetName) {
            foreach (SpawnPoint spawn in SpawnList) {
                if (spawn != null && spawn.TargetName == targetName) return spawn;
            }

            return null;
        }

        public override Color GizmoColor => new(0.4f, 1f, 0.5f, 1f);

        protected override void OnEnable() {
            base.OnEnable();
            SpawnList.Add(this);
        }

        protected override void OnDisable() {
            base.OnDisable();
            SpawnList.Remove(this);
        }
    }
}