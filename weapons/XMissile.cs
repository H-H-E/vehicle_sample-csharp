using Godot;

[GlobalClass]
public partial class XMissile : RigidBody3D
{
    private const float Maneuverability = 300f;
    private const float ManeuverMinDistance = 3f;
    private const float TargetPointCoef = 1.1f;

    [Export] public float speed = 350f;
    [Export] public bool debug_draw = true;

    private Vector3 _acceleration = Vector3.Zero;
    private Vector3 _targetDirection = Vector3.Zero;
    private float _distanceFromLauncher;

    public void Start(Transform3D startTransform, Vector3 acceleration, Vector3 inheritedVelocity)
    {
        GlobalTransform = startTransform;
        LinearVelocity = inheritedVelocity;
        _acceleration = acceleration.Normalized();
        Events.Instance.MissileTarget += Retarget;
    }

    public override void _ExitTree()
    {
        if (Engine.GetMainLoop() is SceneTree { Root: { } root } && root.HasNode("Events"))
        {
            root.GetNode<Events>("Events").MissileTarget -= Retarget;
        }
    }

    public override void _IntegrateForces(PhysicsDirectBodyState3D state)
    {
        if (_distanceFromLauncher <= ManeuverMinDistance)
        {
            return;
        }

        for (var i = 0; i < state.GetContactCount(); i++)
        {
            var contactPosition = state.GetContactColliderPosition(i);
            var target = state.GetContactColliderObject(i) as Node3D;
            Destroy();
            Events.EmitExplosion(contactPosition, target);
            break;
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        ApplyCentralForce(_acceleration * speed);
        LinearVelocity = LinearVelocity.LimitLength(speed);

        if (_distanceFromLauncher > ManeuverMinDistance)
        {
            _acceleration = _acceleration.Lerp(_targetDirection, Mathf.Clamp(Maneuverability * (float)delta, 0f, 1f));
            if (LinearVelocity.LengthSquared() > 0.01f)
            {
                LookAt(GlobalPosition + LinearVelocity, Vector3.Up, true);
            }
        }
    }

    public void Retarget(Vector3 target, Vector3 from)
    {
        var toTarget = target - from;
        var toSelf = GlobalPosition - from;
        _distanceFromLauncher = toSelf.Length();

        Vector3 ray;
        var arrowColor = Colors.Purple;
        if (_distanceFromLauncher > ManeuverMinDistance && _distanceFromLauncher * TargetPointCoef < toTarget.Length())
        {
            ray = from + toTarget.Normalized() * _distanceFromLauncher * TargetPointCoef - GlobalPosition;
            arrowColor = Colors.Orange;
            if (ray.Length() < 1f)
            {
                ray = target - GlobalPosition;
                arrowColor = Colors.Green;
            }
        }
        else
        {
            ray = target - GlobalPosition;
        }

        _targetDirection = ray.Normalized();

        if (debug_draw && toTarget.LengthSquared() > 0.001f)
        {
            DebugDraw3D.DrawSphere(from, 0.3f, Colors.Green);
            DebugDraw3D.DrawArrowLine(from, from + toTarget.Normalized() * _distanceFromLauncher * TargetPointCoef, arrowColor, 0.4f, true);
        }
    }

    public void Destroy()
    {
        var particles = GetNodeOrNull<GpuParticles3D>("SmokeParticles");
        if (particles != null && particles.GetParent() == this)
        {
            particles.SetAsTopLevel(true);
            RemoveChild(particles);
            GetParent()?.AddChild(particles);
            particles.Emitting = false;
        }

        QueueFree();
    }

    public void start(Transform3D startTransform, Vector3 acceleration, Vector3 inheritedVelocity) =>
        Start(startTransform, acceleration, inheritedVelocity);

    public void retarget(Vector3 target, Vector3 from) => Retarget(target, from);

    public void destroy() => Destroy();

    public void _on_Lifetime_timeout() => Destroy();

    public void _on_smoke_particles_finished() => GetNodeOrNull<GpuParticles3D>("SmokeParticles")?.QueueFree();

    public void _on__smoke_particles_finished() => GetNodeOrNull<GpuParticles3D>("_SmokeParticles")?.QueueFree();
}
