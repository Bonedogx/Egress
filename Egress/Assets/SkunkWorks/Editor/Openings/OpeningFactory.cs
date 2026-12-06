using SkunkWorks.Booleans;
using SkunkWorks.Grid;
using SkunkWorks.Runtime;
using SkunkWorks.Tools.Brush;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.ProBuilder;

namespace SkunkWorks.Openings {
    public enum OpeningPreset {
        Door,
        Window
    }

    /// <summary>Builds the built-in door/window openings (a root plus a cutter brush) and the menu commands that make a blank one to turn into your own prefab.</summary>
    internal static class OpeningFactory {
        public static void GetPreset(OpeningPreset preset, out string name, out Vector3 size, out SkunkOpening.PivotMode pivot) {
            if (preset == OpeningPreset.Door) {
                name = "Door Opening";
                size = new Vector3(1f, 2.1f, 0.3f);
                pivot = SkunkOpening.PivotMode.BottomCenter;
            }
            else {
                name = "Window Opening";
                size = new Vector3(1.2f, 1.2f, 0.3f);
                pivot = SkunkOpening.PivotMode.Center;
            }
        }

        public static GameObject Create(OpeningPreset preset) {
            GetPreset(preset, out string name, out Vector3 size, out SkunkOpening.PivotMode pivot);

            var root = new GameObject(name);
            SkunkOpening opening = root.AddComponent<SkunkOpening>();

            // The cutter is a unit cube; the SkunkOpening scales it to the opening size.
            ProBuilderMesh mesh = new BoxBrushFactory().Create(new Bounds(Vector3.zero, Vector3.one));
            GameObject cutter = mesh.gameObject;
            cutter.name = "Cutter";
            cutter.transform.SetParent(root.transform, false);

            SkunkBrush brush = cutter.AddComponent<SkunkBrush>();
            brush.Operation = BrushOperation.Subtract;
            BrushMaterials.Apply(brush);

            opening.Configure(size, pivot, cutter.transform);
            return root;
        }

        [MenuItem("Tools/SkunkWorks/Create Opening Base/Door")]
        private static void CreateDoorBase() => CreateBase(OpeningPreset.Door);

        [MenuItem("Tools/SkunkWorks/Create Opening Base/Window")]
        private static void CreateWindowBase() => CreateBase(OpeningPreset.Window);

        /// <summary>Makes a blank opening at the Scene view pivot. Add your frame/door art as children, then drag it into the Project window to make a prefab.</summary>
        private static void CreateBase(OpeningPreset preset) {
            GameObject root = Create(preset);

            SceneView view = SceneView.lastActiveSceneView;
            Vector3 position = view != null ? SkunkWorksSettings.instance.Snap(view.pivot) : Vector3.zero;
            root.transform.position = position;

            StageUtility.PlaceGameObjectInCurrentStage(root);
            Undo.RegisterCreatedObjectUndo(root, $"Create {root.name}");
            Selection.activeGameObject = root;
        }
    }
}