using System;
using Blackbox.Pathfinding.Core;
using Blackbox.Pathfinding.Requests;
using Blackbox.Runtime.Services.Bootstrapper;
using Blackbox.Runtime.Services.Service_Locator;
using UnityEngine;

namespace Blackbox.Pathfinding.Integration {
    /// <summary>
    /// Owns the <see cref="PathRequestManager"/> and drives it once per frame. Runs before default
    /// scripts so results are ready before agents move in the same frame.
    /// </summary>
    /// <remarks>
    /// Registration: put this on a prefab in your GameSystemsConfig (SystemsBootstrapper calls
    /// <see cref="OnRegister"/>), or place it directly in a scene - in that case it registers itself with
    /// <c>ServiceLocator.Global</c> in Start if nothing else did. Set <see cref="RegisterWithServiceLocator"/>
    /// to false to opt out (e.g. tests that wire references directly).
    /// </remarks>
    [DefaultExecutionOrder(-50)]
    [DisallowMultipleComponent]
    public class PathfindingSystem : MonoBehaviour, IGameSystem {
        [Tooltip("Maximum path requests solved per frame.")]
        [SerializeField, Min(1)] private int maxRequestsPerFrame = 8;

        [Tooltip("If no ServiceLocator registration happened by Start, register this system automatically.")]
        [SerializeField] private bool registerWithServiceLocator = true;

        /// <summary>The request queue and solver. Seekers submit through this.</summary>
        public PathRequestManager Manager { get; } = new PathRequestManager();

        /// <summary>The graph requests are currently solved against (null until a graph is assigned).</summary>
        public ISpatialGraph Graph => Manager.Graph;

        public int MaxRequestsPerFrame {
            get => maxRequestsPerFrame;
            set => maxRequestsPerFrame = Mathf.Max(1, value);
        }

        public bool RegisterWithServiceLocator {
            get => registerWithServiceLocator;
            set => registerWithServiceLocator = value;
        }

        /// <summary>Increases every time <see cref="SetGraph"/> is called (a rescan replaces the graph). Agents compare it to detect changes.</summary>
        public int GraphVersion { get; private set; }

        /// <summary>Raised after the graph is replaced.</summary>
        public event Action GraphChanged;

        /// <summary>Assigns the graph used for all subsequent request solving.</summary>
        public void SetGraph(ISpatialGraph graph) {
            Manager.Graph = graph;
            GraphVersion++;
            GraphChanged?.Invoke();
        }

        /// <summary>Called by SystemsBootstrapper right after the prefab is instantiated.</summary>
        public void OnRegister(ServiceLocator locator) => locator.Register(this);

        private void Start() {
            if (!registerWithServiceLocator) return;
            if (!ServiceLocator.Global.TryGet(out PathfindingSystem _)) ServiceLocator.Global.Register(this);
        }

        private void Update() => Manager.Process(maxRequestsPerFrame);
    }
}