using UnityEngine;

namespace Blackbox.Runtime.Movement.MantleSystem {
    public class MantlePath {
        private readonly MantleSettings settings;

        private Vector3 startPosition;
        private Vector3 destination;

        public float Duration => settings.duration;

        public MantlePath(MantleSettings settings) {
            this.settings = settings;
        }

        public void Begin(
            Vector3 startPosition,
            Vector3 destination) {
            this.startPosition = startPosition;
            this.destination = destination;
        }

        public Vector3 Evaluate(float normalizedTime) {
            float time = Mathf.Clamp01(normalizedTime);

            // Smooth interpolation.
            float easedT = Mathf.SmoothStep(0f, 1f, time);

            Vector3 position = Vector3.Lerp(
                startPosition,
                destination,
                easedT
            );

            // Add vertical arc.
            float arc = Mathf.Sin(time * Mathf.PI) * settings.arcHeight;

            position += Vector3.up * arc;

            return position;
        }

        public Vector3 EvaluateTime(float elapsedTime) {
            float normalizedTime = elapsedTime /
                                   Mathf.Max(0.01f, Duration);

            return Evaluate(normalizedTime);
        }

        public bool IsComplete(float elapsedTime) {
            return elapsedTime >= Duration;
        }
    }
}