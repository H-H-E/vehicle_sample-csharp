using Godot;

[GlobalClass]
public partial class HealthController : Node
{
    [Export] public int health = 100;

    public void Hit(int damage)
    {
        health = Mathf.Max(0, health - Mathf.Max(0, damage));
    }

    public bool IsDestroyed() => health <= 0;

    public int GetHealth() => health;

    public void hit(int damage) => Hit(damage);

    public bool is_destroyed() => IsDestroyed();

    public int get_health() => GetHealth();
}
