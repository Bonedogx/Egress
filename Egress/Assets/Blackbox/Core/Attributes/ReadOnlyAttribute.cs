using UnityEngine;

namespace Blackbox.Core.Attributes {
    /// <summary>
    /// Marks a serialized field as visible but non-editable in the Inspector.
    /// Purely a display concern - does not affect the fields serialization or its runtime mutability from code.
    /// </summary>
    public class ReadOnlyAttribute : PropertyAttribute{ }
}