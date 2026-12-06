namespace Blackbox.Core.Attributes {
    /// <summary>
    /// Overrides this field's displayed Inspector label without renaming the underlying field.
    /// Composed by BlackboxFieldDrawer alongside ReadOnly/ShowIf/HideIf/Required on the same field.
    /// </summary>
    public class LabelTextAttribute : UnityEngine.PropertyAttribute {
        #region Public Properties
        public string Label { get; }
        public LabelTextAttribute(string label) => Label = label;
        #endregion
    }
}