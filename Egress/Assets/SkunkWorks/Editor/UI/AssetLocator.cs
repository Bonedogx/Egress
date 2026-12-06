using System.IO;
using UnityEditor;

namespace SkunkWorks.UI {
    /// <summary>Finds a package asset by name so UI works whether the package sits in Assets/ or Packages/.</summary>
    internal static class AssetLocator {
        public static T Load<T>(string assetName) where T : UnityEngine.Object {
            foreach (string guid in AssetDatabase.FindAssets($"{assetName} t:{typeof(T).Name}")) {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileNameWithoutExtension(path) == assetName) {
                    return AssetDatabase.LoadAssetAtPath<T>(path);
                }
            }

            return null;
        }
    }
}
