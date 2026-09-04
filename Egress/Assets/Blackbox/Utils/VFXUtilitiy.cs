using UnityEngine;

namespace Blackbox.Utils {
    public static class VFXUtilitiy {
        public static GameObject Spawn(GameObject prefab, Vector3 position, float lifeTime = 2f) {
            if (prefab == null) {
                return null;
            }
            
            var vfx = Object.Instantiate(prefab, position, Quaternion.identity);
            Object.Destroy(vfx, lifeTime);
            return vfx;
        }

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