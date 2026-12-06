using System.Linq;
using SkunkWorks.Core;
using UnityEditor;
using UnityEditor.ShortcutManagement;

namespace SkunkWorks.Shortcuts {
    /// <summary>
    /// Lists any non-SkunkWorks shortcut that uses the same keys as a SkunkWorks one. Unity's shortcut
    /// system doesn't expose contexts, so a hit is a "look at this", not necessarily a real conflict.
    /// </summary>
    internal static class ShortcutAuditor {
        private const string OurPrefix = "SkunkWorks/";

        [MenuItem("Tools/SkunkWorks/Audit Shortcuts")]
        private static void Audit() {
            IShortcutManager manager = ShortcutManager.instance;
            var ids = manager.GetAvailableShortcutIds().ToList();
            var ours = ids.Where(id => id.StartsWith(OurPrefix)).ToList();
            var others = ids.Where(id => !id.StartsWith(OurPrefix)).ToList();
            int overlaps = 0;

            foreach (string ourId in ours) {
                ShortcutBinding ourBinding = manager.GetShortcutBinding(ourId);
                if (!ourBinding.keyCombinationSequence.Any()) continue;

                foreach (string otherId in others) {
                    ShortcutBinding otherBinding = manager.GetShortcutBinding(otherId);
                    if (!ourBinding.keyCombinationSequence.SequenceEqual(otherBinding.keyCombinationSequence)) continue;

                    overlaps++;
                    SkunkLog.Warning($"'{ourId}' shares keys ({ourBinding}) with '{otherId}'. Only a problem if both can be active at once.");
                }
            }

            SkunkLog.Info($"Shortcut audit: {ours.Count} SkunkWorks shortcut(s) checked against {others.Count} others, {overlaps} overlap(s).");
        }
    }
}
