using System;
using UnityEditor;
using UnityEngine;

namespace Blackbox.Editor.Inspector.Hierarchy {
    [AttributeUsage(AttributeTargets.Field, AllowMultiple = true)]
    public class RequiredFieldAttribute : PropertyAttribute {
    }
    
    
    public class RequiredFiledDrawer : PropertyDrawer {
        
    }
}