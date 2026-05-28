using Godot;

public partial class BalloonTarget : RigidBody3D
{
    [Export] public float hp = 100f;

    private GpuParticles3D? _particles;

    public override void _Ready()
    {
        _particles = GetNodeOrNull<GpuParticles3D>("particles");
    }

    public void Hit(float damage)
    {
        hp -= damage;
        if (hp <= 0f)
        {
            GravityScale = 1f;
            if (_particles != null)
            {
                _particles.Emitting = true;
            }
        }
    }

    public void hit(float damage) => Hit(damage);
}
