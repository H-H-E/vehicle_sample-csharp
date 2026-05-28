using Godot;

public partial class MissileSmoke : CpuParticles3D
{
    private Timer? _timer;

    public override void _Ready()
    {
        _timer = GetNodeOrNull<Timer>("Timer");
    }

    public void StopEmitting()
    {
        Emitting = false;
        _timer?.Start();
    }

    public void stop_emitting() => StopEmitting();

    public void _on_timer_timeout() => QueueFree();
}
