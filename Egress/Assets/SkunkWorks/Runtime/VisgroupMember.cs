using System.Collections.Generic;
using UnityEngine;

namespace SkunkWorks.Runtime {
    /// <summary>
    /// Records which visgroups an object belongs to. A group exists while it has at least one member. Visibility itself
    /// is Unity's Scene View hiding (editor only), so hidden objects still cut, collide and appear in the game.
    /// </summary>
    [DisallowMultipleComponent, AddComponentMenu("")]
    public sealed class VisgroupMember : MonoBehaviour {
        [SerializeField] private List<string> groups = new();

        public IReadOnlyList<string> Groups => groups;

        public bool Add(string group) {
            if (groups.Contains(group)) return false;
            groups.Add(group);
            return true;
        }

        public bool Remove(string group) => groups.Remove(group);
    }
}