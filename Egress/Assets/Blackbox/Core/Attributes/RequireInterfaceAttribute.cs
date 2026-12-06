using System;
using Blackbox.Core.Logger;
using UnityEngine;

namespace Blackbox.Core.Attributes {
    [AttributeUsage(AttributeTargets.Field)]
    public class RequireInterfaceAttribute : PropertyAttribute{
        public readonly Type InterfaceType;

        public RequireInterfaceAttribute(Type interfaceType) {
            CustomLogger.Assert(interfaceType.IsInterface, true,$"[{interfaceType}] is not an interface type");
            InterfaceType = interfaceType;
        }
    }
}