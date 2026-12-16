using System;
using UnityEngine;

namespace Blackbox.Runtime.AI.BehaviourTree.Blackboard {
    public static class BlackboardValueComparison {
        public static bool IsOperatorSupported(
            AnyValue.ValueType valueType,
            BlackboardComparisonOperator comparisonOperator) {
            switch (valueType) {
                case AnyValue.ValueType.Bool:
                    return comparisonOperator ==
                           BlackboardComparisonOperator.Equal ||
                           comparisonOperator ==
                           BlackboardComparisonOperator.NotEqual;

                case AnyValue.ValueType.Int:
                case AnyValue.ValueType.Float:
                    return comparisonOperator >=
                           BlackboardComparisonOperator.Equal &&
                           comparisonOperator <=
                           BlackboardComparisonOperator.LessThanOrEqual;

                case AnyValue.ValueType.String:
                    return comparisonOperator ==
                           BlackboardComparisonOperator.Equal ||
                           comparisonOperator ==
                           BlackboardComparisonOperator.NotEqual ||
                           comparisonOperator ==
                           BlackboardComparisonOperator.Contains ||
                           comparisonOperator ==
                           BlackboardComparisonOperator.DoesNotContain;

                case AnyValue.ValueType.Vector3:
                    return comparisonOperator ==
                           BlackboardComparisonOperator.Equal ||
                           comparisonOperator ==
                           BlackboardComparisonOperator.NotEqual;

                default:
                    return false;
            }
        }

        public static bool Compare(
            Blackboard blackboard,
            BlackboardKey key,
            AnyValue expectedValue,
            BlackboardComparisonOperator comparisonOperator) {
            if (blackboard == null)
                return false;

            if (!IsOperatorSupported(
                    expectedValue.type,
                    comparisonOperator))
                return false;

            switch (expectedValue.type) {
                case AnyValue.ValueType.Bool: {
                    if (!blackboard.TryGetValue<bool>(
                            key,
                            out bool currentValue))
                        return false;

                    return CompareEquality(
                        currentValue,
                        expectedValue.boolValue,
                        comparisonOperator);
                }

                case AnyValue.ValueType.Int: {
                    if (!blackboard.TryGetValue<int>(
                            key,
                            out int currentValue))
                        return false;

                    return CompareNumeric(
                        currentValue,
                        expectedValue.intValue,
                        comparisonOperator);
                }

                case AnyValue.ValueType.Float: {
                    if (!blackboard.TryGetValue<float>(
                            key,
                            out float currentValue))
                        return false;

                    return CompareFloat(
                        currentValue,
                        expectedValue.floatValue,
                        comparisonOperator);
                }

                case AnyValue.ValueType.String: {
                    if (!blackboard.TryGetValue<string>(
                            key,
                            out string currentValue))
                        return false;

                    return CompareString(
                        currentValue,
                        expectedValue.stringValue,
                        comparisonOperator);
                }

                case AnyValue.ValueType.Vector3: {
                    if (!blackboard.TryGetValue<Vector3>(
                            key,
                            out Vector3 currentValue))
                        return false;

                    return CompareEquality(
                        currentValue,
                        expectedValue.vector3Value,
                        comparisonOperator);
                }

                default:
                    return false;
            }
        }

        private static bool CompareEquality<T>(
            T current,
            T expected,
            BlackboardComparisonOperator comparisonOperator) {
            bool equal = Equals(current, expected);

            return comparisonOperator switch {
                BlackboardComparisonOperator.Equal => equal,
                BlackboardComparisonOperator.NotEqual => !equal,
                _ => false
            };
        }

        private static bool CompareNumeric(
            int current,
            int expected,
            BlackboardComparisonOperator comparisonOperator) {
            return comparisonOperator switch {
                BlackboardComparisonOperator.Equal =>
                    current == expected,

                BlackboardComparisonOperator.NotEqual =>
                    current != expected,

                BlackboardComparisonOperator.GreaterThan =>
                    current > expected,

                BlackboardComparisonOperator.LessThan =>
                    current < expected,

                BlackboardComparisonOperator.GreaterThanOrEqual =>
                    current >= expected,

                BlackboardComparisonOperator.LessThanOrEqual =>
                    current <= expected,

                _ => false
            };
        }

        private static bool CompareFloat(
            float current,
            float expected,
            BlackboardComparisonOperator comparisonOperator) {
            return comparisonOperator switch {
                BlackboardComparisonOperator.Equal =>
                    Mathf.Approximately(current, expected),

                BlackboardComparisonOperator.NotEqual =>
                    !Mathf.Approximately(current, expected),

                BlackboardComparisonOperator.GreaterThan =>
                    current > expected,

                BlackboardComparisonOperator.LessThan =>
                    current < expected,

                BlackboardComparisonOperator.GreaterThanOrEqual =>
                    current >= expected,

                BlackboardComparisonOperator.LessThanOrEqual =>
                    current <= expected,

                _ => false
            };
        }

        private static bool CompareString(
            string current,
            string expected,
            BlackboardComparisonOperator comparisonOperator) {
            if (current == null || expected == null)
                return false;

            bool equal = string.Equals(
                current,
                expected,
                StringComparison.Ordinal);

            bool contains = current.IndexOf(
                expected,
                StringComparison.Ordinal) >= 0;

            return comparisonOperator switch {
                BlackboardComparisonOperator.Equal => equal,
                BlackboardComparisonOperator.NotEqual => !equal,
                BlackboardComparisonOperator.Contains => contains,
                BlackboardComparisonOperator.DoesNotContain => !contains,
                _ => false
            };
        }
    }
}