using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Blackbox.Runtime.Services.Audio.Zones {
    /// <summary>
    /// Two emitters for Dual Audio. The assigned tracker object is the left emitter; a copy of it, made
    /// once at startup, is the right emitter. A side with no geometry in range is muted (AudioSource
    /// only; other object types simply stay where they were).
    /// </summary>
    public sealed class DualEmitter : IDisposable {
        private readonly GameObject clone;

        public ZoneVoice Left { get; }
        public ZoneVoice Right { get; }

        public DualEmitter(GameObject tracker) {
            // Clone while inactive so the copy doesn't start playing at the original's position.
            bool wasActive = tracker.activeSelf;
            tracker.SetActive(false);
            clone = Object.Instantiate(tracker, tracker.transform.parent);
            tracker.SetActive(wasActive);

            clone.name = tracker.name + " (Right)";
            clone.SetActive(wasActive);

            tracker.TryGetComponent(out AudioSource leftSource);
            clone.TryGetComponent(out AudioSource rightSource);
            Left = new ZoneVoice(tracker.transform, leftSource);
            Right = new ZoneVoice(clone.transform, rightSource);
        }

        public void Dispose() {
            Left.SetMuted(false);
            if (clone != null) Object.Destroy(clone);
        }
    }
}