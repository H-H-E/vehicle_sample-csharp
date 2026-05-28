using Godot;

public partial class Grenade : RigidBody3D
{
    private const float MinRicochetAngle = 8f;

    private RayCast3D? _rayCast;
    private Vector3 _previousVelocity = Vector3.Zero;

    public override void _Ready()
    {
        _rayCast = GetNodeOrNull<RayCast3D>("RayCast3D");
    }

    public override void _Process(double delta)
    {
        var velocity = LinearVelocity;
        if (_previousVelocity != Vector3.Zero)
        {
            var diff = Mathf.RadToDeg(_previousVelocity.AngleTo(velocity));
            if (diff >= MinRicochetAngle)
            {
                Events.EmitExplosion(GlobalPosition, null);
                Destroy();
            }
        }

        _previousVelocity = velocity;
    }

    public override void _PhysicsProcess(double delta)
    {
        var query = PhysicsRayQueryParameters3D.Create(GlobalPosition, ToGlobal(Vector3.Forward));
        var hit = GetWorld3D().DirectSpaceState.IntersectRay(query);
        if (hit.Count > 0)
        {
            Events.EmitExplosion(GlobalPosition, hit["collider"].AsGodotObject() as Node3D);
            Destroy();
            return;
        }

        if (_rayCast?.IsColliding() == true)
        {
            Events.EmitExplosion(_rayCast.GetCollisionPoint(), _rayCast.GetCollider() as Node3D);
            Destroy();
        }
    }

    public void Destroy() => QueueFree();

    public void destroy() => Destroy();

    public void _on_body_entered(Node body)
    {
        Events.EmitExplosion(GlobalPosition, body as Node3D);
        Destroy();
    }

    public void _on_area_3d_body_entered(Node body)
    {
    }
}
