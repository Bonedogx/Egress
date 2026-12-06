using Blackbox.Editor.Inspector.Attributes;
using Blackbox.Runtime.Services.Audio.Zones;
using UnityEditor;
using UnityEngine;

namespace Blackbox.Editor.Audio.Zones {
    /// <summary>
    /// Inspector for AudioZone: the normal Blackbox inspector plus Drawing Mode, which lets you lay out
    /// Shape or Multi-Emitter points directly in the Scene view.
    /// </summary>
    [CustomEditor(typeof(AudioZone))]
    public class AudioZoneEditor : UnityEditor.Editor {
        // Serialized field paths on AudioZone. Keep in sync if those fields are renamed.
        private const string AreaModePath = "areaMode";
        private const string TrackerPath = "tracker";
        private const string ShapePointsPath = "shape.points";
        private const string ShapeClosedPath = "shape.closed";
        private const string MultiPointsPath = "multiEmitter.points";

        private SerializedProperty areaMode;
        private SerializedProperty tracker;
        private SerializedProperty shapeClosed;
        private AudioZonePointList shapePoints;
        private AudioZonePointList multiPoints;
        private readonly AudioZoneDrawTool tool = new();
        private bool drawing;

        #region Unity Lifecycle
        private void OnEnable() {
            var zone = (AudioZone)target;
            areaMode = serializedObject.FindProperty(AreaModePath);
            tracker = serializedObject.FindProperty(TrackerPath);
            shapeClosed = serializedObject.FindProperty(ShapeClosedPath);
            shapePoints = new AudioZonePointList(serializedObject.FindProperty(ShapePointsPath), zone.transform);
            multiPoints = new AudioZonePointList(serializedObject.FindProperty(MultiPointsPath), zone.transform);
            tool.PointsChanged += Repaint;
        }

        private void OnDisable() {
            tool.PointsChanged -= Repaint;
            if (!drawing) return;

            drawing = false;
            Tools.hidden = false;
            SceneView.RepaintAll();
        }

        private void OnSceneGUI() {
            if (!drawing) return;

            serializedObject.Update();
            var mode = (ZoneAreaMode)areaMode.enumValueIndex;
            if (mode == ZoneAreaMode.Mesh) {
                SetDrawing(false);
                return;
            }

            bool isShape = mode == ZoneAreaMode.Shape;
            var trackerObject = tracker.objectReferenceValue as GameObject;
            bool exit = tool.OnSceneGUI(
                SceneView.currentDrawingSceneView, serializedObject,
                isShape ? shapePoints : multiPoints,
                connected: isShape, closed: isShape && shapeClosed.boolValue,
                ((AudioZone)target).transform, trackerObject != null ? trackerObject.transform : null);

            if (exit) SetDrawing(false);
        }
        #endregion

        #region Inspector
        public override void OnInspectorGUI() {
            DrawDefaultInspector();
            ButtonDrawerUtility.DrawButtons(target);

            EditorGUILayout.Space();
            DrawDrawingSection();
        }

        private void DrawDrawingSection() {
            serializedObject.Update();
            var mode = (ZoneAreaMode)areaMode.enumValueIndex;

            EditorGUILayout.LabelField("Drawing Mode", EditorStyles.boldLabel);
            if (mode == ZoneAreaMode.Mesh) {
                EditorGUILayout.HelpBox("Drawing Mode places Shape and Multi-Emitter points. In Mesh mode, assign mesh filters instead.", MessageType.Info);
                if (drawing) SetDrawing(false);
                return;
            }

            bool wantDrawing = GUILayout.Toggle(drawing, drawing ? "Drawing Mode: ON  (Esc to exit)" : "Start Drawing Mode",
                "Button", GUILayout.Height(26f));
            if (wantDrawing != drawing) SetDrawing(wantDrawing);
            if (!drawing) return;

            using (new EditorGUI.IndentLevelScope()) {
                AudioZoneDrawSettings.FreehandMode = EditorGUILayout.Toggle("Freehand Mode", AudioZoneDrawSettings.FreehandMode);
                if (AudioZoneDrawSettings.FreehandMode) {
                    AudioZoneDrawSettings.FreehandSpacing = EditorGUILayout.FloatField("Point Spacing", AudioZoneDrawSettings.FreehandSpacing);
                }

                if (mode == ZoneAreaMode.Shape) {
                    EditorGUILayout.PropertyField(shapeClosed, new GUIContent("Closed Shape"));
                    serializedObject.ApplyModifiedProperties();
                }

                AudioZoneDrawSettings.DrawOnMesh = EditorGUILayout.Toggle("Draw On Mesh", AudioZoneDrawSettings.DrawOnMesh);
                AudioZoneDrawSettings.DrawOnCollider = EditorGUILayout.Toggle("Draw On Collider", AudioZoneDrawSettings.DrawOnCollider);
                AudioZoneDrawSettings.HeightOffset = EditorGUILayout.FloatField("Height Offset", AudioZoneDrawSettings.HeightOffset);

                if (GUILayout.Button("Clear Points")) {
                    (mode == ZoneAreaMode.Shape ? shapePoints : multiPoints).Clear();
                    serializedObject.ApplyModifiedProperties();
                    SceneView.RepaintAll();
                }
            }

            EditorGUILayout.HelpBox(
                "Click: add a point (Freehand: hold and drag).\n" +
                "Click a line: insert a point.\n" +
                "Click a point: select it, drag to move.\n" +
                "Delete: remove the selected point.\n" +
                "Colliders take priority over meshes; with neither hit, points go on a flat plane.\n" +
                "Ctrl+Z / Ctrl+Y undo and redo each click, drag or stroke.", MessageType.None);
        }

        private void SetDrawing(bool value) {
            if (drawing == value) return;

            drawing = value;
            Tools.hidden = value;
            tool.Reset();
            SceneView.RepaintAll();
            Repaint();
        }
        #endregion
    }
}