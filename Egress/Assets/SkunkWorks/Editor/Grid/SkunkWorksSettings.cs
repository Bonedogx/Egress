using System;
using SkunkWorks.Openings;
using SkunkWorks.Runtime;
using UnityEditor;
using UnityEngine;

namespace SkunkWorks.Grid {
    /// <summary>
    /// Per-user settings (UserSettings/, so it stays out of version control).
    /// Grid size is stored as a power-of-two exponent, Hammer style: 2^-4 (0.0625) up to 2^6 (64).
    /// </summary>
    [FilePath("UserSettings/SkunkWorksSettings.asset", FilePathAttribute.Location.ProjectFolder)]
    public sealed class SkunkWorksSettings : ScriptableSingleton<SkunkWorksSettings> {
        public const int MinExponent = -4;
        public const int MaxExponent = 6;

        [SerializeField] private int gridExponent;
        [SerializeField] private bool snapEnabled = true;
        [SerializeField] private float planeHeight;
        [SerializeField] private BrushOperation newBrushOperation = BrushOperation.Add;
        [SerializeField] private bool showUncutWhenSelected = true;
        [SerializeField] private BrushRole newBrushRole = BrushRole.Geometry;
        [SerializeField] private bool newBrushCollides = true;
        [SerializeField] private string newEntityType = "";
        [SerializeField] private OpeningPreset openingPreset = OpeningPreset.Door;
        [SerializeField] private GameObject openingPrefab;
        [SerializeField] private bool openingFitDepth = true;

        public static event Action Changed;

        public float GridSize => Mathf.Pow(2f, gridExponent);
        public bool SnapEnabled => snapEnabled;

        /// <summary>World-space Y of the working grid plane that brushes are drawn on.</summary>
        public float PlaneHeight => planeHeight;

        /// <summary>Whether newly drawn Add brushes are visible geometry or invisible collision-only blockers.</summary>
        public BrushRole NewBrushRole => newBrushRole;

        public void SetNewBrushRole(BrushRole role) {
            if (newBrushRole == role) return;
            newBrushRole = role;
            Commit();
        }

        /// <summary>Cycles Geometry, Collision Only, Trigger.</summary>
        public void ToggleNewBrushRole() => SetNewBrushRole(
            (BrushRole)(((int)newBrushRole + 1) % System.Enum.GetValues(typeof(BrushRole)).Length));

        /// <summary>Built-in opening the Opening tool places when no prefab is chosen.</summary>
        public OpeningPreset OpeningPreset => openingPreset;

        public void SetOpeningPreset(OpeningPreset preset) {
            if (openingPreset == preset) return;
            openingPreset = preset;
            Commit();
        }

        /// <summary>Your own opening prefab (root has a SkunkOpening). Overrides the preset when set.</summary>
        public GameObject OpeningPrefab => openingPrefab;

        public void SetOpeningPrefab(GameObject prefab) {
            if (openingPrefab == prefab) return;
            openingPrefab = prefab;
            Commit();
        }

        /// <summary>Whether placed openings are fitted to the wall's thickness.</summary>
        public bool OpeningFitDepth => openingFitDepth;

        public void SetOpeningFitDepth(bool value) {
            if (openingFitDepth == value) return;
            openingFitDepth = value;
            Commit();
        }

        /// <summary>Full type name of the point entity the Entity tool places. Empty means the first available type.</summary>
        public string NewEntityType => newEntityType;

        public void SetNewEntityType(string typeFullName) {
            if (newEntityType == typeFullName) return;
            newEntityType = typeFullName;
            Commit();
        }

        /// <summary>Whether newly drawn geometry brushes get a collider.</summary>
        public bool NewBrushCollides => newBrushCollides;

        public void SetNewBrushCollides(bool value) {
            if (newBrushCollides == value) return;
            newBrushCollides = value;
            Commit();
        }

        /// <summary>While a cut solid is selected, show its raw (uncut) mesh so it can be edited; the cut returns on deselect.</summary>
        public bool ShowUncutWhenSelected => showUncutWhenSelected;

        public void SetShowUncutWhenSelected(bool value) {
            if (showUncutWhenSelected == value) return;
            showUncutWhenSelected = value;
            Commit();
        }

        /// <summary>Whether newly drawn brushes are solids (Add) or cutters (Subtract).</summary>
        public BrushOperation NewBrushOperation => newBrushOperation;

        public void SetNewBrushOperation(BrushOperation operation) {
            if (newBrushOperation == operation) return;
            newBrushOperation = operation;
            Commit();
        }

        public void ToggleNewBrushOperation() => SetNewBrushOperation(
            newBrushOperation == BrushOperation.Add ? BrushOperation.Subtract : BrushOperation.Add);

        public void IncreaseGrid() => SetExponent(gridExponent + 1);
        public void DecreaseGrid() => SetExponent(gridExponent - 1);
        public void ToggleSnap() => SetSnapEnabled(!snapEnabled);

        public void SetSnapEnabled(bool value) {
            if (snapEnabled == value) return;
            snapEnabled = value;
            Commit();
        }

        public void RaisePlane() => SetPlaneHeight(planeHeight + GridSize);
        public void LowerPlane() => SetPlaneHeight(planeHeight - GridSize);
        public void ResetPlane() => SetPlaneHeight(0f);

        public void SetPlaneHeight(float value) {
            value = SnapValue(value);
            if (Mathf.Approximately(value, planeHeight)) return;
            planeHeight = value;
            Commit();
        }

        public Vector3 Snap(Vector3 point) => snapEnabled ? GridMath.Snap(point, GridSize) : point;
        public float SnapValue(float value) => snapEnabled ? GridMath.Snap(value, GridSize) : value;

        private void SetExponent(int exponent) {
            exponent = Mathf.Clamp(exponent, MinExponent, MaxExponent);
            if (exponent == gridExponent) return;
            gridExponent = exponent;
            Commit();
        }

        private void Commit() {
            Save(true);
            Changed?.Invoke();
        }
    }
}