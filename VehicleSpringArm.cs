using Godot;

[GlobalClass]
public partial class VehicleSpringArm : SpringArm3D
{
    [Export(PropertyHint.Range, "0,1,0.01")] public float sensitivity = 0.25f;
    [Export] public float raise_up_speed = 20f;

    private Vector2 _mouseDelta = Vector2.Zero;
    private float _totalPitch;
    private Vector3 _direction = Vector3.Zero;
    private Vector3 _velocity = Vector3.Zero;
    private bool _constantAngle;

    private const float Acceleration = 30f;
    private const float Deceleration = -10f;
    private const float VelocityMultiplier = 4f;

    public override void _Input(InputEvent @event)
    {
        if (@event is InputEventMouseMotion motion)
        {
            _mouseDelta = motion.Relative;
        }
    }

    public override void _Process(double delta)
    {
        UpdateMouseLook((float)delta);
        UpdateMovement((float)delta);
    }

    private void UpdateMovement(float delta)
    {
        var offset = _direction.Normalized() * Acceleration * VelocityMultiplier * delta
            + _velocity.Normalized() * Deceleration * VelocityMultiplier * delta;

        if (_direction == Vector3.Zero && offset.LengthSquared() > _velocity.LengthSquared())
        {
            _velocity = Vector3.Zero;
        }
        else
        {
            _velocity = new Vector3(
                Mathf.Clamp(_velocity.X + offset.X, -VelocityMultiplier, VelocityMultiplier),
                Mathf.Clamp(_velocity.Y + offset.Y, -VelocityMultiplier, VelocityMultiplier),
                Mathf.Clamp(_velocity.Z + offset.Z, -VelocityMultiplier, VelocityMultiplier));
        }

        Translate(_velocity * delta);
    }

    private void UpdateMouseLook(float delta)
    {
        if (_constantAngle)
        {
            if (_totalPitch < 90f)
            {
                var degrees = Mathf.Min(90f - _totalPitch, raise_up_speed * delta);
                _totalPitch += degrees;
                RotateObjectLocal(Vector3.Right, Mathf.DegToRad(-degrees));
            }

            return;
        }

        if (Input.MouseMode != Input.MouseModeEnum.Captured)
        {
            return;
        }

        _mouseDelta *= sensitivity;
        var yaw = _mouseDelta.X;
        var pitch = Mathf.Clamp(_mouseDelta.Y, -90f - _totalPitch, 90f - _totalPitch);
        _mouseDelta = Vector2.Zero;
        _totalPitch += pitch;

        RotateY(Mathf.DegToRad(-yaw));
        RotateObjectLocal(Vector3.Right, Mathf.DegToRad(-pitch));
    }

    public void LookFromTop() => _constantAngle = true;

    public void look_from_top() => LookFromTop();
}
