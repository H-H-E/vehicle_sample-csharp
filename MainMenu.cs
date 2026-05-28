using Godot;

public partial class MainMenu : CanvasLayer
{
    private Control? _menu;
    private CanvasItem? _restartButton;
    private CanvasItem? _resumeButton;
    private CanvasItem? _startButton;

    public override void _Ready()
    {
        _menu = GetNodeOrNull<Control>("Menu");
        _restartButton = GetNodeOrNull<CanvasItem>("Menu/ControlContainer/RestartBtn");
        _resumeButton = GetNodeOrNull<CanvasItem>("Menu/ControlContainer/ResumeBtn");
        _startButton = GetNodeOrNull<CanvasItem>("Menu/ControlContainer/StartBtn");

        Events.Instance.SetGameState += SetState;
        ApplyState(GameState.Ready);
    }

    public void SetState(int state) => ApplyState((GameState)state);

    private void ApplyState(GameState state)
    {
        switch (state)
        {
            case GameState.Paused:
                SetVisible(_menu, true);
                SetVisible(_restartButton, true);
                SetVisible(_resumeButton, true);
                SetVisible(_startButton, false);
                break;
            case GameState.Started:
                SetVisible(_menu, false);
                break;
            case GameState.Ready:
                SetVisible(_menu, true);
                SetVisible(_restartButton, false);
                SetVisible(_resumeButton, false);
                SetVisible(_startButton, true);
                break;
        }
    }

    private static void SetVisible(CanvasItem? item, bool visible)
    {
        if (item != null)
        {
            item.Visible = visible;
        }
    }

    public void _on_start_btn_pressed() => Events.EmitSetGameState(GameState.Started);

    public void _on_resume_btn_pressed() => Events.EmitSetGameState(GameState.Started);

    public void _on_restart_btn_pressed() => Events.EmitSetGameState(GameState.Ready);

    public void _on_quit_btn_pressed() => GetTree().Quit();
}
