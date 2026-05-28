using Godot;

[GlobalClass]
public partial class Agl : Node3D
{
    [Export] public string gun_name = "HardRock";
    [Export] public int target_yaw_speed = 10;
    [Export] public int target_pitch_speed = 10;
    [Export] public int rate_of_fire = 300;
    [Export] public int fire_range = 1000;
    [Export] public int damage = 8;
    [Export] public string[] hit_groups = { "Players", "Enemies", "Objects", "Breakable" };
    [Export] public int mag_capacity = 20;
    [Export] public int max_up_angle = 80;
    [Export] public int max_down_angle = 80;

    private Node3D? _turret;
    private Node3D? _gun;
    private Godot.Timer? _rofTimer;
    private Godot.Timer? _reloadTimer;
    private AudioStreamPlayer3D? _sound;
    private AudioStreamPlayer3D? _reloadSound;
    private ProjectileEmitter? _projectileEmitter;
    private MeshInstance3D? _mag;
    private Vector3 _target;
    private int _ammo;
    private bool _canShoot = true;

    public override void _Ready()
    {
        _turret = GetNodeOrNull<Node3D>("turret_body");
        _gun = GetNodeOrNull<Node3D>("turret_body/barrel_body");
        _rofTimer = GetNodeOrNull<Godot.Timer>("ROF_Timer");
        _reloadTimer = GetNodeOrNull<Godot.Timer>("Reload_Timer");
        _sound = GetNodeOrNull<AudioStreamPlayer3D>("ShootSoundPlayer");
        _reloadSound = GetNodeOrNull<AudioStreamPlayer3D>("ReloadSoundPlayer");
        _projectileEmitter = GetNodeOrNull<ProjectileEmitter>("turret_body/barrel_body/Projectile");
        _mag = GetNodeOrNull<MeshInstance3D>("turret_body/barrel_body/mag");

        _ammo = Mathf.Max(1, mag_capacity);
        if (_rofTimer != null && rate_of_fire > 0)
        {
            _rofTimer.WaitTime = 60.0 / rate_of_fire;
        }

        if (_projectileEmitter != null)
        {
            _projectileEmitter.SetHitGroups(hit_groups);
            _projectileEmitter.SetDamage(damage);
        }
    }

    public override void _Process(double delta)
    {
        if (_turret != null)
        {
            var localTarget = _turret.ToLocal(_target);
            localTarget.Y = 0f;
            var angle = Vector3.Forward.SignedAngleTo(localTarget, Vector3.Up);
            var rotation = _turret.Rotation;
            rotation.Y += angle * Mathf.Clamp((float)delta * target_yaw_speed, 0f, 1f);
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
        if (_ammo <= 0)
        {
            Reload();
            return;
        }

        _ammo--;
        _projectileEmitter?.MakeShot();
        _sound?.Play();

        if (_ammo == 0)
        {
            Reload();
        }
    }

    public void Reload()
    {
        _ammo = 0;
        if (_mag != null)
        {
            _mag.Visible = false;
        }
        _reloadSound?.Play();
        _reloadTimer?.Start();
    }

    public void SetHitGroups(string[] groups)
    {
        hit_groups = groups;
        _projectileEmitter?.SetHitGroups(groups);
    }

    public void set_target(Vector3 target) => SetTarget(target);

    public void set_target(Vector3 target, float weight) => SetTarget(target, weight);

    public float angle_to(Vector3 point) => AngleTo(point);

    public void hold_trigger() => HoldTrigger();

    public void shoot() => Shoot();

    public void reload() => Reload();

    public void do_projectile_emitter() => _projectileEmitter?.MakeShot();

    public void set_hit_groups(string[] groups) => SetHitGroups(groups);

    public void _on_timer_timeout() => _canShoot = _ammo > 0;

    public void _on_reload_timer_timeout()
    {
        _ammo = Mathf.Max(1, mag_capacity);
        if (_mag != null)
        {
            _mag.Visible = true;
        }
        _canShoot = true;
    }
}
