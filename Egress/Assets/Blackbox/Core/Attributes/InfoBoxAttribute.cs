namespace Blackbox.Core.Attributes {
    
    public enum InfoBoxType { Info, Warning, Error }
    
    /// <summary>
    /// Draws a static help box above this field. Implemented as a DecoratorDrawer, so it stacks
    /// freely alongside TitleAttribute and the field-level Blackbox attributes on the same field.
    /// </summary>
    public class InfoBoxAttribute : UnityEngine.PropertyAttribute {
        #region Properties
        public string Message { get; }
        public InfoBoxType Type { get; }
        #endregion
        
        #region Constructor
        public InfoBoxAttribute(string message, InfoBoxType type = InfoBoxType.Info) {
            Message = message;
            Type = type;
        }
        #endregion
    }
}