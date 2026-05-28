using Godot;

[Tool]
public partial class NameTagViewport : SubViewport
{
    private Label? _label;

    public override void _Ready()
    {
        _label = GetNodeOrNull<Label>("Label");
        ResizeToLabel();
    }

    public override void _Process(double delta)
    {
        ResizeToLabel();
    }

    private void ResizeToLabel()
    {
        _label ??= GetNodeOrNull<Label>("Label");
        if (_label != null)
        {
            var rectSize = _label.GetRect().Size;
            Size = new Vector2I(Mathf.CeilToInt(rectSize.X), Mathf.CeilToInt(rectSize.Y));
        }
    }
}
