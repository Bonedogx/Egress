using System;
using System.Reflection;

namespace Blackbox.Core.Utils {
    public static class Utils {
        public static bool IsAddressablePackagePresent =>
        #if ADDRESSABLE
        true;
        #else
            false;
        #endif

        public static void CopyValues<T>(T source, T target) {
            Type type = source.GetType();
            foreach (FieldInfo field in type.GetFields()) {
                field.SetValue(target, field.GetValue(source));
            }
        }
    }
}