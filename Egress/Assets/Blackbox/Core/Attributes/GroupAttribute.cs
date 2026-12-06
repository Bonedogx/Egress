namespace Blackbox.Core.Attributes {
    /// <summary>
    /// Base for BoxGroupAttribute / FoldoutGroupAttribute. Not applied directly - fields sharing
    /// the same groupName on a type are visually clustered together under one shared header,
    /// rendered at the position of the first field carrying that group name.
    /// </summary>
    public abstract class GroupAttribute : UnityEngine.PropertyAttribute {
        #region Public Properties
        public string GroupName { get; }
        protected GroupAttribute(string groupName) => GroupName = groupName;
        #endregion
    }
}