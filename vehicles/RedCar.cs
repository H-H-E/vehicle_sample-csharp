using Godot;

[GlobalClass]
public partial class RedCar : VehicleBody3D
{
    private enum LifeState
    {
        Alive,
        Destroyed
    }

    private const float LowSpeed = 10f;
    private const float MaxShootDistance = 3f;

    [Export] public float steer_force = 0.1f;
    [Export] public float look_ahead = 30f;
    [Export] public int num_rays = 16;
    [Export] public int low_speed_rays = 4;
    [Export] public float low_speed_angle = 60f;
    [Export] public float controller_height = 0.5f;
    [Export] public bool debug_draw = true;
    [Export] public float horse_power = 250f;
    [Export] public float accel_speed = 100f;
    [Export] public float steer_angle = Mathf.Pi / 6f;
    [Export] public float steer_speed = 4f;
    [Export] public float brake_power = 60f;
    [Export] public float brake_speed = 60f;

    private LifeState _state = LifeState.Alive;
    private float _currentSpeedMps;
    private CarController? _carController;
    private EnemyDetection? _detectionArea;
    private Machinegun? _machinegun;
    private HealthController? _healthController;

    public override void _Ready()
    {
        _detectionArea = GetNodeOrNull<EnemyDetection>("EnemyDetection");
        _machinegun = GetNodeOrNull<Machinegun>("machinegun");
        _healthController = GetNodeOrNull<HealthController>("HealthController");
        _carController = new CarController(this, Owner as Node3D)
        {
            look_ahead = look_ahead,
            num_rays = num_rays,
            controller_height = controller_height,
            debug_draw = debug_draw
        };

        _detectionArea?.SetEnemyGroups(new[] { "Players", "Enemies" });
        _machinegun?.SetHitGroups(new[] { "Players", "Enemies", "Objects" });
    }

    public override void _PhysicsProcess(double delta)
    {
        var dt = (float)delta;
        if (_state == LifeState.Alive)
        {
            _carController?.SetSpeed(_currentSpeedMps);
            _carController?.CalculateDirection();
            _currentSpeedMps = LinearVelocity.Length();
            ApplyAiDriving(_carController?.chosen_dir ?? Vector3.Forward, dt);
        }
        else
        {
            EngineForce = Mathf.Lerp(EngineForce, 0f, Mathf.Clamp(accel_speed * dt, 0f, 1f));
        }
    }

    public override void _Process(double delta)
    {
        if (_state == LifeState.Alive && _healthController?.IsDestroyed() == true)
        {
            _state = LifeState.Destroyed;
            return;
        }

        if (_state != LifeState.Alive)
        {
            return;
        }

        var target = _detectionArea?.GetTarget();
        if (target == null || _machinegun == null)
        {
            return;
        }

        _machinegun.SetTarget(target.GlobalPosition, 10f * (float)delta);
        var angle = _machinegun.AngleTo(target.GlobalPosition);
        var distance = Mathf.Max(GlobalPosition.DistanceTo(target.GlobalPosition), 0.001f);
        var maxAngle = Mathf.Atan(MaxShootDistance / distance);

        if (angle < maxAngle)
        {
            _machinegun.HoldTrigger();
        }
    }

    public void Hit(int damage) => _healthController?.Hit(damage);

    public bool IsDestroyed() => _healthController?.IsDestroyed() ?? true;

    private void ApplyAiDriving(Vector3 chosenDirection, float delta)
    {
        var throttleInput = chosenDirection.Z;
        if (throttleInput > 0f)
        {
            throttleInput = 0.5f;
        }

        if (_currentSpeedMps > 0f && _currentSpeedMps < LowSpeed)
        {
            throttleInput *= LowSpeed / Mathf.Max(_currentSpeedMps, 0.001f);
        }

        EngineForce = Mathf.Lerp(EngineForce, throttleInput * horse_power, Mathf.Clamp(accel_speed * delta, 0f, 1f));

        var steerInput = Mathf.Clamp(Vector3.Forward.SignedAngleTo(chosenDirection, Vector3.Up), -steer_angle, steer_angle);
        if (chosenDirection.Z > 0f)
        {
            steerInput = Mathf.Clamp(-Vector3.Back.SignedAngleTo(chosenDirection, Vector3.Up), -steer_angle, steer_angle);
        }

        Steering = Mathf.Lerp(Steering, steerInput, Mathf.Clamp(steer_speed * delta, 0f, 1f));
        Brake = Mathf.Lerp(Brake, 0f, Mathf.Clamp(brake_speed * delta, 0f, 1f));
    }

    public void hit(int damage) => Hit(damage);

    public bool is_destroyed() => IsDestroyed();
}
