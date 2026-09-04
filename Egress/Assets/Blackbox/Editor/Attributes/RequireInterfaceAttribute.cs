using System;
using Blackbox.Logger;
using UnityEngine;

namespace Blackbox.Editor.Attributes {
    [AttributeUsage(AttributeTargets.Field)]
    public class RequireInterfaceAttribute : PropertyAttribute{
        public readonly Type InterfaceType;

        public RequireInterfaceAttribute(Type interfaceType) {
            CustomLogger.Assert(interfaceType.IsInterface, true,$"[{interfaceType}] is not an interface type");
            InterfaceType = interfaceType;
        }
    }
}