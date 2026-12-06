namespace Blackbox.Core.Attributes {
    /// <summary>
    /// Shows this fields in the Inspector only while ConditionMember evaluates
    /// </summary>
    public class ShowIfAttribute : ConditionalDisplayAttribute {
        #region Constructors
        public ShowIfAttribute(string conditionMember) : base(conditionMember) { }
        
        public ShowIfAttribute(string conditionMember, object compareValue) : base(conditionMember, compareValue) { }
        #endregion
    }
}