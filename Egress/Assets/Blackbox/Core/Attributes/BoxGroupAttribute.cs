namespace Blackbox.Core.Attributes {
    /// <summary>
    /// Clusters this fields with every other fields sharing the same group name under a static boxed header.
    /// Always expanded - use FoldoutGroupAttribute for a collapsible variant. 
    /// </summary>
    public class BoxGroupAttribute : GroupAttribute {
        public BoxGroupAttribute(string groupName) : base(groupName) { }
    }
}