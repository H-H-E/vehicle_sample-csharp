using Godot;

public partial class Blast : Node3D
{
    public void Init(Vector3 position) => GlobalPosition = position;

    public void init(Vector3 position) => Init(position);

    public void _on_timer_timeout() => QueueFree();
}
