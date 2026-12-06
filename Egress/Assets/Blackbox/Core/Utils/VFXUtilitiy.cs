using UnityEngine;

namespace Blackbox.Core.Utils {
    public static class VFXUtils {
        /// <summary>
        /// Spawns a vfx prefab at a position. 
        /// </summary>
        /// <param name="prefab">GameObject prefab | VFX Prefab</param>
        /// <param name="position">Position at which the Prefab should spawn.</param>
        /// <param name="lifeTime">The amount of time in which the prefab should exist. Will be destroyed after this lifetime amount. [Default to 2 seconds]</param>
        /// <returns>Returns the instantiated Prefab. </returns>
        public static GameObject Spawn(GameObject prefab, Vector3 position, float lifeTime = 2f) {
            if (prefab == null) {
                return null;
            }
            
            var vfx = Object.Instantiate(prefab, position, Quaternion.identity);
            Object.Destroy(vfx, lifeTime);
            return vfx;
        }
        
        /// <summary>
        /// Spawns a vfx prefab aligned a position
        /// </summary>
        /// <param name="prefab">GameObject prefab | VFX Prefab</param>
        /// <param name="position">Spawn Point position.</param>
        /// <param name="normal">Direction in which prefab should face.</param>
        /// <param name="lifeTime">The amount of time in which the prefab should exist. Will be destroyed after this lifetime amount. [Default to 2 seconds]</param>
        /// <returns>Returns the instantiated Prefab.</returns>
        public static GameObject SpawnAligned(GameObject prefab, Vector3 position, Vector3 normal,
            float lifeTime = 2f) {
            
            if (prefab == null) {
                return null;
            }
            var rotation = Quaternion.LookRotation(normal);
            var vfx = Object.Instantiate(prefab, position, rotation);
            Object.Destroy(vfx, lifeTime);
            return vfx;
        }
        
        /// <summary>
        /// Spawns a vfx prefab that is attached to another transform object.
        /// </summary>
        /// <param name="prefab">GameObject prefab | VFX Prefab.</param>
        /// <param name="parent">Transform parent that prefab should be spawned on.</param>
        /// <param name="localOffset">Offset in which the spawn point should be [defaulted to none]</param>
        /// <param name="lifeTime">The amount of time in which the prefab should exist. Will be destroyed after this lifetime amount. [Default to 2 seconds.]</param>
        /// <returns>Returns the instantiated Prefab.</returns>
        public static GameObject SpawnAttached(GameObject prefab, Transform parent, Vector3 localOffset = default,
            float lifeTime = 2f) {
            if (prefab == null || parent == null) {
                return null;
            }
            
            var vfx = Object.Instantiate(prefab, parent.position + localOffset, Quaternion.identity, parent);
            Object.Destroy(vfx, lifeTime);
            return vfx;
        }
    }
}