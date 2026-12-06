namespace Blackbox.Core.Attributes {
    public class ConditionalDisplayAttribute : UnityEngine.PropertyAttribute {
        #region Properties
        public string ConditionMember { get; }
        public object CompareValue { get; }
        public bool HasCompareValue { get; }
        #endregion
        
        #region Constructors
        protected ConditionalDisplayAttribute(string conditionMember) => ConditionMember = conditionMember;
        
        protected ConditionalDisplayAttribute(string conditionMember, object compareValue) {
            ConditionMember = conditionMember;
            CompareValue = compareValue;
            HasCompareValue = true;
        }
        #endregion
    }
}