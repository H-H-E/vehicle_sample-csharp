using Godot;

[GlobalClass]
public partial class PlayerCar : VehicleBody3D
{
    private const float LowSpeed = 10f;
    private const string ThrottleAction = "W";
    private const string ReverseAction = "S";
    private const string SteerLeftAction = "A";
    private const string SteerRightAction = "D";
    private const string BrakeAction = "SPACE";
    private const string FireAction = "FIRE";

    [Export] public float horse_power = 200f;
    [Export] public float accel_speed = 100f;
    [Export] public float steer_angle = Mathf.Pi / 6f;
    [Export] public float steer_speed = 2.5f;
    [Export] public float brake_power = 160f;
    [Export] public float brake_speed = 16000f;

    private readonly PackedScene _secondaryWeaponScene = GD.Load<PackedScene>("res://weapons/x_missle.tscn");

    private float _currentSpeedMps;
    private Node? _machinegun;
    private RayCast3D? _forwardRay;
    private AudioStreamPlayer3D? _engineSound;
    private HealthController? _healthController;
    private Node3D? _weaponOrigin;
    private VehicleSpringArm? _springArm;
    private GpuParticles3D? _damageParticles;

    public override void _Ready()
    {
        _machinegun = GetNodeOrNull<Node>("machinegun");
        _springArm = GetNodeOrNull<VehicleSpringArm>("SpringArm3D");
        _forwardRay = GetNodeOrNull<RayCast3D>("SpringArm3D/RayCast3D");
        _engineSound = GetNodeOrNull<AudioStreamPlayer3D>("SpringArm3D/EngineSound");
        _healthController = GetNodeOrNull<HealthController>("HealthController");
        _weaponOrigin = GetNodeOrNull<Node3D>("WeaponOrigin");
        _damageParticles = GetNodeOrNull<GpuParticles3D>("damage_particles");
    }

    public override void _PhysicsProcess(double delta)
    {
        var dt = (float)delta;

        if (!IsDestroyed())
        {
            _currentSpeedMps = LinearVelocity.Length();
            ApplyDriving(dt);
            AimWeapons();

            if (Input.IsActionPressed(FireAction))
            {
                _machinegun?.Call("hold_trigger");
            }
        }
    }

    public override void _Process(double delta)
    {
        var kmh = _currentSpeedMps * 3.6f;

        if (_engineSound != null)
        {
            _engineSound.PitchScale = 1f + kmh / 20f;
        }

        Events.EmitPlayerSpeed(kmh);
        Events.EmitPlayerHealth(_healthController?.GetHealth() ?? 0);
    }

    public override void _Input(InputEvent @event)
    {
        if (@event is not InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: false })
        {
            return;
        }

        FireSecondaryWeapon();
    }

    public void Hit(int damage)
    {
        if (_healthController == null)
        {
            return;
        }

        var wasDestroyed = _healthController.IsDestroyed();
        _healthController.Hit(damage);

        if (!wasDestroyed && _healthController.IsDestroyed())
        {
            OnDestroyed();
        }
    }

    public bool IsDestroyed() => _healthController?.IsDestroyed() ?? false;

    private void ApplyDriving(float delta)
    {
        var throttleInput = -Input.GetActionStrength(ThrottleAction) + Input.GetActionStrength(ReverseAction);
        if (_currentSpeedMps > 0f && _currentSpeedMps < LowSpeed)
        {
            throttleInput *= LowSpeed / Mathf.Max(_currentSpeedMps, 0.001f);
        }

        EngineForce = Mathf.Lerp(EngineForce, throttleInput * horse_power, Mathf.Clamp(accel_speed * delta, 0f, 1f));

        var steerInput = Input.GetActionStrength(SteerLeftAction) - Input.GetActionStrength(SteerRightAction);
        Steering = Mathf.Lerp(Steering, steerInput * steer_angle, Mathf.Clamp(steer_speed * delta, 0f, 1f));

        var brakeInput = Input.GetActionStrength(BrakeAction);
        Brake = brakeInput > 0f
            ? Mathf.Lerp(Brake, brake_power * brakeInput, Mathf.Clamp(brake_speed * delta, 0f, 1f))
            : Mathf.Lerp(Brake, 0f, Mathf.Clamp(brake_speed * delta, 0f, 1f));
    }

    private void AimWeapons()
    {
        if (_forwardRay == null)
        {
            return;
        }

        var target = _forwardRay.IsColliding()
            ? _forwardRay.GetCollisionPoint()
            : _forwardRay.GlobalPosition + -_forwardRay.GlobalTransform.Basis.Z * 3000f;

        _machinegun?.Call("set_target", target);

        if (_weaponOrigin != null)
        {
            Events.EmitMissileTarget(target, _weaponOrigin.GlobalPosition);
        }
    }

    private void FireSecondaryWeapon()
    {
        if (_weaponOrigin == null || _secondaryWeaponScene.Instantiate() is not RigidBody3D missile)
        {
            return;
        }

        var world = GetTree().Root.GetNodeOrNull<Node>("/root/game/world");
        world?.AddChild(missile);

        var missileTransform = new Transform3D(GlobalTransform.Basis, _weaponOrigin.GlobalPosition);
        var forward = -GlobalTransform.Basis.Z;
        missile.Call("start", missileTransform, forward, LinearVelocity);
    }

    private void OnDestroyed()
    {
        _springArm?.LookFromTop();
        EngineForce = 0f;

        if (_engineSound != null)
        {
            _engineSound.Playing = false;
        }

        if (_damageParticles != null)
        {
            _damageParticles.Emitting = true;
        }
    }

    public void hit(int damage) => Hit(damage);

    public bool is_destroyed() => IsDestroyed();
}
