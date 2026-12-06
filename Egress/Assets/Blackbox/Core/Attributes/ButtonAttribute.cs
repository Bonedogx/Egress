using System;

namespace Blackbox.Core.Attributes {
    /// <summary>
    /// Marks a parameterless method to be drawn as a clickable button in the Inspector.
    /// Methods with parameters are skipped with a console warning rather than throwing....
    /// </summary>
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
    public class ButtonAttribute : Attribute {
        #region Public Fields
        public String Label { get; }
        #endregion
        
        #region Constructors
        /// <param name="label">Optional display label. Defaults to a nicified method name when omitted.</param>
        public ButtonAttribute(String label = null) => Label = label;
        #endregion
    }
}