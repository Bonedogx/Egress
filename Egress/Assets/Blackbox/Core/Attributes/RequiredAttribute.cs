namespace Blackbox.Core.Attributes {
    /// <summary>
    /// Flags an object-reference, exposed-reference, or string field as required. Draws a warning
    /// HelpBox beneath the field while it's left null/empty. Editor-time validation only - does not
    /// block Play mode or builds. Composed by BlackboxFieldDrawer alongside ReadOnly/ShowIf/HideIf/
    /// LabelText on the same field.
    /// </summary>
    public class RequiredAttribute : UnityEngine.PropertyAttribute {
        #region Public Properties
        public string Message { get; }
        public RequiredAttribute(string message = null) => Message = message;
        #endregion
    }
}