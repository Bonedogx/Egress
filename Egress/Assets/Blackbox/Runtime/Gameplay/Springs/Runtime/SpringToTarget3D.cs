using System.Collections;
using UnityEngine;

namespace Blackbox.Runtime.Gameplay.Springs.Runtime {
    /// <summary>
    /// Springs this GameObject's world position towards a target point instead of snapping or
    /// linearly interpolating. Also supports being "nudged" with a velocity impulse.
    /// </summary>
    /// <example>
    /// <code>
    /// SpringToTarget3D spring = GetComponent&lt;SpringToTarget3D&gt;();
    /// spring.SpringTo(targetPosition);        // move towards this point
    /// spring.Nudge(new Vector3(0, 3f, 0));    // give it a little upward push
    /// </code>
    /// </example>
    [AddComponentMenu("Blackbox/Springs/Spring To Target 3D")]
    public class SpringToTarget3D : BaseSpringBehaviour, ISpringTo<Vector3>, INudgeable<Vector3> {
        #region Fields
        
        private SpringVector3 _spring;
        
        #endregion
        
        #region Unity Lifecycle
        
        private void Awake() {
            _spring = new SpringVector3() {
                StartValue = transform.position,
                EndValue = transform.position,
                Damping = Damping,
                Stiffness = Stiffness
            };
        }
        
        #endregion
        
        #region Interface Implementation
        
        public void SpringTo(Vector3 targetPosition) {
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
        
        #endregion
        
        #region Pirvate API
        private IEnumerator HandleNudge(Vector3 amount) {
            _spring.Reset();
            _spring.StartValue = transform.position;
            _spring.EndValue = transform.position;
            _spring.InitialVelocity = amount;
            Vector3 targetPosition = transform.position;
            transform.position = _spring.Evaluate(Time.deltaTime);

            while (!Mathf.Approximately(
                       0,
                       Vector3.SqrMagnitude(targetPosition - transform.position)
                   )) {
                transform.position = _spring.Evaluate(Time.deltaTime);

                yield return null;
            }

            _spring.Reset();
        }

        private IEnumerator DoSpringToTarget(Vector3 targetPosition) {
            if (Mathf.Approximately(_spring.CurrentVelocity.sqrMagnitude, 0)) {
                _spring.Reset();
                _spring.StartValue = transform.position;
                _spring.EndValue = targetPosition;
            }
            else {
                _spring.UpdateEndValue(targetPosition, _spring.CurrentVelocity);
            }

            while (!Mathf.Approximately(Vector3.SqrMagnitude(transform.position - targetPosition), 0)) {
                transform.position = _spring.Evaluate(Time.deltaTime);

                yield return null;
            }

            _spring.Reset();
        }

        private void CheckInspectorChanges() {
            _spring.Damping = Damping;
            _spring.Stiffness = Stiffness;
        }
        #endregion
    }
}