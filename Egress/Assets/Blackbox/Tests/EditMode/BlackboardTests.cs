using System.Collections.Generic;
using Blackbox.Runtime.AI.BehaviourTree.Blackboard;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Blackbox.AI.Tests.EditMode {
    public sealed class BlackboardTests {
        private Blackboard blackboard;
        private readonly List<Object> CreatedAssets = new();

        [SetUp]
        public void SetUp() {
            blackboard = new Blackboard();
        }

        [TearDown]
        public void TearDown() {
            foreach (Object asset in CreatedAssets) {
                if (asset != null) {
                    Object.DestroyImmediate(asset);
                }
            }

            CreatedAssets.Clear();
        }

        private BlackboardData CreateBlackboardData() {
            BlackboardData data = ScriptableObject.CreateInstance<BlackboardData>();
            CreatedAssets.Add(data);
            return data;
        }

        #region Key and Value Storage

        [Test]
        public void GetOrRegisterKey_SameName_ReturnsEqualKey() {
            BlackboardKey first = blackboard.GetOrRegisterKey("Health");
            BlackboardKey second = blackboard.GetOrRegisterKey("Health");

            Assert.That(first, Is.EqualTo(second));
            Assert.That(first.Name, Is.EqualTo("Health"));
        }

        [Test]
        public void SetValue_TryGetValue_RoundTripsAllTypes() {
            BlackboardKey intKey = blackboard.GetOrRegisterKey("Int");
            BlackboardKey floatKey = blackboard.GetOrRegisterKey("Float");
            BlackboardKey boolKey = blackboard.GetOrRegisterKey("Bool");
            BlackboardKey stringKey = blackboard.GetOrRegisterKey("String");
            BlackboardKey vectorKey = blackboard.GetOrRegisterKey("Vector");

            blackboard.SetValue(intKey, 42);
            blackboard.SetValue(floatKey, 1.5f);
            blackboard.SetValue(boolKey, true);
            blackboard.SetValue(stringKey, "hello");
            blackboard.SetValue(vectorKey, new Vector3(1f, 2f, 3f));

            Assert.That(blackboard.TryGetValue(intKey, out int intValue), Is.True);
            Assert.That(intValue, Is.EqualTo(42));

            Assert.That(blackboard.TryGetValue(floatKey, out float floatValue), Is.True);
            Assert.That(floatValue, Is.EqualTo(1.5f));

            Assert.That(blackboard.TryGetValue(boolKey, out bool boolValue), Is.True);
            Assert.That(boolValue, Is.True);

            Assert.That(blackboard.TryGetValue(stringKey, out string stringValue), Is.True);
            Assert.That(stringValue, Is.EqualTo("hello"));

            Assert.That(blackboard.TryGetValue(vectorKey, out Vector3 vectorValue), Is.True);
            Assert.That(vectorValue, Is.EqualTo(new Vector3(1f, 2f, 3f)));
        }

        [Test]
        public void TryGetValue_WrongType_ReturnsFalse() {
            BlackboardKey key = blackboard.GetOrRegisterKey("Number");
            blackboard.SetValue(key, 5);

            Assert.That(blackboard.TryGetValue(key, out float value), Is.False);
            Assert.That(value, Is.EqualTo(0f));
        }

        [Test]
        public void TryGetValue_MissingKey_ReturnsFalse() {
            BlackboardKey key = blackboard.GetOrRegisterKey("Missing");

            Assert.That(blackboard.TryGetValue(key, out int value), Is.False);
            Assert.That(value, Is.EqualTo(0));
        }

        [Test]
        public void SetValue_Overwrite_ReplacesPreviousValue() {
            BlackboardKey key = blackboard.GetOrRegisterKey("Counter");
            blackboard.SetValue(key, 1);
            blackboard.SetValue(key, 2);

            Assert.That(blackboard.TryGetValue(key, out int value), Is.True);
            Assert.That(value, Is.EqualTo(2));
        }

        [Test]
        public void ContainsKey_And_Remove_Work() {
            BlackboardKey key = blackboard.GetOrRegisterKey("Temp");
            blackboard.SetValue(key, 10);

            Assert.That(blackboard.ContainsKey(key), Is.True);

            blackboard.Remove(key);

            Assert.That(blackboard.ContainsKey(key), Is.False);
        }

        #endregion

        #region Blackboard Data

        [Test]
        public void BlackboardData_SetValuesOnBlackboard_AppliesEveryEntry() {
            BlackboardData data = CreateBlackboardData();

            data.entries.Add(new BlackboardEntryData {
                keyName = "DataInt",
                valueType = AnyValue.ValueType.Int,
                value = new AnyValue {
                    type = AnyValue.ValueType.Int,
                    intValue = 7
                }
            });

            data.entries.Add(new BlackboardEntryData {
                keyName = "DataFloat",
                valueType = AnyValue.ValueType.Float,
                value = new AnyValue {
                    type = AnyValue.ValueType.Float,
                    floatValue = 2.5f
                }
            });

            data.entries.Add(new BlackboardEntryData {
                keyName = "DataBool",
                valueType = AnyValue.ValueType.Bool,
                value = new AnyValue {
                    type = AnyValue.ValueType.Bool,
                    boolValue = true
                }
            });

            data.entries.Add(new BlackboardEntryData {
                keyName = "DataString",
                valueType = AnyValue.ValueType.String,
                value = new AnyValue {
                    type = AnyValue.ValueType.String,
                    stringValue = "spawn"
                }
            });

            data.entries.Add(new BlackboardEntryData {
                keyName = "DataVector",
                valueType = AnyValue.ValueType.Vector3,
                value = new AnyValue {
                    type = AnyValue.ValueType.Vector3,
                    vector3Value = new Vector3(4f, 5f, 6f)
                }
            });

            data.SetValuesOnBlackboard(blackboard);

            Assert.That(blackboard.TryGetValue(blackboard.GetOrRegisterKey("DataInt"), out int intValue), Is.True);
            Assert.That(intValue, Is.EqualTo(7));

            Assert.That(blackboard.TryGetValue(blackboard.GetOrRegisterKey("DataFloat"), out float floatValue), Is.True);
            Assert.That(floatValue, Is.EqualTo(2.5f));

            Assert.That(blackboard.TryGetValue(blackboard.GetOrRegisterKey("DataBool"), out bool boolValue), Is.True);
            Assert.That(boolValue, Is.True);

            Assert.That(blackboard.TryGetValue(blackboard.GetOrRegisterKey("DataString"), out string stringValue), Is.True);
            Assert.That(stringValue, Is.EqualTo("spawn"));

            Assert.That(blackboard.TryGetValue(blackboard.GetOrRegisterKey("DataVector"), out Vector3 vectorValue), Is.True);
            Assert.That(vectorValue, Is.EqualTo(new Vector3(4f, 5f, 6f)));
        }

        #endregion

        #region AnyValue Conversions

        [Test]
        public void AnyValue_ImplicitConversion_MatchingType_Converts() {
            AnyValue intValue = new AnyValue {
                type = AnyValue.ValueType.Int,
                intValue = 7
            };
            Assert.That((int)intValue, Is.EqualTo(7));

            AnyValue stringValue = new AnyValue {
                type = AnyValue.ValueType.String,
                stringValue = "abc"
            };
            Assert.That((string)stringValue, Is.EqualTo("abc"));
        }

        [Test]
        public void AnyValue_ImplicitConversion_MismatchedType_ReturnsDefault() {
            AnyValue intValue = new AnyValue {
                type = AnyValue.ValueType.Int,
                intValue = 7
            };

            Assert.That((float)intValue, Is.EqualTo(0f));
        }

        #endregion

        #region Value Comparison

        [Test]
        public void IsOperatorSupported_MatchesMatrix() {
            Assert.That(
                BlackboardValueComparison.IsOperatorSupported(
                    AnyValue.ValueType.Bool,
                    BlackboardComparisonOperator.Equal),
                Is.True);

            Assert.That(
                BlackboardValueComparison.IsOperatorSupported(
                    AnyValue.ValueType.Bool,
                    BlackboardComparisonOperator.GreaterThan),
                Is.False);

            Assert.That(
                BlackboardValueComparison.IsOperatorSupported(
                    AnyValue.ValueType.Int,
                    BlackboardComparisonOperator.LessThanOrEqual),
                Is.True);

            Assert.That(
                BlackboardValueComparison.IsOperatorSupported(
                    AnyValue.ValueType.String,
                    BlackboardComparisonOperator.Contains),
                Is.True);

            Assert.That(
                BlackboardValueComparison.IsOperatorSupported(
                    AnyValue.ValueType.Vector3,
                    BlackboardComparisonOperator.Equal),
                Is.True);

            Assert.That(
                BlackboardValueComparison.IsOperatorSupported(
                    AnyValue.ValueType.Vector3,
                    BlackboardComparisonOperator.LessThan),
                Is.False);
        }

        [Test]
        public void Compare_Int_UsesNumericOperators() {
            BlackboardKey key = blackboard.GetOrRegisterKey("Ammo");
            blackboard.SetValue(key, 10);

            AnyValue expected = new AnyValue {
                type = AnyValue.ValueType.Int,
                intValue = 5
            };

            Assert.That(
                BlackboardValueComparison.Compare(blackboard, key, expected, BlackboardComparisonOperator.GreaterThan),
                Is.True);

            Assert.That(
                BlackboardValueComparison.Compare(blackboard, key, expected, BlackboardComparisonOperator.LessThan),
                Is.False);

            Assert.That(
                BlackboardValueComparison.Compare(blackboard, key, expected, BlackboardComparisonOperator.Equal),
                Is.False);

            Assert.That(
                BlackboardValueComparison.Compare(blackboard, key, expected, BlackboardComparisonOperator.NotEqual),
                Is.True);
        }

        [Test]
        public void Compare_Float_UsesApproximateEquality() {
            BlackboardKey key = blackboard.GetOrRegisterKey("Distance");
            blackboard.SetValue(key, 1.0f);

            AnyValue expected = new AnyValue {
                type = AnyValue.ValueType.Float,
                floatValue = 1.0000001f
            };

            Assert.That(
                BlackboardValueComparison.Compare(blackboard, key, expected, BlackboardComparisonOperator.Equal),
                Is.True);
        }

        [Test]
        public void Compare_MissingKey_ReturnsFalse() {
            BlackboardKey key = blackboard.GetOrRegisterKey("Nope");

            AnyValue expected = new AnyValue {
                type = AnyValue.ValueType.Int,
                intValue = 1
            };

            Assert.That(
                BlackboardValueComparison.Compare(blackboard, key, expected, BlackboardComparisonOperator.Equal),
                Is.False);
        }

        [Test]
        public void Compare_String_ContainsOperator() {
            BlackboardKey key = blackboard.GetOrRegisterKey("Tag");
            blackboard.SetValue(key, "enemy-visible");

            AnyValue expected = new AnyValue {
                type = AnyValue.ValueType.String,
                stringValue = "visible"
            };

            Assert.That(
                BlackboardValueComparison.Compare(blackboard, key, expected, BlackboardComparisonOperator.Contains),
                Is.True);

            Assert.That(
                BlackboardValueComparison.Compare(blackboard, key, expected, BlackboardComparisonOperator.DoesNotContain),
                Is.False);
        }

        [Test]
        public void Compare_UnsupportedOperator_ReturnsFalse() {
            BlackboardKey key = blackboard.GetOrRegisterKey("Flag");
            blackboard.SetValue(key, true);

            AnyValue expected = new AnyValue {
                type = AnyValue.ValueType.Bool,
                boolValue = true
            };

            Assert.That(
                BlackboardValueComparison.Compare(blackboard, key, expected, BlackboardComparisonOperator.GreaterThan),
                Is.False);
        }

        #endregion
    }
}
