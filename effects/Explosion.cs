using Godot;
using System.Collections.Generic;

public partial class Explosion : Node3D
{
    private enum ExplosionMode
    {
        Sphere,
        Rays
    }

    private const float GoldenAngle = Mathf.Pi * (3f - 2.2360679f);
    private static readonly ExplosionMode Mode = ExplosionMode.Sphere;

    [Export] public float physical_strength = 1500f;
    [Export] public int damage = 150;
    [Export] public float base_damage_per_ray = 5f;
    [Export] public float radius = 5f;
    [Export] public int num_points = 250;
    [Export] public SpriteFrames? custom_sprite;

    private readonly List<RayCast3D> _rays = new();
    private readonly HashSet<ulong> _processed = new();
    private AnimatedSprite3D? _sprite;
    private GpuParticles3D? _smoke;
    private Area3D? _area;
    private bool _exploded;
    private float _damageDistance = 3.5f;

    public override void _Ready()
    {
        _sprite = GetNodeOrNull<AnimatedSprite3D>("AnimatedSprite3D");
        _smoke = GetNodeOrNull<GpuParticles3D>("Smoke");
        _area = GetNodeOrNull<Area3D>("Area3D");

        if (Mode == ExplosionMode.Sphere)
        {
            CreateRays();
        }
        else if (GetNodeOrNull<CollisionShape3D>("Area3D/CollisionShape3D")?.Shape is SphereShape3D sphere)
        {
            _damageDistance = sphere.Radius;
        }

        if (custom_sprite != null && _sprite != null)
        {
            _sprite.SpriteFrames = custom_sprite;
        }

        _sprite?.Play("default");
        if (_smoke != null)
        {
            _smoke.Emitting = true;
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        if (Mode == ExplosionMode.Rays)
        {
            if (!_exploded)
            {
                ExplodeByRays();
                _exploded = true;
            }

            return;
        }

        if (_area == null)
        {
            return;
        }

        foreach (var body in _area.GetOverlappingBodies())
        {
            var id = body.GetInstanceId();
            if (!_processed.Add(id))
            {
                continue;
            }

            if (body is RigidBody3D rigidBody)
            {
                var distance = rigidBody.GlobalPosition - GlobalPosition;
                var impact = physical_strength / (distance.Length() + 0.1f);
                rigidBody.ApplyCentralImpulse(distance.Normalized() * impact);
            }

            if (body.HasMethod("hit"))
            {
                body.Call("hit", damage);
            }
        }
    }

    public void Init(Vector3 position) => GlobalPosition = position;

    private void CreateRays()
    {
        foreach (var point in GetSpherePoints())
        {
            var ray = new RayCast3D
            {
                TargetPosition = point,
                Enabled = false,
                ExcludeParent = true
            };
            AddChild(ray);
            _rays.Add(ray);
        }
    }

    private IEnumerable<Vector3> GetSpherePoints()
    {
        var safePoints = Mathf.Max(1, num_points);
        for (var point = 0; point < safePoints; point++)
        {
            var y = 1f - point / (safePoints - 1f) * 2f;
            var r = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y));
            var angle = GoldenAngle * point;
            yield return new Vector3(Mathf.Cos(angle) * r, y, Mathf.Sin(angle) * r) * radius;
        }
    }

    private void ExplodeByRays()
    {
        foreach (var ray in _rays)
        {
            ray.Enabled = true;
            ray.ForceRaycastUpdate();

            if (!ray.IsColliding())
            {
                continue;
            }

            var collider = ray.GetCollider();
            if (collider is Node node && node.HasMethod("take_damage"))
            {
                node.Call("take_damage", CalculateDamage(ray.GetCollisionPoint()));
            }

            if (collider is RigidBody3D body)
            {
                var collisionPoint = ray.GetCollisionPoint();
                var distance = collisionPoint - GlobalPosition;
                var impact = physical_strength / (Mathf.Max(1, num_points) * (distance.Length() + 0.1f));
                body.ApplyImpulse(distance.Normalized() * impact, collisionPoint);
            }
        }
    }

    private float CalculateDamage(Vector3 collisionPoint)
    {
        var distance = GlobalPosition.DistanceTo(collisionPoint);
        return Mathf.Max(0f, base_damage_per_ray * (_damageDistance - distance));
    }

    public void init(Vector3 position) => Init(position);

    public void _on_audio_stream_player_3d_finished()
    {
    }

    public void _on_animated_sprite_3d_animation_finished()
    {
        if (_sprite != null)
        {
            _sprite.Visible = false;
        }
    }

    public void _on_smoke_finished() => QueueFree();
}
