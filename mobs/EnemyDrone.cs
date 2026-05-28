using Godot;
using System.Collections.Generic;

[GlobalClass]
public partial class EnemyDrone : RigidBody3D
{
    private enum DroneState
    {
        Takeoff,
        Patrolling,
        Attacking,
        ShotDown
    }

    private const float ForwardAngle = Mathf.Pi / 6f;
    private const float Maneuverability = 30f;

    [Export] public int health = 100;
    [Export] public float speed = 20f;
    [Export] public float min_attack_angle = 60f;
    [Export] public float max_attack_angle = 45f;
    [Export] public int circle_radius = 20;

    private readonly List<RigidBody3D> _visibleUnits = new();
    private DroneState _state = DroneState.Patrolling;
    private Vector3 _circleCenter;
    private bool _counterClockwise = true;
    private Vector3 _acceleration = Vector3.Zero;
    private Vector3 _desiredDirection = Vector3.Zero;
    private RigidBody3D? _target;
    private GpuParticles3D? _smoke;

    public override void _Ready()
    {
        _smoke = GetNodeOrNull<GpuParticles3D>("Smoke");
        if (_circleCenter == Vector3.Zero)
        {
            _circleCenter = new Vector3(GlobalPosition.X + circle_radius, GlobalPosition.Y, GlobalPosition.Z);
        }
    }

    public override void _Process(double delta)
    {
        switch (_state)
        {
            case DroneState.Patrolling:
                var toCenter = GlobalPosition - _circleCenter;
                var toRotate = toCenter.Normalized() * circle_radius;
                var target = toRotate.Rotated(Vector3.Up, _counterClockwise ? -ForwardAngle : ForwardAngle);
                _desiredDirection = target + _circleCenter - GlobalPosition;
                break;
            case DroneState.Attacking:
                if (_target == null)
                {
                    SetState(DroneState.Patrolling);
                    break;
                }

                var horizontalTarget = new Vector3(_target.GlobalPosition.X, GlobalPosition.Y, _target.GlobalPosition.Z);
                var distance = horizontalTarget.DistanceTo(GlobalPosition);
                var minDistance = GlobalPosition.Y / Mathf.Max(Mathf.Tan(Mathf.DegToRad(min_attack_angle)), 0.001f);
                var maxDistance = GlobalPosition.Y / Mathf.Max(Mathf.Tan(Mathf.DegToRad(max_attack_angle)), 0.001f);
                _desiredDirection = distance > (maxDistance - minDistance) / 2f
                    ? (horizontalTarget - GlobalPosition).Normalized() * maxDistance
                    : Vector3.Zero;
                break;
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_acceleration.LengthSquared() > 0.001f)
        {
            ApplyCentralForce(_acceleration.Normalized() * speed * 5f);
        }

        LinearVelocity = LinearVelocity.LimitLength(speed);
        _acceleration = _acceleration.Lerp(_desiredDirection, Mathf.Clamp(Maneuverability * (float)delta, 0f, 1f));

        if (_state == DroneState.Patrolling && _desiredDirection.LengthSquared() > 0.01f)
        {
            var toCenter = _circleCenter - GlobalPosition;
            toCenter.Y = 0f;
            var lookTarget = toCenter.Rotated(Vector3.Up, Mathf.Pi / 2f).Normalized() * 3f + GlobalPosition;
            LookAt(lookTarget, Vector3.Up);
        }
        else if (_state == DroneState.Attacking && _target != null)
        {
            var lookTarget = new Vector3(_target.GlobalPosition.X, GlobalPosition.Y, _target.GlobalPosition.Z);
            if (lookTarget.DistanceTo(GlobalPosition) >= 1f)
            {
                LookAt(lookTarget, Vector3.Up);
            }
        }
    }

    public override void _IntegrateForces(PhysicsDirectBodyState3D state)
    {
        if (_state != DroneState.ShotDown)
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

    public void Hit(int damage)
    {
        if (_state == DroneState.ShotDown)
        {
            return;
        }

        health = Mathf.Max(0, health - Mathf.Max(0, damage));
        if (health == 0)
        {
            ShotDown();
        }
    }

    public bool IsDestroyed() => health <= 0;

    private void SetState(DroneState newState) => _state = newState;

    private void ShotDown()
    {
        SetState(DroneState.ShotDown);
        GravityScale = 1f;
        if (_smoke != null)
        {
            _smoke.Emitting = true;
        }
    }

    private void Destroy()
    {
        if (_smoke != null && _smoke.GetParent() == this)
        {
            RemoveChild(_smoke);
            GetParent()?.AddChild(_smoke);
            _smoke.Emitting = false;
        }

        Events.EmitDroneDestroyed();
        QueueFree();
    }

    public void _on_body_entered(Node body)
    {
    }

    public void _on_enemy_detection_body_entered(Node body)
    {
        if (body is RigidBody3D rigidBody && body.IsInGroup("Players"))
        {
            if (!_visibleUnits.Contains(rigidBody))
            {
                _visibleUnits.Add(rigidBody);
            }

            if (_state == DroneState.Patrolling)
            {
                _target = rigidBody;
                SetState(DroneState.Attacking);
            }
        }
    }

    public void _on_enemy_detection_body_exited(Node body)
    {
        if (body is not RigidBody3D rigidBody || !body.IsInGroup("Players"))
        {
            return;
        }

        _visibleUnits.Remove(rigidBody);
        if (_state == DroneState.Attacking && _target == rigidBody)
        {
            _target = _visibleUnits.Count > 0 ? _visibleUnits[0] : null;
            if (_target == null)
            {
                SetState(DroneState.Patrolling);
            }
        }
    }

    public void hit(int damage) => Hit(damage);

    public bool is_destroyed() => IsDestroyed();

    public void shot_down() => ShotDown();

    public void destroy() => Destroy();
}
