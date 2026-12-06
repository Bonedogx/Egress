namespace Blackbox.Core.Attributes {
    /// <summary>
    /// Hides this field in the Inspector while ConditionMember evaluates truthy
    /// (or equals compareValue, if provided). Inverse of ShowIfAttribute.
    /// </summary>

    public class HideIfAttribute : ConditionalDisplayAttribute {
        #region Constructors
        public HideIfAttribute(string conditionMember) : base(conditionMember) { }
        public HideIfAttribute(string conditionMember, object compareValue) : base(conditionMember, compareValue) { }
        #endregion
    }
}