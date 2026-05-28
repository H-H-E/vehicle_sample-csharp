using Godot;
using System.Collections.Generic;

[GlobalClass]
public partial class CarController : RefCounted
{
    private enum DriveState
    {
        Forward,
        Back
    }

    private const float HighSpeedForwardDelta = 0.7f;
    private const int PreviousPointCount = 4;
    private const float PreviousPointDistance = 3f;
    private const ulong GoBackMilliseconds = 2500;
    private const ulong GoForwardMilliseconds = 2500;

    public float look_ahead = 30f;
    public int num_rays = 16;
    public float controller_height = 0.5f;
    public bool debug_draw;
    public Vector3 chosen_dir = Vector3.Forward;

    private readonly RigidBody3D _car;
    private readonly Node3D? _routeProvider;
    private readonly List<Vector3> _rayDirections = new();
    private readonly List<float> _interest = new();
    private readonly List<float> _danger = new();
    private readonly Vector3?[] _previousPoints = new Vector3?[PreviousPointCount];
    private readonly Godot.Collections.Array<Node> _colliders = new();

    private DriveState _state = DriveState.Forward;
    private int _previousPointIndex;
    private float _speedMps;
    private Vector3 _backDirection = Vector3.Back;
    private ulong _goBackTimestamp;
    private ulong _goForwardTimestamp;

    public CarController(RigidBody3D car, Node3D? routeProvider)
    {
        _car = car;
        _routeProvider = routeProvider;
        _car.ContactMonitor = true;
        _car.MaxContactsReported = 3;
        _car.BodyEntered += OnBodyEntered;
        _car.BodyExited += OnBodyExited;
        ResizeRayBuffers();
    }

    public void SetSpeed(float speedMps) => _speedMps = speedMps;

    public void set_speed(float speedMps) => SetSpeed(speedMps);

    public void CalculateDirection()
    {
        EnsureRayBuffers();
        StorePreviousPoint();
        UpdateDriveState();

        if (_state == DriveState.Back)
        {
            chosen_dir = _backDirection.Normalized();
            return;
        }

        SetInterest();
        SetDanger();
        ChooseDirection();
    }

    public void calculate_direction() => CalculateDirection();

    private void EnsureRayBuffers()
    {
        if (_rayDirections.Count != num_rays)
        {
            ResizeRayBuffers();
        }
    }

    private void ResizeRayBuffers()
    {
        _rayDirections.Clear();
        _interest.Clear();
        _danger.Clear();

        var safeRays = Mathf.Max(1, num_rays);
        for (var i = 0; i < safeRays; i++)
        {
            var angle = i * Mathf.Pi * 2f / safeRays;
            _rayDirections.Add(Vector3.Right.Rotated(Vector3.Up, angle));
            _interest.Add(0f);
            _danger.Add(0f);
        }
    }

    private void UpdateDriveState()
    {
        var now = Time.GetTicksMsec();

        if (_state == DriveState.Forward
            && _speedMps < 3f
            && _colliders.Count > 0
            && now - _goForwardTimestamp > GoForwardMilliseconds)
        {
            _state = DriveState.Back;
            _backDirection = chosen_dir.X < 0f ? new Vector3(1, 0, 1) : new Vector3(-1, 0, 1);
            _goBackTimestamp = now;
            _goForwardTimestamp = 0;
        }
        else if (_state == DriveState.Back && now - _goBackTimestamp > GoBackMilliseconds)
        {
            _state = DriveState.Forward;
            _goForwardTimestamp = now;
            _goBackTimestamp = 0;
        }
    }

    private void StorePreviousPoint()
    {
        var current = _previousPoints[_previousPointIndex];

        if (current == null)
        {
            _previousPoints[_previousPointIndex] = _car.GlobalPosition;
            return;
        }

        if (_car.GlobalPosition.DistanceTo(current.Value) >= PreviousPointDistance)
        {
            _previousPointIndex = (_previousPointIndex + 1) % PreviousPointCount;
            _previousPoints[_previousPointIndex] = _car.GlobalPosition;
        }

        if (debug_draw)
        {
            foreach (var point in _previousPoints)
            {
                if (point != null)
                {
                    DebugDrawCompat.DrawSphere(point.Value, 0.4f, Colors.DarkGreen);
                }
            }
        }
    }

    private void SetInterest()
    {
        var curve = GetTargetCurve();
        if (curve == null)
        {
            SetDefaultInterest();
            return;
        }

        var length = curve.GetBakedLength();
        if (length <= 0f)
        {
            SetDefaultInterest();
            return;
        }

        var offset = curve.GetClosestOffset(_car.GlobalPosition);
        var targetPoint = curve.SampleBaked(Mathf.PosMod(offset + look_ahead, length));

        if (debug_draw)
        {
            DebugDrawCompat.DrawSphere(targetPoint, 0.5f, Colors.Red);
        }

        var pathDirection = _car.ToLocal(targetPoint).Normalized();
        for (var i = 0; i < _rayDirections.Count; i++)
        {
            _interest[i] = Mathf.Max(0f, _rayDirections[i].Dot(pathDirection));
        }
    }

    private Curve3D? GetTargetCurve()
    {
        if (_routeProvider is World world)
        {
            return world.GetTargetCurve(_car);
        }

        if (_routeProvider is Game game)
        {
            return game.GetTargetCurve(_car);
        }

        if (_routeProvider?.HasMethod("get_target_curve") == true)
        {
            return _routeProvider.Call("get_target_curve", _car).As<Curve3D>();
        }

        return null;
    }

    private void SetDefaultInterest()
    {
        var multiplier = 1f - HighSpeedForwardDelta;
        for (var i = 0; i < _rayDirections.Count; i++)
        {
            var dot = _rayDirections[i].Dot(Vector3.Forward) * multiplier;
            _interest[i] = Mathf.Clamp(dot + HighSpeedForwardDelta, 0f, 1f);
        }
    }

    private void SetDanger()
    {
        var spaceState = _car.GetWorld3D().DirectSpaceState;
        var origin = _car.GlobalPosition + Vector3.Up * controller_height;

        for (var i = 0; i < _rayDirections.Count; i++)
        {
            var localDirection = new Vector3(
                _rayDirections[i].X * look_ahead,
                controller_height,
                _rayDirections[i].Z * look_ahead);
            var target = _car.ToGlobal(localDirection);
            var query = PhysicsRayQueryParameters3D.Create(origin, target);
            var result = spaceState.IntersectRay(query);

            if (result.Count > 0)
            {
                var hitPosition = result["position"].AsVector3();
                var distanceRatio = hitPosition.DistanceTo(_car.GlobalPosition) / Mathf.Max(look_ahead, 0.001f);
                _danger[i] = 1f - Mathf.Clamp(distanceRatio, 0f, 1f);

                if (debug_draw)
                {
                    DebugDrawCompat.DrawLineHit(origin, target, hitPosition, true, 0.5f, Colors.Green, Colors.Red);
                }
            }
            else
            {
                _danger[i] = 0f;
                if (debug_draw)
                {
                    DebugDrawCompat.DrawLine(origin, target, Colors.Green);
                }
            }
        }
    }

    private void ChooseDirection()
    {
        chosen_dir = Vector3.Zero;

        for (var i = 0; i < _rayDirections.Count; i++)
        {
            _interest[i] *= 1f - _danger[i];
            chosen_dir += _rayDirections[i] * _interest[i];
        }

        chosen_dir.Z = Mathf.Min(-0.5f, chosen_dir.Z);
        chosen_dir = chosen_dir.LengthSquared() > 0.001f ? chosen_dir.Normalized() : Vector3.Forward;
    }

    private void OnBodyEntered(Node body)
    {
        if (body is StaticBody3D or CsgPolygon3D)
        {
            _colliders.Add(body);
        }
    }

    private void OnBodyExited(Node body)
    {
        if (body is StaticBody3D or CsgPolygon3D)
        {
            _colliders.Remove(body);
        }
    }
}
