using System;
using System.Collections.Generic;
using Blackbox.Core.Attributes;
using Blackbox.Core.Logger;
using UnityEngine;

namespace Blackbox.Runtime.Services.Audio.Zones {
    /// <summary>
    /// Moves an emitter (an AudioSource or any object) to the closest point of an area (shape, mesh, or
    /// a set of points) relative to a tracked target, so a river, rain or machinery sounds like it comes
    /// from the whole area instead of one spot. Optional occlusion muffles the emitter behind colliders.
    ///
    /// This component only tracks and measures. Volume/filter changes are applied by
    /// <see cref="AudioSourceOcclusionApplier"/> when the emitter has an AudioSource; for FMOD/Wwise or
    /// anything else, subscribe to <see cref="OnTrackingStateChanged"/> and read <see cref="OcclusionRatio"/>.
    /// </summary>
    [AddComponentMenu("Blackbox/Audio/Audio Zone")]
    public class AudioZone : MonoBehaviour {
        #region Inspector
        [Title("Audio Zone")]
        [LabelText("Area Mode")]
        [Tooltip("Read when the component is enabled. Changing it at runtime needs a disable/enable.")]
        [SerializeField] private ZoneAreaMode areaMode = ZoneAreaMode.Shape;

        [InfoBox("Must be a different GameObject than this zone. In Multi-Emitter mode it is used as a template for the spawned emitters and is hidden while the zone is enabled.")]
        [LabelText("Emitter / Tracker Object")]
        [Required("Assign the object that should follow the target.")]
        [SerializeField] private GameObject tracker;

        [ShowIf(nameof(areaMode), ZoneAreaMode.Shape)]
        [SerializeField] private ShapeZoneSettings shape = new ShapeZoneSettings();

        [ShowIf(nameof(areaMode), ZoneAreaMode.Mesh)]
        [SerializeField] private MeshZoneSettings mesh = new MeshZoneSettings();

        [ShowIf(nameof(areaMode), ZoneAreaMode.MultiEmitter)]
        [SerializeField] private MultiEmitterZoneSettings multiEmitter = new MultiEmitterZoneSettings();

        [Title("Target")]
        [SerializeField] private bool shouldTrack = true;
        [SerializeField] private ZoneTrackingMode trackingMode = ZoneTrackingMode.Tag;

        [ShowIf(nameof(trackingMode), ZoneTrackingMode.Tag)]
        [SerializeField] private string trackingTag = "Player";

        [ShowIf(nameof(trackingMode), ZoneTrackingMode.Object)]
        [SerializeField] private Transform targetObject;

        [Title("Trigger")]
        [Tooltip("Distance at which tracking starts. 0 = use the emitter AudioSource's Max Distance.")]
        [SerializeField, Min(0f)] private float triggerDistance;

        [Title("Dual Audio")]
        [Tooltip("Shape and Mesh modes. Plays the area from two emitters, one on each side of the listener, so it is heard in stereo. A copy of the emitter object is created at runtime (the original is the left emitter).")]
        [SerializeField] private bool dualAudio;

        [Title("Occlusion")]
        [SerializeField] private ZoneOcclusionSettings occlusion = new ZoneOcclusionSettings();

        [Title("Debug")]
        [SerializeField] private bool drawDebug;
        #endregion

        #region Private Fields
        private const float SearchInterval = 0.5f;

        private readonly ShapeZoneArea shapeArea = new ShapeZoneArea();
        private readonly MeshZoneArea meshArea = new MeshZoneArea();
        private readonly List<Vector3> worldBuffer = new List<Vector3>();

        private IZoneArea area;
        private ZoneVoice voice;
        private MultiEmitterSet multiSet;
        private DualEmitter dual;
        private ZoneVoice rightVoice;
        private Transform trackerTransform;
        private AudioSource audioSource;
        private Transform target;
        private AudioListener listener;

        private Matrix4x4 lastMatrix;
        private float nextTargetSearchTime;
        private float nextListenerSearchTime;
        private bool shapeDirty = true, meshDirty = true, multiDirty = true;
        private bool initialized, isTracking, templateHidden, warnedBadTag;
        #endregion

        #region Public State
        /// <summary>The object being moved (the template in Multi-Emitter mode).</summary>
        public GameObject Tracker => tracker;

        /// <summary>The AudioSource found on the tracker object, if any.</summary>
        public AudioSource AudioSource => audioSource;

        public bool IsTracking => isTracking;

        /// <summary>The right-hand emitter in Dual Audio mode (null otherwise).</summary>
        public GameObject RightEmitter => dual != null ? dual.Right.Tracker.gameObject : null;

        /// <summary>0 = not occluded, 1 = fully occluded. In Multi-Emitter mode, the highest value of any active emitter.</summary>
        public float OcclusionRatio { get; private set; }

        /// <summary>Distance at which tracking starts: the override, else the AudioSource's Max Distance, else unlimited.</summary>
        public float TriggerDistance => ResolveTriggerDistance(audioSource);

        /// <summary>Raised with true when tracking starts and false when it stops.</summary>
        public event Action<bool> OnTrackingStateChanged;
        #endregion

        #region Unity Lifecycle
        private void OnEnable() {
            Initialize();
        }

        private void OnDisable() {
            if (!initialized) return;

            voice?.Release(occlusion);
            rightVoice?.Release(occlusion);
            multiSet?.Dispose();
            dual?.Dispose();
            multiSet = null;
            dual = null;
            voice = null;
            rightVoice = null;

            if (templateHidden && tracker != null) tracker.SetActive(true);
            templateHidden = false;
            isTracking = false;
            OcclusionRatio = 0f;
            initialized = false;
        }

        // Inspector edits and undo/redo (including Drawing Mode) re-bake the area caches.
        private void OnValidate() {
            shapeDirty = meshDirty = multiDirty = true;
        }

        private void Update() {
            if (!initialized) return;

            if (!shouldTrack || !ResolveTarget()) {
                SetTracking(false);
                return;
            }

            RefreshCaches();

            float limit = TriggerDistance;
            bool inRange = areaMode == ZoneAreaMode.MultiEmitter ? TickMulti(limit)
                : dual != null ? TickDual(limit)
                : TickSingle(limit);

            SetTracking(inRange);
            if (inRange) TickOcclusion(Time.deltaTime);
        }
        #endregion

        #region Public API | Tracking
        /// <summary>Tracks this Transform (switches to Object tracking mode).</summary>
        public void SetTarget(Transform trackingTarget) {
            targetObject = trackingTarget;
            trackingMode = ZoneTrackingMode.Object;
            target = trackingTarget;
        }

        public void SetTrackingMode(ZoneTrackingMode newMode) {
            trackingMode = newMode;
            target = null;
        }

        public void ToggleShouldTrack(bool track) => shouldTrack = track;

        public void SetTrackingTag(string newTag) {
            trackingTag = newTag;
            warnedBadTag = false;
            if (trackingMode == ZoneTrackingMode.Tag) target = null;
        }
        #endregion

        #region Public API | Shape
        public void ToggleClosedLoop(bool closedShape) {
            shape.closed = closedShape;
            shapeDirty = true;
        }

        /// <summary>Adds a point at a world position.</summary>
        public void AddShapePoint(Vector3 location) {
            shape.points.Add(transform.InverseTransformPoint(location));
            shapeDirty = true;
        }

        public void RemoveShapePoint(int pointIndex) {
            if ((uint)pointIndex >= (uint)shape.points.Count) return;
            shape.points.RemoveAt(pointIndex);
            shapeDirty = true;
        }

        public void ClearShapePoints() {
            shape.points.Clear();
            shapeDirty = true;
        }

        /// <summary>Moves a point to a world position.</summary>
        public void SetShapePointLocation(int index, Vector3 location) {
            if ((uint)index >= (uint)shape.points.Count) return;
            shape.points[index] = transform.InverseTransformPoint(location);
            shapeDirty = true;
        }

        public void PopulateShapePoints(IReadOnlyList<Transform> transforms) {
            foreach (Transform t in transforms) if (t != null) AddShapePoint(t.position);
        }

        public void PopulateShapePoints(IReadOnlyList<Vector3> positions) {
            foreach (Vector3 p in positions) AddShapePoint(p);
        }
        #endregion

        #region Public API | Multi-Emitter
        /// <summary>Adds an emitter point at a world position.</summary>
        public void AddMultiPoint(Vector3 location) {
            multiEmitter.points.Add(transform.InverseTransformPoint(location));
            multiDirty = true;
        }

        public void RemoveMultiPoint(int pointIndex) {
            if ((uint)pointIndex >= (uint)multiEmitter.points.Count) return;
            multiEmitter.points.RemoveAt(pointIndex);
            multiDirty = true;
        }

        public void ClearMultiPoints() {
            multiEmitter.points.Clear();
            multiDirty = true;
        }

        public void SetMultiPointLocation(int index, Vector3 location) {
            if ((uint)index >= (uint)multiEmitter.points.Count) return;
            multiEmitter.points[index] = transform.InverseTransformPoint(location);
            multiDirty = true;
        }

        public void PopulateMultiPoints(IReadOnlyList<Transform> transforms) {
            foreach (Transform t in transforms) if (t != null) AddMultiPoint(t.position);
        }

        public void PopulateMultiPoints(IReadOnlyList<Vector3> positions) {
            foreach (Vector3 p in positions) AddMultiPoint(p);
        }
        #endregion

        #region Public API | Mesh
        public void AddMeshTarget(MeshFilter filter) {
            if (filter == null || mesh.filters.Contains(filter)) return;
            mesh.filters.Add(filter);
            meshDirty = true;
        }

        public void ClearMeshTargets() {
            mesh.filters.Clear();
            meshDirty = true;
        }

        /// <summary>Re-bakes mesh vertices. Call after moving the mesh objects (they are treated as static).</summary>
        public void RebuildMesh() => meshDirty = true;
        #endregion

        #region Private API | Setup
        private void Initialize() {
            if (tracker == null) {
                CustomLogger.LogError(true, $"AudioZone on '{name}' has no Emitter / Tracker Object assigned.");
                return;
            }

            if (tracker == gameObject) {
                CustomLogger.LogError(true, $"AudioZone on '{name}': the Emitter / Tracker Object must be a different GameObject than the zone.");
                return;
            }

            trackerTransform = tracker.transform;
            tracker.TryGetComponent(out audioSource);

            switch (areaMode) {
                case ZoneAreaMode.Shape:
                    area = shapeArea;
                    break;
                case ZoneAreaMode.Mesh:
                    area = meshArea;
                    break;
                case ZoneAreaMode.MultiEmitter:
                    if (audioSource == null) {
                        CustomLogger.LogError(true, $"AudioZone on '{name}': Multi-Emitter mode needs an AudioSource on the tracker object to use as a template.");
                        return;
                    }

                    templateHidden = tracker.activeSelf;
                    tracker.SetActive(false);
                    multiSet = new MultiEmitterSet(audioSource, transform, occlusion);
                    break;
            }

            if (areaMode != ZoneAreaMode.MultiEmitter) {
                if (dualAudio && area is ISidedZoneArea) {
                    dual = new DualEmitter(tracker);
                    voice = dual.Left;
                    rightVoice = dual.Right;
                } else {
                    voice = new ZoneVoice(trackerTransform, audioSource);
                }
            }

            lastMatrix = transform.localToWorldMatrix;
            shapeDirty = meshDirty = multiDirty = true;
            initialized = true;
        }

        private void RefreshCaches() {
            Matrix4x4 matrix = transform.localToWorldMatrix;
            if (matrix != lastMatrix) {
                lastMatrix = matrix;
                shapeDirty = multiDirty = true;
            }

            switch (areaMode) {
                case ZoneAreaMode.Shape when shapeDirty:
                    ToWorld(shape.points);
                    shapeArea.SetPoints(worldBuffer, shape.closed);
                    shapeDirty = false;
                    break;
                case ZoneAreaMode.Mesh when meshDirty:
                    meshArea.Rebuild(mesh.filters);
                    meshDirty = false;
                    break;
                case ZoneAreaMode.MultiEmitter when multiDirty:
                    ToWorld(multiEmitter.points);
                    multiSet.SetPoints(worldBuffer);
                    multiDirty = false;
                    break;
            }
        }

        private void ToWorld(List<Vector3> localPoints) {
            worldBuffer.Clear();
            for (int i = 0; i < localPoints.Count; i++) worldBuffer.Add(transform.TransformPoint(localPoints[i]));
        }
        #endregion

        #region Private API | Tick
        private bool TickSingle(float limit) {
            if (!area.TryGetClosest(target.position, limit, out Vector3 point, out float signedDistance)) return false;

            bool flip = areaMode == ZoneAreaMode.Shape && shape.closed && shape.flipTrigger && !float.IsInfinity(limit);
            if (flip && signedDistance > -limit) return false;

            if (areaMode == ZoneAreaMode.Mesh) point += mesh.audioOffset;
            trackerTransform.position = point;
            return true;
        }

        private bool TickMulti(float limit) => multiSet.Tick(target.position, limit) > 0;

        private bool TickDual(float limit) {
            var sided = (ISidedZoneArea)area;
            Vector3 position = target.position;
            Vector3 axis = SideAxis();

            bool hasLeft = sided.TryGetClosestOnSide(position, limit, axis, -1, out Vector3 leftPoint, out float leftDistance);
            bool hasRight = sided.TryGetClosestOnSide(position, limit, axis, 1, out Vector3 rightPoint, out float rightDistance);
            if (!hasLeft && !hasRight) return false;

            bool flip = areaMode == ZoneAreaMode.Shape && shape.closed && shape.flipTrigger && !float.IsInfinity(limit);
            float nearest = Mathf.Min(hasLeft ? leftDistance : float.PositiveInfinity, hasRight ? rightDistance : float.PositiveInfinity);
            if (flip && nearest > -limit) return false;

            Vector3 offset = areaMode == ZoneAreaMode.Mesh ? mesh.audioOffset : Vector3.zero;
            PlaceVoice(voice, hasLeft, leftPoint + offset);
            PlaceVoice(rightVoice, hasRight, rightPoint + offset);
            return true;
        }

        private static void PlaceVoice(ZoneVoice target, bool hasPoint, Vector3 point) {
            if (hasPoint) target.Tracker.position = point;
            target.SetMuted(!hasPoint);
        }

        // The listener's right vector decides which emitter is "left" and which is "right".
        private Vector3 SideAxis() {
            ResolveListener();
            Transform reference = listener != null ? listener.transform : target;
            return reference.right;
        }

        private void TickOcclusion(float deltaTime) {
            if (!occlusion.enabled) {
                OcclusionRatio = 0f;
                return;
            }

            Vector3 listenerPosition = ListenerPosition();

            if (areaMode == ZoneAreaMode.MultiEmitter) {
                float highest = 0f;
                IReadOnlyList<ZoneVoice> voices = multiSet.Voices;
                for (int i = 0; i < voices.Count; i++) {
                    voices[i].UpdateOcclusion(listenerPosition, occlusion, deltaTime, drawDebug);
                    highest = Mathf.Max(highest, voices[i].OcclusionRatio);
                }

                OcclusionRatio = highest;
                return;
            }

            voice.UpdateOcclusion(listenerPosition, occlusion, deltaTime, drawDebug);
            float ratio = voice.OcclusionRatio;
            if (rightVoice != null) {
                rightVoice.UpdateOcclusion(listenerPosition, occlusion, deltaTime, drawDebug);
                ratio = Mathf.Max(ratio, rightVoice.OcclusionRatio);
            }

            OcclusionRatio = ratio;
        }

        private void SetTracking(bool value) {
            if (isTracking == value) return;

            isTracking = value;
            if (!value) {
                multiSet?.ReleaseAll();
                voice?.Release(occlusion);
                rightVoice?.Release(occlusion);
                OcclusionRatio = 0f;
            }

            OnTrackingStateChanged?.Invoke(value);
        }
        #endregion

        #region Private API | Target
        private bool ResolveTarget() {
            if (trackingMode == ZoneTrackingMode.Object) {
                target = targetObject;
                return target != null;
            }

            if (target != null) return true;
            if (Time.unscaledTime < nextTargetSearchTime) return false;

            nextTargetSearchTime = Time.unscaledTime + SearchInterval;
            try {
                GameObject found = GameObject.FindGameObjectWithTag(trackingTag);
                target = found != null ? found.transform : null;
            } catch (UnityException) {
                if (!warnedBadTag) {
                    warnedBadTag = true;
                    CustomLogger.LogWarning(true, $"AudioZone on '{name}': tag '{trackingTag}' is not defined.");
                }
            }

            return target != null;
        }

        private void ResolveListener() {
            if (listener != null || Time.unscaledTime < nextListenerSearchTime) return;

            nextListenerSearchTime = Time.unscaledTime + SearchInterval;
            listener = FindAnyObjectByType<AudioListener>();
        }

        private Vector3 ListenerPosition() {
            ResolveListener();
            return listener != null ? listener.transform.position : target.position;
        }

        private float ResolveTriggerDistance(AudioSource source) {
            if (triggerDistance > 0f) return triggerDistance;
            return source != null ? source.maxDistance : float.PositiveInfinity;
        }
        #endregion

        #region Gizmos
        private void OnDrawGizmos() {
            if (!drawDebug || !Application.isPlaying || trackerTransform == null) return;

            Gizmos.color = isTracking ? Color.green : Color.gray;
            Gizmos.DrawWireSphere(trackerTransform.position, 0.3f);
        }

        private void OnDrawGizmosSelected() {
            Gizmos.color = new Color(0.4f, 0.85f, 1f, 1f);

            if (areaMode == ZoneAreaMode.Shape) {
                List<Vector3> pts = shape.points;
                for (int i = 0; i < pts.Count; i++) {
                    Vector3 a = transform.TransformPoint(pts[i]);
                    Gizmos.DrawSphere(a, 0.12f);
                    bool hasNext = i < pts.Count - 1 || (shape.closed && pts.Count >= 3);
                    if (hasNext) Gizmos.DrawLine(a, transform.TransformPoint(pts[(i + 1) % pts.Count]));
                }
            } else if (areaMode == ZoneAreaMode.MultiEmitter) {
                AudioSource source = tracker != null ? tracker.GetComponent<AudioSource>() : null;
                float radius = ResolveTriggerDistance(source);
                foreach (Vector3 p in multiEmitter.points) {
                    Vector3 world = transform.TransformPoint(p);
                    Gizmos.DrawSphere(world, 0.12f);
                    if (!float.IsInfinity(radius)) Gizmos.DrawWireSphere(world, radius);
                }
            } else {
                foreach (MeshFilter filter in mesh.filters) {
                    if (filter != null && filter.TryGetComponent(out Renderer r)) Gizmos.DrawWireCube(r.bounds.center, r.bounds.size);
                }
            }
        }
        #endregion
    }
}