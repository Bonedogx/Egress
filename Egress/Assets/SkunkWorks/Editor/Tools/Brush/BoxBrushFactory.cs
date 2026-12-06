using UnityEngine;
using UnityEngine.ProBuilder;

namespace SkunkWorks.Tools.Brush {
    public sealed class BoxBrushFactory : IBrushFactory {
        public string DisplayName => "Box";

        public ProBuilderMesh Create(Bounds bounds) {
            ProBuilderMesh mesh = ShapeGenerator.GenerateCube(PivotLocation.Center, bounds.size);
            mesh.transform.position = bounds.center;
            mesh.gameObject.name = "Brush";
            mesh.GetComponent<MeshRenderer>().sharedMaterial = BuiltinMaterials.defaultMaterial;
            mesh.ToMesh();
            mesh.Refresh();
            return mesh;
        }
    }
}
