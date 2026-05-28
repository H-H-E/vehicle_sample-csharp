using Godot;
using System.Collections.Generic;

[Tool]
[GlobalClass]
public partial class EnemyDetection : Area3D
{
    [Export] public float radius = 30f;
    [Export] public float height = 10f;
    [Export] public float fov_angle = 180f;

    private readonly List<Node3D> _visibleUnits = new();
    private string[] _enemyGroups = System.Array.Empty<string>();
    private CollisionShape3D? _detectionShape;
    private Node3D? _parentUnit;
    private Node3D? _target;

    public override void _Ready()
    {
        _detectionShape = GetNodeOrNull<CollisionShape3D>("DetectionShape");
        UpdateShape();
    }

    public override void _Process(double delta)
    {
        if (Engine.IsEditorHint())
        {
            UpdateShape();
        }
    }

    public void SetEnemyGroups(string[] enemyGroups)
    {
        _enemyGroups = enemyGroups;
        _parentUnit = FindParentUnit() ?? GetParentNode3D();
    }

    public Node3D? GetTarget()
    {
        if (_target != null && (IsDestroyed(_target) || !IsInFov(_target)))
        {
            _target = null;
            foreach (var body in _visibleUnits)
            {
                if (!IsDestroyed(body) && IsInFov(body))
                {
                    _target = body;
                    break;
                }
            }
        }

        return _target;
    }

    public bool IsInFov(Node3D? body)
    {
        if (body == null)
        {
            return false;
        }

        var maxAngle = Mathf.DegToRad(fov_angle / 2f);
        var local = ToLocal(body.GlobalPosition);
        local.Y = 0f;
        return local.LengthSquared() <= 0.001f || local.AngleTo(Vector3.Forward) <= maxAngle;
    }

    private void UpdateShape()
    {
        _detectionShape ??= GetNodeOrNull<CollisionShape3D>("DetectionShape");
        if (_detectionShape?.Shape is CylinderShape3D cylinder)
        {
            cylinder.Radius = radius;
            cylinder.Height = height;
        }
    }

    private Node3D? FindParentUnit()
    {
        var current = GetParentNode3D();
        while (current != null)
        {
            foreach (var group in _enemyGroups)
            {
                if (current.IsInGroup(group))
                {
                    return current;
                }
            }

            current = current.GetParentNode3D();
        }

        return null;
    }

    private bool IsEnemy(Node body)
    {
        foreach (var group in _enemyGroups)
        {
            if (body.IsInGroup(group))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsDestroyed(Node body) =>
        body.HasMethod("is_destroyed") && body.Call("is_destroyed").AsBool();

    public void _on_body_entered(Node3D body)
    {
        if (body == _parentUnit)
        {
            return;
        }

        if (_enemyGroups.Length == 0)
        {
            GD.PushWarning($"Enemy detection for {GetParent()?.Name} has no enemy groups configured.");
            return;
        }

        if (IsEnemy(body) && !IsDestroyed(body))
        {
            if (!_visibleUnits.Contains(body))
            {
                _visibleUnits.Add(body);
            }

            _target ??= body;
        }
    }

    public void _on_body_exited(Node3D body)
    {
        if (body == _parentUnit)
        {
            return;
        }

        _visibleUnits.Remove(body);
        if (_target == body)
        {
            _target = _visibleUnits.Count > 0 ? _visibleUnits[0] : null;
        }
    }

    public void set_enemy_groups(string[] enemyGroups) => SetEnemyGroups(enemyGroups);

    public Node3D? get_target() => GetTarget();

    public bool is_in_fov(Node3D body) => IsInFov(body);
}
