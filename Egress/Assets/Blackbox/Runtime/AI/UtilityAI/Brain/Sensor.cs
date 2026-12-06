using System;
using System.Collections.Generic;
using Blackbox.Core.Attributes;
using UnityEngine;

namespace Blackbox.Runtime.AI.UtilityAI.Brain {
    [RequireComponent(typeof(SphereCollider))]
    public class Sensor : MonoBehaviour {
        #region Inspector Fields
        [Title("Sensor Settings")]
        public float detectionRadius = 10f;
        public List<string> targetTags = new();
        #endregion
        
        #region Private Fields
        private readonly List<Transform> detectedObjects = new(10);
        private SphereCollider sphereCollider;
        #endregion
        
        #region Unity Lifecycle
        private void Start() {
            sphereCollider = GetComponent<SphereCollider>();
            sphereCollider.isTrigger = true;
            sphereCollider.radius = detectionRadius;
            
            Collider[] colliders = Physics.OverlapSphere(transform.position, detectionRadius);
            foreach (var c in colliders) {
                ProcessTrigger(c, transform => detectedObjects.Add(transform));
            }
        }

        private void OnTriggerEnter(Collider other) {
            ProcessTrigger(other, transform => detectedObjects.Add(transform));
        }

        private void OnTriggerExit(Collider other) {
            ProcessTrigger(other, transform => detectedObjects.Remove(transform));
        }
        #endregion
        
        #region Private API
        private void ProcessTrigger(Collider other, Action<Transform> action) {
            if (other.CompareTag("Untagged")) return;

            foreach (string t in targetTags) {
                if (other.CompareTag(t)) {
                    action(other.transform);
                }
            }
        }
        #endregion
        
        #region Public API
        public Transform GetClosestTarget(string tag) {
            if (detectedObjects.Count == 0) return null;
            
            Transform closestTarget = null;
            float closestDistanceSqr = Mathf.Infinity;
            Vector3 currentPosition = transform.position;

            foreach (Transform potentialTarget in detectedObjects) {
                if (potentialTarget.CompareTag(tag)) {
                    Vector3 directionToTarget = potentialTarget.position - currentPosition;
                    float dSqrToTarget = directionToTarget.sqrMagnitude;
                    if (dSqrToTarget < closestDistanceSqr) {
                        closestDistanceSqr = dSqrToTarget;
                        closestTarget = potentialTarget;
                    }
                }
            }
            return closestTarget;
        }
        #endregion
    }
}