using UnityEngine;

namespace Blackbox.Runtime.AI.EQS {
    public struct QueryPoint {
        public Vector3 Position;
        public Vector3 Normal;
        public float Score;
        public bool Valid;

        public QueryPoint(Vector3 position, Vector3 normal = default) {
            Position = position;
            Normal = normal;
            Score = 1f;
            Valid = true;
        }
    }
}
