using UnityEditor;
using UnityEngine;

namespace Blackbox.Attributes.Editor {
    /// <summary>
    /// Add [Button] attribute to add a button to any method and be able to call it in the inspector. 
    /// </summary>
    [CustomEditor(typeof(MonoBehaviour), true, isFallback = true)]
    [CanEditMultipleObjects]
    public class BlackboxObjectEditor : UnityEditor.Editor {
        #region OnInspectorGUI API
        public override void OnInspectorGUI() {
            DrawDefaultInspector();
            ButtonDrawerUtility.DrawButtons(target);
        }
        #endregion
    }
}