using System.Collections.Generic;
using Blackbox.Runtime.AI.EQS.Generators;
using Blackbox.Runtime.AI.EQS.Tests;
using UnityEngine;

namespace Blackbox.Runtime.AI.EQS.Debugging {
    /// <summary>
    /// Runs a generator + test pipeline purely for editor visualization and draws the
    /// resulting query points as gizmos, colored by their combined score. Does not run
    /// at runtime - Scene view / editor only.
    /// </summary>
    [ExecuteAlways]
    public class EQSDebugVisualizer : MonoBehaviour {
        #region Inspector

        [Header("Query Setup")]
        [SerializeField] private Transform querier;
        [SerializeField] private Transform target;
        [SerializeField] private EQSGeneratorBase generator;
        [SerializeField] private EQSTestBase[] tests;

        [Header("Gizmo Settings")]
        [SerializeField] private bool drawGizmos = true;
        [SerializeField] private bool drawOnlyWhenSelected = true;
        [SerializeField] private float pointRadius = 0.25f;
        [SerializeField] private bool drawNormals = true;
        [SerializeField] private float normalLength = 0.5f;
        [SerializeField] private bool drawBestPoint = true;
        [SerializeField] private Color rejectedColor = new Color(1f, 0f, 0f, 0.35f);
        [SerializeField] private Gradient scoreGradient;

        #endregion

        #region Private Fields

        private readonly List<(QueryPoint point, float score)> lastResults = new();
        private Vector3 lastBestPosition;
        private bool hasBest;

        #endregion

        #region Unity Lifecycle

        private void OnDrawGizmos() {
            if (!drawGizmos || drawOnlyWhenSelected) return;
            RunAndDraw();
        }

        private void OnDrawGizmosSelected() {
            if (!drawGizmos || !drawOnlyWhenSelected) return;
            RunAndDraw();
        }

        #endregion

        #region Private API

        private void RunAndDraw() {
            if (!Evaluate()) return;

            foreach (var (point, score) in lastResults) {
                DrawPoint(point, score);
            }

            if (drawBestPoint && hasBest) {
                Gizmos.color = Color.white;
                Gizmos.DrawWireSphere(lastBestPosition, pointRadius * 1.5f);
            }
        }

        private bool Evaluate() {
            lastResults.Clear();
            hasBest = false;

            if (generator == null || querier == null) return false;

            EQSContext context = EQSContext.From(querier, target);
            IReadOnlyList<QueryPoint> points = generator.Generate(context);

            float bestScore = float.MinValue;

            foreach (var point in points) {
                float score = 1f;
                bool rejected = false;

                if (tests != null) {
                    foreach (var test in tests) {
                        if (test == null) continue;
                        float value = test.Evaluate(point, context);
                        if (value <= 0f) {
                            rejected = true;
                            score = 0f;
                            break;
                        }
                        score *= value;
                    }
                }

                lastResults.Add((point, rejected ? 0f : score));

                if (!rejected && score > bestScore) {
                    bestScore = score;
                    lastBestPosition = point.Position;
                    hasBest = true;
                }
            }

            return true;
        }

        void DrawPoint(QueryPoint point, float score) {
            Gizmos.color = score <= 0f
                ? rejectedColor
                : (scoreGradient != null ? scoreGradient.Evaluate(score) : Color.Lerp(Color.red, Color.green, score));

            Gizmos.DrawSphere(point.Position, pointRadius);

            if (drawNormals && point.Normal != Vector3.zero) {
                Gizmos.color = Color.cyan;
                Gizmos.DrawLine(point.Position, point.Position + point.Normal * normalLength);
            }
        }

        #endregion
    }
}