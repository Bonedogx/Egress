using System.Collections;
using UnityEngine;

namespace Blackbox.Runtime.Gameplay.Springs.Runtime {
    /// <summary>
    /// Springs this GameObject's rotation towards a target angle instead of snapping or
    /// linearly interpolating. Also supports being "nudged" with an angular velocity impulse.
    /// </summary>
    /// <example>
    /// <code>
    /// SpringToRotation spring = GetComponent&lt;SpringToRotation&gt;();
    /// spring.SpringTo(Quaternion.Euler(0, 90, 0)); // rotate to face 90 degrees
    /// spring.Nudge(new Vector3(0, 200, 0));        // give it a little angular kick
    /// </code>
    /// </example>
    [AddComponentMenu("Blackbox/Springs/Spring To Rotation")]
    public class SpringToRotation : BaseSpringBehaviour, ISpringTo<Vector3>, ISpringTo<Quaternion>, INudgeable<Vector3>,
        INudgeable<Quaternion> {
        #region Private Fields

        private SpringVector3 _spring;

        #endregion

        #region Unity Lifecycle

        private void Awake() {
            InitializeSpring();
        }

        #endregion

        #region Interface Implementation

        public void SpringTo(Vector3 targetPosition) => SpringTo(Quaternion.Euler(targetPosition));


        public void SpringTo(Quaternion targetPosition) {
            StopAllCoroutines();

            CheckInspectorChanges();

            StartCoroutine(DoSpringToTarget(targetPosition));
        }

        public void Nudge(Vector3 amount) {
            CheckInspectorChanges();

            if (Mathf.Approximately(_spring.CurrentVelocity.sqrMagnitude, 0)) {
                StartCoroutine(HandleNudge(amount));
            }
            else {
                _spring.UpdateEndValue(_spring.EndValue, _spring.CurrentVelocity + amount);
            }
        }

        public void Nudge(Quaternion amount) {
            Nudge(amount.eulerAngles);
        }

        #endregion

        #region Private API

        #region IEnumerators

        private IEnumerator HandleNudge(Vector3 amount) {
            _spring.Reset();
            _spring.StartValue = transform.rotation.eulerAngles;
            _spring.EndValue = transform.rotation.eulerAngles;
            _spring.InitialVelocity = amount;

            Quaternion targetRotation = transform.rotation;
            transform.rotation = Quaternion.Euler(_spring.Evaluate(Time.deltaTime));

            while (!Mathf.Approximately(0, 1 - Quaternion.Dot(targetRotation, transform.rotation))) {
                transform.rotation = Quaternion.Euler(_spring.Evaluate(Time.deltaTime));

                yield return null;
            }

            _spring.Reset();
        }

        private IEnumerator DoSpringToTarget(Quaternion targetRotation) {
            if (Mathf.Approximately(_spring.CurrentVelocity.sqrMagnitude, 0)) {
                
                _spring.Reset();
                _spring.StartValue = transform.eulerAngles;
                _spring.EndValue = targetRotation.eulerAngles;
                
            }
            else {
                
                _spring.UpdateEndValue(targetRotation.eulerAngles, _spring.CurrentVelocity);
                
            }

            while (!Mathf.Approximately(0, 1 - Quaternion.Dot(transform.rotation, targetRotation))) {
                
                transform.rotation = Quaternion.Euler(_spring.Evaluate(Time.deltaTime));

                yield return null;
                
            }

            _spring.Reset();
        }

        #endregion

        private void InitializeSpring() {
            
            _spring = new SpringVector3 {
                
                StartValue = transform.rotation.eulerAngles,
                EndValue = transform.rotation.eulerAngles,
                Damping = Damping,
                Stiffness = Stiffness
                
            };
        }

        private void CheckInspectorChanges() {
            
            _spring.Damping = Damping;
            _spring.Stiffness = Stiffness;
            
        }

        #endregion
    }
}