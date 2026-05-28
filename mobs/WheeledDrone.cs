using Godot;

public partial class WheeledDrone : GameCar
{
    private const float LowSpeed = 10f;
    private const float MaxAngleDegForVerticalTarget = 45f;

    [Export] public float horse_power = 150f;
    [Export] public float accel_speed = 30f;
    [Export] public int target_yaw_speed = 1;
    [Export] public int target_pitch_speed = 5;
    [Export] public float steer_angle = Mathf.Pi / 6f;
    [Export] public float steer_speed = 4f;
    [Export] public float brake_power = 60f;
    [Export] public float brake_speed = 60f;
    [Export] public float max_fire_angle = 15f;

    private CarController? _carController;
    private HealthController? _healthController;
    private Node3D? _turret;
    private Minigun? _leftMinigun;
    private Minigun? _rightMinigun;
    private GpuParticles3D? _pipe1;
    private GpuParticles3D? _pipe2;
    private GpuParticles3D? _fireParticles;
    private EnemyDetection? _detectionArea;
    private AudioStreamPlayer3D? _engineSound;

    public override void _Ready()
    {
        _carController = new CarController(this, Owner as Node3D);
        _healthController = GetNodeOrNull<HealthController>("HealthController");
        _turret = GetNodeOrNull<Node3D>("turret_body");
        _leftMinigun = GetNodeOrNull<Minigun>("turret_body/LMinigun");
        _rightMinigun = GetNodeOrNull<Minigun>("turret_body/RMinigun");
        _pipe1 = GetNodeOrNull<GpuParticles3D>("turret_body/turret/PipeParticles01");
        _pipe2 = GetNodeOrNull<GpuParticles3D>("turret_body/turret/PipeParticles02");
        _fireParticles = GetNodeOrNull<GpuParticles3D>("turret_body/turret/FireParticles");
        _detectionArea = GetNodeOrNull<EnemyDetection>("turret_body/turret/EnemyDetection");
        _engineSound = GetNodeOrNull<AudioStreamPlayer3D>("turret_body/EngineSound");
        _detectionArea?.SetEnemyGroups(new[] { "Players", "Enemies" });
    }

    public override void _Process(double delta)
    {
        var firing = false;

        if (State == LifeState.Alive)
        {
            if (_healthController?.IsDestroyed() == true)
            {
                State = LifeState.Destroyed;
                OnDestroyed();
            }
            else
            {
                firing = TrackAndFire((float)delta);
            }
        }

        if (!firing)
        {
            _leftMinigun?.StopFire();
            _rightMinigun?.StopFire();
        }
    }

    protected override void PhysicsProcessAlive(double delta)
    {
        _carController?.SetSpeed(CurrentSpeedMps);
        _carController?.CalculateDirection();
        CurrentSpeedMps = Mathf.Round(LinearVelocity.Length());

        if (_engineSound != null)
        {
            _engineSound.PitchScale = 1f + (CurrentSpeedMps * 3.6f) / 20f;
        }

        ApplyDriving(_carController?.chosen_dir ?? Vector3.Forward, (float)delta);
    }

    protected override void PhysicsProcessDestroyed(double delta)
    {
        EngineForce = Mathf.Lerp(EngineForce, 0f, Mathf.Clamp(accel_speed * (float)delta, 0f, 1f));
    }

    protected override void OnDestroyed()
    {
        if (_pipe1 != null) _pipe1.Emitting = false;
        if (_pipe2 != null) _pipe2.Emitting = false;
        if (_fireParticles != null) _fireParticles.Emitting = true;
    }

    private bool TrackAndFire(float delta)
    {
        var target = _detectionArea?.GetTarget();
        if (target == null || _turret == null)
        {
            if (_turret != null)
            {
                var rotation = _turret.Rotation;
                rotation.Y = Mathf.Lerp(rotation.Y, 0f, Mathf.Clamp(delta * target_yaw_speed, 0f, 1f));
                _turret.Rotation = rotation;
            }
            return false;
        }

        var localTarget = _turret.ToLocal(target.GlobalPosition);
        localTarget.Y = 0f;
        var yaw = Vector3.Forward.SignedAngleTo(localTarget, Vector3.Up);
        var turretRotation = _turret.Rotation;
        turretRotation.Y = Mathf.Lerp(turretRotation.Y, turretRotation.Y + yaw, Mathf.Clamp(delta * target_yaw_speed, 0f, 1f));
        _turret.Rotation = turretRotation;

        if (_leftMinigun != null && Mathf.Abs(Mathf.RadToDeg(yaw)) <= MaxAngleDegForVerticalTarget)
        {
            var gunLocal = _leftMinigun.ToLocal(target.GlobalPosition);
            gunLocal.X = 0f;
            var pitch = Vector3.Forward.SignedAngleTo(gunLocal, Vector3.Right);
            var leftRotation = _leftMinigun.Rotation;
            leftRotation.X = Mathf.Lerp(leftRotation.X, leftRotation.X + pitch, Mathf.Clamp(delta * target_pitch_speed, 0f, 1f));
            _leftMinigun.Rotation = leftRotation;

            if (_rightMinigun != null)
            {
                var rightRotation = _rightMinigun.Rotation;
                rightRotation.X = leftRotation.X;
                _rightMinigun.Rotation = rightRotation;
            }
        }

        if (_leftMinigun != null && Mathf.RadToDeg(_leftMinigun.AngleTo(target.GlobalPosition)) <= max_fire_angle)
        {
            _leftMinigun.Fire();
            _rightMinigun?.Fire();
            return true;
        }

        return false;
    }

    private void ApplyDriving(Vector3 chosenDirection, float delta)
    {
        var throttleInput = chosenDirection.Z;
        if (throttleInput > 0f)
        {
            throttleInput = 0.5f;
        }

        if (CurrentSpeedMps > 0f && CurrentSpeedMps < LowSpeed)
        {
            throttleInput *= LowSpeed / Mathf.Max(CurrentSpeedMps, 0.001f);
        }

        EngineForce = Mathf.Lerp(EngineForce, throttleInput * horse_power, Mathf.Clamp(accel_speed * delta, 0f, 1f));
        var steerInput = Mathf.Clamp(Vector3.Forward.SignedAngleTo(chosenDirection, Vector3.Up), -steer_angle, steer_angle);
        if (chosenDirection.Z > 0f)
        {
            steerInput = Mathf.Clamp(-Vector3.Back.SignedAngleTo(chosenDirection, Vector3.Up), -steer_angle, steer_angle);
        }

        Steering = Mathf.Lerp(Steering, steerInput, Mathf.Clamp(steer_speed * delta, 0f, 1f));
    }
}
