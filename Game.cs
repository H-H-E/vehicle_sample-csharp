using Godot;

public partial class Game : Node3D
{
    private readonly PackedScene _droneScene = GD.Load<PackedScene>("res://mobs/enemy_drone.tscn");

    private GameState _gameState = GameState.Ready;
    private World? _world;
    private CanvasItem? _hud;
    private CanvasItem? _mainMenu;

    public override void _Ready()
    {
        _world = GetNodeOrNull<World>("world");
        _hud = GetNodeOrNull<CanvasItem>("HUD");
        _mainMenu = GetNodeOrNull<CanvasItem>("MainMenu");

        SetVisible(_hud, false);
        SetVisible(_mainMenu, true);
        GetTree().Paused = true;

        Events.Instance.SetGameState += SetState;
        Events.Instance.DroneDestroyed += DroneDestroyed;
    }

    public override void _Process(double delta)
    {
        if (!Input.IsActionJustPressed("ESC"))
        {
            return;
        }

        if (_gameState == GameState.Started)
        {
            Events.EmitSetGameState(GameState.Paused);
        }
        else if (_gameState == GameState.Paused)
        {
            Events.EmitSetGameState(GameState.Started);
        }
    }

    public void SetState(int stateValue)
    {
        _gameState = (GameState)stateValue;

        switch (_gameState)
        {
            case GameState.Ready:
                Input.MouseMode = Input.MouseModeEnum.Visible;
                GetTree().ReloadCurrentScene();
                break;
            case GameState.Paused:
                SetVisible(_hud, false);
                Input.MouseMode = Input.MouseModeEnum.Visible;
                GetTree().Paused = true;
                break;
            case GameState.Started:
                SetVisible(_hud, true);
                Input.MouseMode = Input.MouseModeEnum.Captured;
                GetTree().Paused = false;
                break;
        }
    }

    public Curve3D? GetTargetCurve(Node3D vehicle) => _world?.GetTargetCurve(vehicle);

    public Curve3D? get_target_curve(Node3D vehicle) => GetTargetCurve(vehicle);

    private void DroneDestroyed()
    {
        if (_world == null || _droneScene.Instantiate() is not Node3D drone)
        {
            return;
        }

        drone.GlobalPosition = new Vector3(0, 10, 0);
        drone.LookAt(drone.GlobalPosition + Vector3.Forward, Vector3.Up, true);
        _world.AddChild(drone);
    }

    private static void SetVisible(CanvasItem? item, bool visible)
    {
        if (item != null)
        {
            item.Visible = visible;
        }
    }
}
