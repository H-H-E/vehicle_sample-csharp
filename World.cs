using Godot;

public partial class World : Node3D
{
    private readonly PackedScene _explosionScene = GD.Load<PackedScene>("res://effects/explosion.tscn");
    private readonly PackedScene _blastScene = GD.Load<PackedScene>("res://effects/blast.tscn");

    private Curve3D? _mainCurve;

    public override void _Ready()
    {
        _mainCurve = GetNodeOrNull<Path3D>("track/Path3D")?.Curve;
        Events.Instance.Explosion += FireExplosion;
    }

    private void FireExplosion(Vector3 position, Node3D? target)
    {
        if (_explosionScene.Instantiate() is Node3D explosion)
        {
            AddChild(explosion);
            explosion.Call("init", position);
        }

        if (target is StaticBody3D or CsgPolygon3D)
        {
            if (_blastScene.Instantiate() is Node3D blast)
            {
                target.AddChild(blast);
                blast.Call("init", position);
            }
        }
    }

    public Curve3D? GetTargetCurve(Node3D vehicle) => _mainCurve;

    public Curve3D? get_target_curve(Node3D vehicle) => GetTargetCurve(vehicle);
}
