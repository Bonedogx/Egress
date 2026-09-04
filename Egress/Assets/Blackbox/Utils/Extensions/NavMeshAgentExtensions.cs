using System.Collections;
using UnityEngine;
using UnityEngine.AI;

namespace Blackbox.Utils.Extensions {
    /// <summary>
    /// Provides utility extension method for the Unity NavMeshAgent component. 
    /// </summary>
    public static class NavMeshAgentExtensions {
        /// <summary>
        /// Instantly calculates and assigns a path to the NavMeshAgent, bypassing the asynchronous delay.
        /// Was Created from a bugs in Unity 6.0 NavMeshAgent, where agents would spin if the next point in path was close to the agent.
        /// </summary>
        /// <param name="agent">The NavMeshAgent calling this method</param>
        /// <param name="targetLocation">The Desired world-space destination</param>
        /// <param name="positionLeniency">How far [In Units] around the target destination to search for a valid NavMesh position if the exact target is unwalkable.</param>
        /// <returns>True if a valid path was successfully found and assigned; Otherwise, False</returns>
        public static bool SetDestinationImmediate(
            this NavMeshAgent agent, Vector3 targetLocation, float positionLeniency = 0) {
            NavMeshPath path = new(); // Allocation container to store path data.

            // Query filter based on apent's settings
            NavMeshQueryFilter queryFilter = new() {
                agentTypeID = agent.agentTypeID,
                areaMask = agent.areaMask
            };

            //Handles Leniency (snapping to the navmesh) 
            if (positionLeniency != 0) {
                if (!NavMesh.SamplePosition(targetLocation, out NavMeshHit hit, positionLeniency, queryFilter)) {
                    return false;
                }

                targetLocation = hit.position;
            }

            //Calculates the path imediately
            bool canSetPath = NavMesh.CalculatePath(
                agent.transform.position,
                targetLocation,
                queryFilter,
                path
            );

            //Assigned path
            if (canSetPath) {
                agent.SetPath(path);
            }

            //Returns weather the operation was successful 
            return canSetPath;
        }

        /// <summary>
        /// Checks if a path to a given position is complete and reachable (no partial or invalid paths)
        /// </summary>
        /// <param name="agent">Navmesh Agent to Check</param>
        /// <param name="targetPosition">Target to check</param>
        /// <returns>Returns true or false if path is valid.</returns>
        public static bool IsPathReachable(this NavMeshAgent agent, Vector3 targetPosition) {
            NavMeshPath path = new NavMeshPath();
            if (agent.CalculatePath(targetPosition, path)) {
                return path.status == NavMeshPathStatus.PathComplete;
            }

            return false;
        }

        /// <summary>
        /// Resumes agent movement cleanly.
        /// </summary>
        /// <param name="agent">Agent to resume</param>
        public static void Resume(this NavMeshAgent agent) => agent.isStopped = false;
        
        
        /// <summary>
        /// Instantly stops the agent and clears its current path.
        /// </summary>
        /// <param name="agent">Agent to stop</param>
        public static void ResetPathAndStop(this NavMeshAgent agent) {
            if (agent.hasPath) {
                agent.ResetPath();
            }

            agent.velocity = Vector3.zero;
            agent.isStopped = true;
        }
        
        /// <summary>
        /// Safely updates destination only if the point is on the navmesh. 
        /// </summary>
        /// <param name="agent">Navmesh Agent</param>
        /// <param name="targetPosition">Target in which to set destination</param>
        /// <param name="maxSampleDistance">distance sample from source position</param>
        /// <returns></returns>
        public static bool TrySetDestination(this NavMeshAgent agent, Vector3 targetPosition, float maxSampleDistance = 1.0f)
        {
            if (NavMesh.SamplePosition(targetPosition, out NavMeshHit hit, maxSampleDistance, agent.areaMask))
            {
                return agent.SetDestination(hit.position);
            }
            return false;
        }

        /// <summary>
        /// Static check if the agent has reached its destination. 
        /// </summary>
        /// <param name="agent">The NavmeshAgent</param>
        /// <returns></returns>
        public static bool HasReachedDestination(this NavMeshAgent agent) {
            if (agent == null) return false;

            if (agent.pathPending) return false;

            if (agent.remainingDistance > agent.stoppingDistance) return false;

            return !agent.hasPath || agent.velocity.sqrMagnitude == 0f;
        }

        /// <summary>
        /// Calculates a destination point that flees directly away from a threat. 
        /// </summary>
        /// <param name="agent">Agent Fleeing</param>
        /// <param name="threatPosition">Position of "Threat"</param>
        /// <param name="fleeDistance">Distance to flee</param>
        /// <param name="fleeDestination">Position where to flee</param>
        /// <returns>Returns A Vector3 or the FleeDestination</returns>
        public static bool TryFleeFrom(this NavMeshAgent agent, Vector3 threatPosition, float fleeDistance,
            out Vector3 fleeDestination) {
            Vector3 runDirection = (agent.transform.position - threatPosition).normalized;
            Vector3 targetPoint = agent.transform.position + runDirection * fleeDistance;

            if (NavMesh.SamplePosition(targetPoint, out NavMeshHit hit, fleeDistance, agent.areaMask)) {
                fleeDestination = hit.position;
                return true;
            }

            fleeDestination = Vector3.zero;
            return false;
        }

        /// <summary>
        /// Rotates the agent towards a look target smoothly, decoupled from movement velocity.
        /// Useful when an agent reaches a destination and needs to face an objective or enemy.
        /// </summary>
        /// <param name="agent">Navmesh Agent</param>
        /// <param name="targetPosition">Target Position to look at</param>
        /// <param name="rotationSpeed">Speed in which the Agent will rotate</param>
        public static void FaceTarget(this NavMeshAgent agent, Vector3 targetPosition, float rotationSpeed = 5.0f) {
            Vector3 direction = (targetPosition - agent.transform.position).normalized;
            direction.y = 0; // Keep horizontal flat

            if (direction != Vector3.zero) {
                Quaternion lookRotation = Quaternion.LookRotation(direction);
                agent.transform.rotation
                    = Quaternion.Slerp(agent.transform.rotation, lookRotation, Time.deltaTime * rotationSpeed);
            }
        }

        /// <summary>
        /// Finds a valid random walkable point within a radius on the NavMesh.
        /// Great for idle wandering or AI patrolling.
        /// </summary>
        public static bool TryGetRandomPointAround(this NavMeshAgent agent, float radius, out Vector3 result) {
            Vector3 randomDirection = Random.insideUnitSphere * radius + agent.transform.position;

            if (NavMesh.SamplePosition(randomDirection, out NavMeshHit hit, radius, agent.areaMask)) {
                result = hit.position;
                return true;
            }

            result = Vector3.zero;
            return false;
        }

        /// <summary>
        /// Calculates remaining path length along the actual polyline route rather than a straight line distance. 
        /// </summary>
        /// <param name="agent">Navmesh Agent</param>
        /// <returns>returns polyline route length as a float</returns>
        public static float GetActualPathDistance(this NavMeshAgent agent) {
            if (agent.path == null || agent.path.corners.Length < 2)
                return 0f;

            float totalDistance = 0f;
            Vector3[] corners = agent.path.corners;

            for (int i = 0; i < corners.Length - 1; i++) {
                totalDistance += Vector3.Distance(corners[i], corners[i + 1]);
            }

            return totalDistance;
        }

        /// <summary>
        /// Smoothly traverses an Off-Mesh link (Jumping or Valuing) using a parabola arc. 
        /// </summary>
        /// <param name="agent">NavmeshAgent</param>
        /// <param name="jumpHeight">Height in which the agent will jump</param>
        /// <param name="speed">Speed in which the agent will jump. </param>
        /// <returns></returns>
        public static IEnumerator SmoothTraverseOffMeshLink(this NavMeshAgent agent, float jumpHeight = 2.0f,
            float speed = 3.0f) {
            OffMeshLinkData data = agent.currentOffMeshLinkData;
            Vector3 startPos = agent.transform.position;
            Vector3 endPos = data.endPos + Vector3.up * agent.baseOffset;

            float duration = Vector3.Distance(startPos, endPos) / speed;
            float normalizedTime = 0.0f;

            // Disable standard movement while manual traversal takes over
            agent.updatePosition = false;

            while (normalizedTime < 1.0f) {
                normalizedTime += Time.deltaTime / duration;

                // Linear interpolation + parabolic arc for height
                Vector3 currentPos = Vector3.Lerp(startPos, endPos, normalizedTime);
                currentPos.y += Mathf.Sin(normalizedTime * Mathf.PI) * jumpHeight;

                agent.transform.position = currentPos;
                yield return null;
            }

            // Re-enable standard agent tracking and complete link
            agent.transform.position = endPos;
            agent.updatePosition = true;
            agent.CompleteOffMeshLink();
        }
    }
}