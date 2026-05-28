using Godot;

[GlobalClass]
public partial class GameCar : VehicleBody3D
{
    public enum LifeState
    {
        Alive,
        Destroyed
    }

    [Export] public int health = 100;

    public LifeState State { get; protected set; } = LifeState.Alive;
    public float CurrentSpeedMps { get; protected set; }

    public override void _PhysicsProcess(double delta)
    {
        CurrentSpeedMps = Mathf.Round(LinearVelocity.Length());

        if (State == LifeState.Alive)
        {
            PhysicsProcessAlive(delta);
        }
        else
        {
            PhysicsProcessDestroyed(delta);
        }
    }

    public virtual void Hit(int damage)
    {
        var wasDestroyed = IsDestroyed();
        health = Mathf.Max(0, health - Mathf.Max(0, damage));

        if (!wasDestroyed && IsDestroyed())
        {
            State = LifeState.Destroyed;
            OnDestroyed();
        }
    }

    public bool IsDestroyed() => health <= 0;

    protected virtual void OnDestroyed()
    {
    }

    protected virtual void PhysicsProcessAlive(double delta)
    {
    }

    protected virtual void PhysicsProcessDestroyed(double delta)
    {
    }

    public void hit(int damage) => Hit(damage);

    public bool is_destroyed() => IsDestroyed();
}
