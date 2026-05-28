using Godot;

[GlobalClass]
public partial class Machinegun : Node3D
{
    private const float FlashTime = 0.05f;

    [Export] public string gun_name = "HardRock";
    [Export] public int target_yaw_speed = 10;
    [Export] public int target_pitch_speed = 10;
    [Export] public int rate_of_fire = 600;
    [Export] public int fire_range = 1000;
    [Export] public int damage = 8;
    [Export] public string[] hit_groups = { "Players", "Enemies", "Objects", "Breakable" };

    private Node3D? _turret;
    private Node3D? _gun;
    private Godot.Timer? _rofTimer;
    private Godot.Timer? _flashTimer;
    private Node3D? _flash;
    private AudioStreamPlayer3D? _sound;
    private HitScan? _hitScan;
    private Vector3 _target;
    private bool _canShoot = true;

    public override void _Ready()
    {
        if (rate_of_fire <= 0)
        {
            GD.PushError("Rate of Fire should be a positive number.");
        }

        _turret = GetNodeOrNull<Node3D>("turret");
        _gun = GetNodeOrNull<Node3D>("turret/gun");
        _rofTimer = GetNodeOrNull<Godot.Timer>("ROF_Timer");
        _flashTimer = GetNodeOrNull<Godot.Timer>("Flash_Timer");
        _flash = GetNodeOrNull<Node3D>("turret/gun/flash");
        _sound = GetNodeOrNull<AudioStreamPlayer3D>("ShootSoundPlayer");
        _hitScan = GetNodeOrNull<HitScan>("turret/gun/HitScan");

        if (_hitScan != null)
        {
            _hitScan.SetHitGroups(hit_groups);
            _hitScan.SetDamage(damage);
            _hitScan.fire_range = fire_range;
        }

        if (_rofTimer != null && rate_of_fire > 0)
        {
            _rofTimer.WaitTime = 60.0 / rate_of_fire;
        }

        if (_flashTimer != null)
        {
            _flashTimer.WaitTime = FlashTime;
        }
    }

    public override void _Process(double delta)
    {
        var weight = Mathf.Clamp((float)delta * target_yaw_speed, 0f, 1f);
        if (_turret != null)
        {
            var localTarget = _turret.ToLocal(_target);
            localTarget.Y = 0f;
            var angle = Vector3.Forward.SignedAngleTo(localTarget, Vector3.Up);
            var rotation = _turret.Rotation;
            rotation.Y += angle * weight;
            _turret.Rotation = rotation;
        }

        if (_gun != null)
        {
            var gunLocal = _gun.ToLocal(_target);
            gunLocal.X = 0f;
            var pitchAngle = Vector3.Forward.SignedAngleTo(gunLocal, Vector3.Right);
            var rotation = _gun.Rotation;
            rotation.X += pitchAngle * Mathf.Clamp((float)delta * target_pitch_speed, 0f, 1f);
            _gun.Rotation = rotation;
        }
    }

    public void SetTarget(Vector3 target, float weight = 1f) => _target = _target.Lerp(target, Mathf.Clamp(weight, 0f, 1f));

    public float AngleTo(Vector3 point)
    {
        var local = ToLocal(point);
        return local.LengthSquared() > 0.001f ? Vector3.Forward.AngleTo(local.Normalized()) : 0f;
    }

    public void HoldTrigger()
    {
        if (!_canShoot)
        {
            return;
        }

        Shoot();
        _canShoot = false;
        _rofTimer?.Start();
    }

    public void Shoot()
    {
        if (_flash != null)
        {
            _flash.Visible = true;
        }

        _flashTimer?.Start();
        _hitScan?.MakeShot();
        _sound?.Play();
    }

    public void HideFlash()
    {
        if (_flash != null)
        {
            _flash.Visible = false;
        }
    }

    public void SetHitGroups(string[] groups)
    {
        hit_groups = groups;
        _hitScan?.SetHitGroups(groups);
    }

    public void set_target(Vector3 target) => SetTarget(target);

    public void set_target(Vector3 target, float weight) => SetTarget(target, weight);

    public float angle_to(Vector3 point) => AngleTo(point);

    public void hold_trigger() => HoldTrigger();

    public void shoot() => Shoot();

    public void do_hit_scan() => _hitScan?.MakeShot();

    public void set_hit_groups(string[] groups) => SetHitGroups(groups);

    public void hide_flash() => HideFlash();

    public void _on_timer_timeout() => _canShoot = true;
}
