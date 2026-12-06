using System;
using System.Collections.Generic;
using System.Reflection;
using SkunkWorks.Booleans;
using SkunkWorks.Core;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SkunkWorks.ProBuilderCsg {
    /// <summary>
    /// Boolean backend built on ProBuilder's bundled CSG library. That library is internal to ProBuilder, so it is reached
    /// through reflection (see CsgBridge). CSG works in world space, so cutters are subtracted one at a time - each
    /// intermediate result lives on a temporary identity-transform object - and the final mesh is converted back into
    /// the solid's local space. If a ProBuilder update ever changes the internals, only this file needs replacing.
    /// </summary>
    public sealed class ProBuilderCsgSolver : IBooleanSolver {
        public BooleanResult Subtract(GameObject solid, IReadOnlyList<GameObject> cutters) {
            GameObject current = solid;
            GameObject temp = null;
            Mesh lastMesh = null;
            Material[] lastMaterials = null;

            try {
                foreach (GameObject cutter in cutters) {
                    if (!CsgBridge.TrySubtract(current, cutter, out Mesh nextMesh, out Material[] nextMaterials)) {
                        DestroyTemp(temp, destroyMesh: true);
                        return null;
                    }

                    DestroyTemp(temp, destroyMesh: true);
                    temp = CreateTemp(nextMesh, nextMaterials);

                    current = temp;
                    lastMesh = nextMesh;
                    lastMaterials = nextMaterials;
                }

                DestroyTemp(temp, destroyMesh: false); // Keep the final mesh; the caller owns it.
                temp = null;

                if (lastMesh == null) return null;

                ToLocalSpace(lastMesh, solid.transform);
                return new BooleanResult(lastMesh, lastMaterials);
            }
            catch (Exception exception) {
                SkunkLog.Error($"Boolean subtract failed on '{solid.name}': {exception.Message}");
                DestroyTemp(temp, destroyMesh: true);
                return null;
            }
        }

        private static GameObject CreateTemp(Mesh mesh, Material[] materials) {
            var go = new GameObject("~SkunkCsgTemp") { hideFlags = HideFlags.HideAndDontSave };
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = materials;
            return go;
        }

        private static void DestroyTemp(GameObject temp, bool destroyMesh) {
            if (temp == null) return;

            if (destroyMesh && temp.TryGetComponent(out MeshFilter filter) && filter.sharedMesh != null) {
                Object.DestroyImmediate(filter.sharedMesh);
            }

            Object.DestroyImmediate(temp);
        }

        private static void ToLocalSpace(Mesh mesh, Transform target) {
            Matrix4x4 worldToLocal = target.worldToLocalMatrix;
            Vector3[] vertices = mesh.vertices;
            Vector3[] normals = mesh.normals;

            for (int i = 0; i < vertices.Length; i++) {
                vertices[i] = worldToLocal.MultiplyPoint3x4(vertices[i]);
            }

            mesh.vertices = vertices;

            if (normals.Length == vertices.Length) {
                for (int i = 0; i < normals.Length; i++) {
                    normals[i] = worldToLocal.MultiplyVector(normals[i]).normalized;
                }

                mesh.normals = normals;
            }
            else {
                mesh.RecalculateNormals();
            }

            mesh.RecalculateBounds();
        }

        /// <summary>Reflection wrapper over ProBuilder's internal UnityEngine.ProBuilder.Csg.CSG.Subtract and Model.</summary>
        private static class CsgBridge {
            private const BindingFlags AnyMember = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

            private static bool resolved;
            private static MethodInfo subtractMethod;
            private static MemberInfo meshMember;
            private static MemberInfo materialsMember;

            public static bool TrySubtract(GameObject lhs, GameObject rhs, out Mesh mesh, out Material[] materials) {
                mesh = null;
                materials = null;

                if (!Resolve()) return false;

                object model;
                try {
                    model = subtractMethod.Invoke(null, new object[] { lhs, rhs });
                }
                catch (TargetInvocationException exception) {
                    throw exception.InnerException ?? exception;
                }

                if (model == null) return false;

                mesh = GetValue(meshMember, model) as Mesh; // Read once: the property may build a new Mesh per access.
                var materialList = GetValue(materialsMember, model) as IEnumerable<Material>;

                if (mesh == null) return false;

                materials = materialList != null ? new List<Material>(materialList).ToArray() : Array.Empty<Material>();
                return true;
            }

            private static bool Resolve() {
                if (resolved) return subtractMethod != null && meshMember != null && materialsMember != null;
                resolved = true;

                Type csgType = null;
                Type modelType = null;

                foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies()) {
                    csgType ??= assembly.GetType("UnityEngine.ProBuilder.Csg.CSG", false);
                    modelType ??= assembly.GetType("UnityEngine.ProBuilder.Csg.Model", false);
                }

                subtractMethod = csgType?.GetMethod("Subtract", AnyMember, null, new[] { typeof(GameObject), typeof(GameObject) }, null);
                meshMember = FindMember(modelType, "mesh");
                materialsMember = FindMember(modelType, "materials");

                if (subtractMethod == null || meshMember == null || materialsMember == null) {
                    SkunkLog.Error("Couldn't find ProBuilder's CSG (UnityEngine.ProBuilder.Csg.CSG.Subtract / Model.mesh / Model.materials). " +
                                   "This ProBuilder version has changed its internals; the boolean solver needs updating.");
                    return false;
                }

                return true;
            }

            private static MemberInfo FindMember(Type type, string name) {
                if (type == null) return null;
                return (MemberInfo)type.GetProperty(name, AnyMember) ?? type.GetField(name, AnyMember);
            }

            private static object GetValue(MemberInfo member, object instance) => member switch {
                PropertyInfo property => property.GetValue(instance),
                FieldInfo field => field.GetValue(instance),
                _ => null
            };
        }
    }

    [InitializeOnLoad]
    internal static class ProBuilderCsgBootstrap {
        static ProBuilderCsgBootstrap() => BrushRebuilder.Solver = new ProBuilderCsgSolver();
    }
}
