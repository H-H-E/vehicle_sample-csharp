using Godot;

public partial class CameraMovement : SpringArm3D
{
    [Export(PropertyHint.Range, "1,10,0.1")] public float smooth_speed = 2.5f;

    private Vector3 _direction = Vector3.Forward;

    public override void _PhysicsProcess(double delta)
    {
        if (GetParent() is not RigidBody3D body)
        {
            return;
        }

        var currentVelocity = body.LinearVelocity;
        currentVelocity.Y = 0;

        if (currentVelocity.LengthSquared() > 1f)
        {
            _direction = _direction.Lerp(-currentVelocity.Normalized(), smooth_speed * (float)delta);
        }

        GlobalTransform = new Transform3D(GetRotationFromDirection(_direction), GlobalTransform.Origin);
    }

    private static Basis GetRotationFromDirection(Vector3 lookDirection)
    {
        lookDirection = lookDirection.Normalized();
        return Basis.LookingAt(lookDirection, Vector3.Up);
    }
}
