namespace Blackbox.Core.Attributes {
    /// <summary>
    /// Draws a bold title (and optional subtitle) with an underline above this field. Implemented
    /// as a DecoratorDrawer, so - unlike ReadOnly/ShowIf/HideIf/LabelText/Required - it stacks
    /// freely with those since it never competes for Unity's single-PropertyDrawer-per-field slot.
    /// </summary>
    public class TitleAttribute : UnityEngine.PropertyAttribute {
        #region Public Properties
        public string Title { get; }
        public string Subtitle { get; }
        #endregion
        
        #region Constructor
        public TitleAttribute(string title, string subtitle = null) {
            Title = title;
            Subtitle = subtitle;
        }
        #endregion
    }
}