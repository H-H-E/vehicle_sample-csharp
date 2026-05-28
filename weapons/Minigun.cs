using Godot;

public partial class Minigun : CharacterBody3D
{
    private const float BarrelsAngle = Mathf.Pi / 3f;

    [Export] public float rotation_speed = 7f;
    [Export] public float rotation_accel = 2f;

    private HingeJoint3D? _axis;
    private Node3D? _barrels;
    private HitScan? _hitScan;
    private GpuParticles3D? _muzzleFlash;
    private AudioStreamPlayer3D? _sound;
    private float _currentRotationSpeed;
    private bool _firing;
    private int _previousBarrelIndex;

    public override void _Ready()
    {
        _axis = GetNodeOrNull<HingeJoint3D>("BarrelAxis");
        _barrels = GetNodeOrNull<Node3D>("barrels");
        _hitScan = GetNodeOrNull<HitScan>("HitScan");
        _muzzleFlash = GetNodeOrNull<GpuParticles3D>("MuzzleFlash");
        _sound = GetNodeOrNull<AudioStreamPlayer3D>("AudioStreamPlayer3D");
        _hitScan?.SetHitGroups(new[] { "Players", "Enemies", "Objects", "Breakable" });
    }

    public override void _Process(double delta)
    {
        var dt = (float)delta;
        if (_barrels != null && _currentRotationSpeed > 0f)
        {
            _barrels.RotateZ(_currentRotationSpeed * dt);
        }

        if (_firing)
        {
            _currentRotationSpeed = Mathf.Lerp(_currentRotationSpeed, rotation_speed, Mathf.Clamp(rotation_accel * dt, 0f, 1f));
            if (_barrels == null)
            {
                return;
            }

            var angle = _barrels.Transform.Basis.Y.AngleTo(Transform.Basis.Y);
            var barrelIndex = Mathf.RoundToInt(angle / BarrelsAngle);
            if (barrelIndex != _previousBarrelIndex)
            {
                FireRound();
                _muzzleFlash?.Restart();
                if (_muzzleFlash != null)
                {
                    _muzzleFlash.Emitting = true;
                }
                _previousBarrelIndex = barrelIndex;
            }
        }
        else
        {
            _currentRotationSpeed = Mathf.Lerp(_currentRotationSpeed, 0f, Mathf.Clamp(rotation_accel * dt, 0f, 1f));
        }
    }

    public void Fire()
    {
        if (_firing)
        {
            return;
        }

        _firing = true;
        _axis?.SetFlag(HingeJoint3D.Flag.EnableMotor, true);
    }

    public void StopFire()
    {
        if (!_firing)
        {
            return;
        }

        _firing = false;
        _axis?.SetFlag(HingeJoint3D.Flag.EnableMotor, false);
    }

    public void FireRound()
    {
        _hitScan?.MakeShot();
        _sound?.Play();
    }

    public void SetHitGroups(string[] groups) => _hitScan?.SetHitGroups(groups);

    public float AngleTo(Vector3 point)
    {
        var local = ToLocal(point);
        return local.LengthSquared() > 0.001f ? Vector3.Forward.AngleTo(local.Normalized()) : 0f;
    }

    public void fire() => Fire();

    public void stop_fire() => StopFire();

    public void fire_round() => FireRound();

    public void set_hit_groups(string[] groups) => SetHitGroups(groups);

    public float angle_to(Vector3 point) => AngleTo(point);
}
