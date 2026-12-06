using System;
using System.Collections.Generic;
using UnityEngine;

namespace Blackbox.Runtime.Services.Audio.Zones {
    public enum ZoneAreaMode { Shape, Mesh, MultiEmitter }

    public enum ZoneTrackingMode { Tag, Object }

    // Mode data lives in small serializable classes (not bare lists on AudioZone) so [ShowIf] hides
    // the whole block. Unity applies attributes on a list field to every element, which would leave the
    // list header visible.

    [Serializable]
    public class ShapeZoneSettings {
        [Tooltip("Points in the zone's local space, so the shape moves with the zone.")]
        public List<Vector3> points = new List<Vector3>();
        [Tooltip("Closed: the emitter moves freely inside the filled shape. Open: it follows the path only.")]
        public bool closed;
        [Tooltip("Closed shapes only. Insets the trigger range instead of outsetting it.")]
        public bool flipTrigger;
    }

    [Serializable]
    public class MeshZoneSettings {
        [Tooltip("Meshes whose surface the emitter can move over. Must be Read/Write enabled and are treated as static.")]
        public List<MeshFilter> filters = new List<MeshFilter>();
        [Tooltip("World-space offset added to the emitter. Helps occlusion, since a point exactly on a collider surface is hard to raycast from.")]
        public Vector3 audioOffset;
    }

    [Serializable]
    public class MultiEmitterZoneSettings {
        [Tooltip("Points in the zone's local space. One emitter spawns at each while the target is in range.")]
        public List<Vector3> points = new List<Vector3>();
    }
}