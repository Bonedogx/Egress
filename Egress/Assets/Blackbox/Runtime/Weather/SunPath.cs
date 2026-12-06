using UnityEngine;

namespace Blackbox.Runtime.Weather {
    /// <summary>Pure math for where the sun is. No scene access.</summary>
    public static class SunPath {
        /// <summary>
        /// Position on the sun's circle in degrees: 0 = sunrise, 90 = noon, 180 = sunset, 270 = midnight.
        /// Day and night are each stretched to their real length, so the sun crosses the sky between the
        /// sunrise and sunset hours and spends the rest of the 24 hours below the horizon.
        /// </summary>
        public static float AngleDegrees(float hour, float sunriseHour, float sunsetHour) {
            float dayLength = Mathf.Max(0.01f, sunsetHour - sunriseHour);
            float nightLength = Mathf.Max(0.01f, 24f - dayLength);
            float sinceSunrise = Mathf.Repeat(hour - sunriseHour, 24f);

            return sinceSunrise <= dayLength
                ? sinceSunrise / dayLength * 180f
                : 180f + (sinceSunrise - dayLength) / nightLength * 180f;
        }

        /// <summary>
        /// Unit vector pointing towards the sun. The path rises at +X; <paramref name="tiltDegrees"/> leans
        /// the noon sun towards +Z (positive) or -Z; <paramref name="yawDegrees"/> rotates the whole path
        /// around the vertical axis.
        /// </summary>
        public static Vector3 ToSun(float angleDegrees, float yawDegrees, float tiltDegrees) {
            float r = angleDegrees * Mathf.Deg2Rad;
            var local = new Vector3(Mathf.Cos(r), Mathf.Sin(r), 0f);
            return Quaternion.Euler(0f, yawDegrees, 0f) * Quaternion.Euler(tiltDegrees, 0f, 0f) * local;
        }
    }
}