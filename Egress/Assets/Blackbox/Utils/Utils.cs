namespace Blackbox.Utils {
    internal static class Utils {
        public static bool IsAddressablePackagePresent =>
        #if ADDRESSABLE
        true;
        #else
            false;
        #endif
    }
}