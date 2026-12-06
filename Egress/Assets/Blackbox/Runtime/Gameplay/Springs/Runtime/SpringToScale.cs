using System.Collections;
using UnityEngine;
using Vector3 = UnityEngine.Vector3;

namespace Blackbox.Runtime.Gameplay.Springs.Runtime {
    /// <summary>
    /// Springs this GameObject's local scale towards a target scale instead of snapping or
    /// linearly interpolating. Also supports being "nudged" with a scale-velocity impulse
    /// (handy for a quick pop/bounce on a UI button press).
    /// </summary>
    /// <example>
    /// <code>
    /// SpringToScale spring = GetComponent&lt;SpringToScale&gt;();
    /// spring.SpringTo(Vector3.one * 1.2f); // grow to 120% size
    /// spring.Nudge(Vector3.one * 5f);      // give it a quick pop
    /// </code>
    /// </example>
    [AddComponentMenu("Blackbox/Springs/Spring To Scale")]
    public class SpringToScale : BaseSpringBehaviour, ISpringTo<Vector3>, INudgeable<Vector3> {
        #region Private Fields

        private SpringVector3 _spring;
        
        #endregion
        
        #region Unity Lifecycle

        private void Awake() {
            InitializeSpring();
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

            if (Mathf.Approximately(_spring.CurrentVelocity.sqrMagnitude, 0f)) {
                StartCoroutine(HandleNudge(amount));
            }
            else {
                _spring.UpdateEndValue(_spring.EndValue, _spring.CurrentVelocity + amount);
            }
        }
        
        #endregion
        
        #region Private API
        
        #region IEnumerators

        private IEnumerator HandleNudge(Vector3 amount) {
            
            _spring.Reset();
            _spring.StartValue = transform.localScale;
            _spring.EndValue = transform.localScale;
            _spring.InitialVelocity = amount;
            
            Vector3 targetScale = transform.localScale;
            transform.localScale = _spring.Evaluate(Time.deltaTime);

            while (!Mathf.Approximately(0, Vector3.SqrMagnitude(targetScale - transform.localScale))) {
                
                transform.localScale = _spring.Evaluate(Time.deltaTime);
                yield return null;
            }
            
            _spring.Reset();
        }

        private IEnumerator DoSpringToTarget(Vector3 targetScale) {
            if (Mathf.Approximately(_spring.CurrentVelocity.sqrMagnitude, 0f)) {
                _spring.Reset();
                _spring.StartValue = transform.localScale;
                _spring.EndValue = targetScale;
            }
            else {
                _spring.UpdateEndValue(targetScale, _spring.CurrentVelocity);
            }

            while (!Mathf.Approximately(Vector3.SqrMagnitude(transform.localScale - targetScale), 0f)) {
                transform.localScale = _spring.Evaluate(Time.deltaTime);
                yield return null;
            }
            
            _spring.Reset();
        }
        
        #endregion

        private void CheckInspectorChanges() {
            _spring.Damping = Damping;
            _spring.Stiffness = Stiffness;
        }

        private void InitializeSpring() {
            _spring = new SpringVector3() {
                StartValue = transform.localScale,
                EndValue = transform.localScale,
                Damping = Damping,
                Stiffness = Stiffness
            };
        }
        #endregion
    }
}