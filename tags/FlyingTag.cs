using Godot;

public partial class FlyingTag : Label3D
{
    [Export] public float lifetime = 1f;

    public override void _Ready()
    {
        var timer = GetNodeOrNull<Godot.Timer>("Timer");
        if (timer != null)
        {
            timer.WaitTime = lifetime;
        }
    }

    public override void _Process(double delta)
    {
        GlobalTranslate(Vector3.Up * (float)delta);
    }

    public void _on_timer_timeout() => QueueFree();
}
