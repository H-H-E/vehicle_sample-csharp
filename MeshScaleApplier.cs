using Godot;

[Tool]
public partial class MeshScaleApplier : MeshInstance3D
{
    [Export]
    public bool update
    {
        get => Scale == Vector3.One;
        set
        {
            if (value)
            {
                ApplyScaleToMesh();
            }
        }
    }

    private void ApplyScaleToMesh()
    {
        if (Mesh is not ArrayMesh arrayMesh)
        {
            return;
        }

        var meshData = new MeshDataTool();
        if (meshData.CreateFromSurface(arrayMesh, 0) != Error.Ok)
        {
            return;
        }

        for (var i = 0; i < meshData.GetVertexCount(); i++)
        {
            meshData.SetVertex(i, meshData.GetVertex(i) * Scale);
            meshData.SetVertexNormal(i, (meshData.GetVertexNormal(i) * Scale).Normalized());
        }

        var newMesh = new ArrayMesh();
        meshData.CommitToSurface(newMesh);
        Mesh = newMesh;
        Scale = Vector3.One;
        NotifyPropertyListChanged();
    }
}
