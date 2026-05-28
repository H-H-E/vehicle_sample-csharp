using Godot;
using System.Collections.Generic;

[GlobalClass]
public partial class HitScan : Node3D
{
    [Export] public PackedScene hole_decal = GD.Load<PackedScene>("res://weapons/effects/bullet_hole.tscn");
    [Export] public int fire_range = 300;
    [Export] public float impulse_multiplier = 5f;
    [Export] public float deviation = 0.03f;
    [Export] public int damage = 5;
    [Export] public string[] hit_groups = System.Array.Empty<string>();

    private readonly List<Node> _parents = new();
    private readonly RandomNumberGenerator _rng = new();
    private RayCast3D? _bulletRay;

    public override void _Ready()
    {
        _rng.Randomize();
        _bulletRay = GetNodeOrNull<RayCast3D>("RayCast3D");
        CacheParents();
    }

    public void MakeShot()
    {
        if (_bulletRay == null)
        {
            return;
        }

        var angle = _rng.RandfRange(0f, Mathf.Pi);
        var spread = (float)_rng.Randfn(0.0, deviation);
        var bulletDirection = -_bulletRay.GlobalTransform.Basis.Z;
        var spreadVector = new Vector3(spread, 0f, 0f).Rotated(bulletDirection, angle);
        bulletDirection = (bulletDirection + spreadVector).Normalized();

        var origin = _bulletRay.GlobalPosition;
        var query = PhysicsRayQueryParameters3D.Create(origin, origin + bulletDirection * fire_range);
        var collision = _bulletRay.GetWorld3D().DirectSpaceState.IntersectRay(query);
        if (collision.Count == 0)
        {
            return;
        }

        var collider = collision["collider"].AsGodotObject() as Node3D;
        if (collider == null)
        {
            return;
        }

        var collisionPoint = collision["position"].AsVector3();
        var collisionNormal = collision["normal"].AsVector3();
        SpawnBulletHole(collider, collisionPoint, collisionNormal);
        ApplyHit(collider, collisionPoint, bulletDirection);
    }

    public void SetHitGroups(string[] groups) => hit_groups = groups;

    public void SetDeviation(float newDeviation) => deviation = Mathf.Max(0f, newDeviation);

    public void SetDamage(int newDamage) => damage = Mathf.Max(0, newDamage);

    public void SetImpulseMultiplier(float newImpulseMultiplier) => impulse_multiplier = Mathf.Max(0f, newImpulseMultiplier);

    private void CacheParents()
    {
        _parents.Clear();
        var current = GetParentNode3D();
        while (current != null && current is not RigidBody3D and not CharacterBody3D)
        {
            current = current.GetParentNode3D();
        }

        while (current is RigidBody3D or CharacterBody3D)
        {
            _parents.Add(current);
            current = current.GetParentNode3D();
        }
    }

    private void SpawnBulletHole(Node3D collider, Vector3 collisionPoint, Vector3 collisionNormal)
    {
        if (hole_decal.Instantiate() is not Node3D hole)
        {
            return;
        }

        collider.AddChild(hole);
        hole.GlobalPosition = collisionPoint;

        if (Vector3.Down.IsEqualApprox(collisionNormal))
        {
            hole.RotationDegrees = new Vector3(90f, hole.RotationDegrees.Y, hole.RotationDegrees.Z);
        }
        else if (!Vector3.Up.IsEqualApprox(collisionNormal))
        {
            hole.LookAt(collisionPoint - collisionNormal, Vector3.Up);
        }
    }

    private void ApplyHit(Node3D collider, Vector3 collisionPoint, Vector3 bulletDirection)
    {
        if (_parents.Contains(collider))
        {
            return;
        }

        var parentBody = GetParent();
        var initialCollider = collider;
        var current = collider;
        var damaged = false;

        while (!damaged && current is RigidBody3D or CharacterBody3D)
        {
            foreach (var group in hit_groups)
            {
                if (current.IsInGroup(group) && current != parentBody && current.HasMethod("hit"))
                {
                    current.Call("hit", damage);
                    damaged = true;
                    break;
                }
            }

            current = current.GetParentNode3D();
            if (current == null)
            {
                break;
            }
        }

        if (!damaged && impulse_multiplier > 0f && initialCollider is RigidBody3D body && initialCollider != parentBody)
        {
            body.ApplyImpulse(bulletDirection * impulse_multiplier, collisionPoint);
        }
    }

    public void make_shot() => MakeShot();

    public void set_hit_groups(string[] groups) => SetHitGroups(groups);

    public void set_deviation(float newDeviation) => SetDeviation(newDeviation);

    public void set_damage(int newDamage) => SetDamage(newDamage);

    public void set_impulse_multiplier(float newImpulseMultiplier) => SetImpulseMultiplier(newImpulseMultiplier);

    public void _on_ready() => CacheParents();
}
