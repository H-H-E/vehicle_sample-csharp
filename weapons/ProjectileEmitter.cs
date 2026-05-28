using Godot;
using System.Collections.Generic;

[GlobalClass]
public partial class ProjectileEmitter : Node3D
{
    [Export] public int damage = 5;
    [Export] public float speed = 70f;
    [Export] public float deviation = 0.03f;
    [Export] public int projectile_velocity = 40;
    [Export] public string[] hit_groups = { "Players", "Enemies", "Objects", "Breakable" };

    private readonly PackedScene _projectileScene = GD.Load<PackedScene>("res://weapons/bullet.tscn");
    private readonly List<RigidBody3D> _spawned = new();
    private Marker3D? _marker;
    private int _shotCount;

    public override void _Ready()
    {
        _marker = GetNodeOrNull<Marker3D>("Marker3D");
    }

    public void MakeShot()
    {
        _shotCount++;
        if (_projectileScene.Instantiate() is not RigidBody3D projectile)
        {
            return;
        }

        var origin = _marker?.GlobalPosition ?? GlobalPosition;
        var direction = _marker != null ? -_marker.GlobalTransform.Basis.Z : -GlobalTransform.Basis.Z;
        LaunchRigidBodyProjectile(origin + direction * 10f, projectile);
    }

    public void LaunchRigidBodyProjectile(Vector3 point, RigidBody3D projectile)
    {
        AddChild(projectile);
        _spawned.Add(projectile);
        projectile.BodyEntered += body => OnProjectileBodyEntered(body, projectile);

        var direction = (point - GlobalPosition).Normalized();
        projectile.SetAsTopLevel(true);
        projectile.LinearVelocity = direction * Mathf.Max(speed, projectile_velocity);
    }

    private void OnProjectileBodyEntered(Node body, RigidBody3D projectile)
    {
        projectile.QueueFree();
        Events.EmitExplosion(projectile.GlobalPosition, body as Node3D);
        _spawned.Remove(projectile);
    }

    public void SetHitGroups(string[] groups) => hit_groups = groups;

    public void SetDeviation(float newDeviation) => deviation = Mathf.Max(0f, newDeviation);

    public void SetDamage(int newDamage) => damage = Mathf.Max(0, newDamage);

    public void make_shot() => MakeShot();

    public void set_hit_groups(string[] groups) => SetHitGroups(groups);

    public void set_deviation(float newDeviation) => SetDeviation(newDeviation);

    public void set_damage(int newDamage) => SetDamage(newDamage);

    public void launch_rigid_body_projectile(Vector3 point, RigidBody3D projectile) =>
        LaunchRigidBodyProjectile(point, projectile);
}
