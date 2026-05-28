using Godot;

[GlobalClass]
public partial class Events : Node
{
    [Signal]
    public delegate void PlayerSpeedEventHandler(double kmh);

    [Signal]
    public delegate void PlayerHealthEventHandler(int health);

    [Signal]
    public delegate void SetGameStateEventHandler(int state);

    [Signal]
    public delegate void ExplosionEventHandler(Vector3 position, Node3D? target);

    [Signal]
    public delegate void DroneDestroyedEventHandler();

    [Signal]
    public delegate void MissileTargetEventHandler(Vector3 target, Vector3 from);

    public static Events Instance
    {
        get
        {
            var tree = (SceneTree)Engine.GetMainLoop();
            return tree.Root.GetNode<Events>("Events");
        }
    }

    public static void EmitPlayerSpeed(double kmh) =>
        Instance.EmitSignal(SignalName.PlayerSpeed, kmh);

    public static void EmitPlayerHealth(int health) =>
        Instance.EmitSignal(SignalName.PlayerHealth, health);

    public static void EmitSetGameState(GameState state) =>
        Instance.EmitSignal(SignalName.SetGameState, (int)state);

    public static void EmitExplosion(Vector3 position, Node3D? target) =>
        Instance.EmitSignal(SignalName.Explosion, position, target!);

    public static void EmitDroneDestroyed() =>
        Instance.EmitSignal(SignalName.DroneDestroyed);

    public static void EmitMissileTarget(Vector3 target, Vector3 from) =>
        Instance.EmitSignal(SignalName.MissileTarget, target, from);
}
