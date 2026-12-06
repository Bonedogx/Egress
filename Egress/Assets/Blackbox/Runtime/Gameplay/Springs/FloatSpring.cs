using UnityEngine;

namespace Blackbox.Runtime.Gameplay.Springs {
    /// <summary>
    /// A damped spring for a single value. This is the core math used by <see cref="SpringVector2"/>
    /// and <see cref="SpringVector3"/>, which each run one FloatSpring per axis (x, y ,z).>>
    /// </summary>
    /// <example>
    /// <code>
    /// FloatSpring healthBarSpring = new FloatSpring();
    /// healthBarSpring.UpdateEndValue(0.4f); // target 40% fill
    ///
    /// private void Update(){
    ///     fillImage.fillAmount = healthBarSpring.Evaluate(Time.deltaTime);
    /// }
    /// </code>>
    /// </example>>
    public class FloatSpring : BaseSpring<float> {
        /// <summary>
        /// Closed-form solution for the ODE of damped harmonic oscillator.
        /// https://en.wikipedia.org/wiki/Harmonic_oscillator#Damped_harmonic_oscillator
        ///
        /// Proof and derived from http://www.ryanjuckett.com/programming/damped-springs/
        /// </summary>
        protected float SpringTime;

        public override void Reset() {
            SpringTime = 0f;
            CurrentValue = 0f;
            CurrentVelocity = 0f;
            InitialVelocity = 0f;
        }
        
        /// <summary>
        /// Sets a new target value, carrying over the spring's current value/velocity so the motion stays
        /// smooth instead of snapping. 
        /// </summary>
        /// <param name="Value">The new target value to spring towards.</param>
        /// <param name="Velocity">The velocity to continue with (usually the spring's current velocity).</param>
        public override void UpdateEndValue(float Value, float Velocity) {
            StartValue = CurrentValue;
            EndValue = Value;
            InitialVelocity = Velocity;
            SpringTime = 0f;
        }
        
        /// <summary>
        /// Advances the spring simulation by one frame and returns the new value.
        /// </summary>
        /// <param name="deltaTime">Time elapsed since the last call, usually Time.deltaTime</param>
        /// <returns></returns>
        public override float Evaluate(float deltaTime) {
            SpringTime += deltaTime;

            float damping = Damping;
            float mass = Mass;
            float stiffness = Stiffness;
            float v0 = -InitialVelocity;
            float t = SpringTime;

            float zeta = damping / (2 * Mathf.Sqrt(stiffness * mass)); // damping ratio
            float omega0 = Mathf.Sqrt(stiffness / mass); // undamped angular frequency of the oscillator (rad/s)
            float x0 = EndValue - StartValue;

            float omegaZeta = omega0 * zeta;
            float x;
            float v;

            if (zeta < 1) // Under damped
            {
                float omega1 = omega0 * Mathf.Sqrt(1.0f - zeta * zeta); // exponential decay
                float e = Mathf.Exp(-omegaZeta * t);
                float c1 = x0;
                float c2 = (v0 + omegaZeta * x0) / omega1;
                float cos = Mathf.Cos(omega1 * t);
                float sin = Mathf.Sin(omega1 * t);
                x = e * (c1 * cos + c2 * sin);
                v = -e * ((x0 * omegaZeta - c2 * omega1) * cos + (x0 * omega1 + c2 * omegaZeta) * sin);
            }
            else if (zeta > 1) // Over damped
            {
                float omega2 = omega0 * Mathf.Sqrt(zeta * zeta - 1.0f); // frequency of damped oscillation
                float z1 = -omegaZeta - omega2;
                float z2 = -omegaZeta + omega2;
                float e1 = Mathf.Exp(z1 * t);
                float e2 = Mathf.Exp(z2 * t);
                float c1 = (v0 - x0 * z2) / (-2 * omega2);
                float c2 = x0 - c1;
                x = c1 * e1 + c2 * e2;
                v = c1 * z1 * e1 + c2 * z2 * e2;
            }
            else // Critically damped
            {
                float e = Mathf.Exp(-omega0 * t);
                x = e * (x0 + (v0 + omega0 * x0) * t);
                v = e * (v0 * (1 - t * omega0) + t * x0 * (omega0 * omega0));
            }

            CurrentValue = EndValue - x;
            CurrentVelocity = v;

            return CurrentValue;
        }
    }
}