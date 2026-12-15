using System.Collections.Generic;
using Blackbox.Core.Singleton;
using Blackbox.Runtime.Services.Bootstrapper;
using Blackbox.Runtime.Services.Service_Locator;
using UnityEngine;

namespace Blackbox.Runtime.Services.CustomCulling {
    [AddComponentMenu("Blackbox/Services/Culling Manager")]
    public class CullingManager : Singleton<CullingManager>, IGameSystem {
        #region Public Fields

        public Camera cullingCamera;
        public float maxCullingDistance = 100f;
        public LayerMask cullableLayers;
        public List<string> cullableTags = new List<string>();
        public float updateInterval = 0.1f;

        #endregion

        #region Private Fields

        private CullingGroup _group;
        private BoundingSphere[] _spheres = new BoundingSphere[64];
        private List<CullingTarget> _owners = new List<CullingTarget>(64);
        private Dictionary<CullingTarget, int> _map = new Dictionary<CullingTarget, int>(64);
        private int _count;
        private float _tPos;
        private int[] _tmp = new int[256];
        private HashSet<string> _tagSet;
        private bool _isInitialized;

        #endregion

        #region Unity Lifecycle

        new void Awake() {
            base.Awake();

            _tagSet = new HashSet<string>(cullableTags);

            InitializeCullingGroup();
        }

        private void Update() {
            _tPos += Time.deltaTime;

            if (_tPos >= updateInterval) {
                for (int i = 0; i < _count; i++) {
                    var o = _owners[i];
                    if (!o) continue;

                    var s = _spheres[i];

                    s.position = o.transform.position;

                    s.radius = o.BoundarySphereRadius;

                    _spheres[i] = s;
                }

                _tPos = 0f;
            }
        }

        private void OnDisable() {
            DisposeCullingGroup();
        }

        private void OnDestroy() {
            DisposeCullingGroup();
        }

        #endregion

        #region Public API

        public void Register(CullingTarget t) {
            if (!t) return;

            // Ensure the CullingGroup exists before registration.
            if (!InitializeCullingGroup()) return;

            // Prevent duplicate registrations.
            if (_map.ContainsKey(t)) return;

            // Expand storage when necessary.
            if (_count == _spheres.Length) {
                System.Array.Resize(ref _spheres, _count * 2);
                _group.SetBoundingSpheres(_spheres);
            }

            _owners.Add(t);
            _map[t] = _count;
            _spheres[_count] = new BoundingSphere(t.transform.position, t.BoundarySphereRadius);
            _count++;
            _group.SetBoundingSphereCount(_count);
        }

        public void Deregister(CullingTarget t) {
            if (_group == null || !t || !_map.TryGetValue(t, out int i)) return;

            _group.EraseSwapBack(i);
            CullingGroup.EraseSwapBack(i, _spheres, ref _count);
            var last = _owners.Count - 1;
            var moved = _owners[last];
            _owners[i] = moved;
            _owners.RemoveAt(last);
            if (moved) _map[moved] = i;
            _map.Remove(t);
            _group.SetBoundingSphereCount(_count);
        }

        public (int visible, int culled) SnapShot() {
            if (_tmp.Length < _count) _tmp = new int[_count];
            int vis = _group.QueryIndices(true, _tmp, 0);
            return (vis, _count - vis);
        }

        #endregion

        #region Private API

        private void DisposeCullingGroup() {
            if (_group == null)
                return;

            _group.onStateChanged = null;

            _group.Dispose();
            _group = null;
        }

        private bool InitializeCullingGroup() {
            if (_group != null)
                return true;

            if (!cullingCamera)
                cullingCamera = Camera.main;

            if (!cullingCamera) {
                Debug.LogError(
                    "[CullingManager] No culling camera assigned or found."
                );

                return false;
            }

            _group = new CullingGroup();

            _group.onStateChanged = OnStateChanged;
            _group.targetCamera = cullingCamera;

            _group.SetBoundingSpheres(_spheres);
            _group.SetBoundingSphereCount(0);

            _group.SetDistanceReferencePoint(cullingCamera.transform);

            _group.SetBoundingDistances(
                new float[] { maxCullingDistance }
            );

            _isInitialized = true;

            return true;
        }

        private void OnStateChanged(CullingGroupEvent e) {
            var cullingTarget = _owners[e.index];
            if (!cullingTarget) return;

            if (IsCullable(cullingTarget.gameObject)) {
                cullingTarget.ToggleOn();
                return;
            }

            bool inRange = e.currentDistance == 0;
            if (e.isVisible && inRange) {
                cullingTarget.ToggleOn();
            }
            else {
                cullingTarget.ToggleOff();
            }
        }

        private bool IsCullable(GameObject obj) {
            return ((1 << obj.layer) & cullableLayers) != 0 && _tagSet.Contains(obj.tag);
        }

        private bool IsWithInDistance(Vector3 p) {
            return Vector3.Distance(cullingCamera.transform.position, p) <= maxCullingDistance;
        }

        private int GetBandTargets(int band, List<CullingTarget> outList, bool? visible = null) {
            if (_tmp.Length < _count) _tmp = new int[_count];
            int n = visible.HasValue
                ? _group.QueryIndices(visible.Value, band, _tmp, 0)
                : _group.QueryIndices(band, _tmp, 0);
            outList.Clear();
            for (int i = 0; i < n; i++) outList.Add(_owners[_tmp[i]]);
            return n;
        }

        #endregion
        
        #region IGameSystem Implementation
        public void OnRegister(ServiceLocator locator) {
            locator.Register(this);
        }
        #endregion
    }
}