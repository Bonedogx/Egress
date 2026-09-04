using UnityEditor;
using UnityEngine;

namespace Blackbox.Attributes.Editor {
    [CustomEditor(typeof(ScriptableObject), true, isFallback = true)]
    [CanEditMultipleObjects]
    public class BlackboxAssetEditor : UnityEditor.Editor {
        #region OnInspectorGUI API
        public override void OnInspectorGUI() {
            DrawDefaultInspector();
            ButtonDrawerUtility.DrawButtons(target);
        }
        #endregion
    }
}