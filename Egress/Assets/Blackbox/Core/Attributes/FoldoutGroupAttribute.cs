namespace Blackbox.Core.Attributes {
    /// <summary>
    /// Clusters this fields with every other field sharing the same group name under a collapsible foldout header.
    /// Expanded state persisters per-object-instance for the editor session. 
    /// </summary>
    public class FoldoutGroupAttribute : GroupAttribute {
        public FoldoutGroupAttribute(string groupName) : base(groupName) { }
    }
}