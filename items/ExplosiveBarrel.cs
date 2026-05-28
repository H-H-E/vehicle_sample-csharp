using Godot;

public partial class ExplosiveBarrel : RigidBody3D
{
    private HealthController? _controller;
    private Godot.Timer? _boomTimer;
    private GpuParticles3D? _fireParticles;
    private int _initialHealth;

    public override void _Ready()
    {
        _controller = GetNodeOrNull<HealthController>("HealthController");
        _boomTimer = GetNodeOrNull<Godot.Timer>("BoomTimer");
        _fireParticles = GetNodeOrNull<GpuParticles3D>("FireParticles");
        _initialHealth = _controller?.GetHealth() ?? 0;
    }

    public void Hit(int damage)
    {
        if (_controller == null)
        {
            return;
        }

        _controller.Hit(damage);
        if (_controller.IsDestroyed())
        {
            Events.EmitExplosion(GlobalPosition, null);
            QueueFree();
        }
        else if (_controller.GetHealth() <= _initialHealth / 2 && _boomTimer?.IsStopped() == true)
        {
            _fireParticles?.Show();
            _boomTimer.Start();
        }
    }

    public void hit(int damage) => Hit(damage);

    public void _on_boom_timer_timeout()
    {
        Events.EmitExplosion(GlobalPosition, null);
        QueueFree();
    }
}
