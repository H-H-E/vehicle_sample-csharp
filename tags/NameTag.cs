using Godot;

[Tool]
public partial class NameTag : Sprite3D
{
    [Export] public string text = "Rock";
    [Export] public Color color = Colors.White;

    private Label? _label;

    public override void _Ready()
    {
        _label = GetNodeOrNull<Label>("SubViewport/Label");
        ApplyText();
    }

    public override void _Process(double delta)
    {
        ApplyText();
    }

    private void ApplyText()
    {
        _label ??= GetNodeOrNull<Label>("SubViewport/Label");
        if (_label == null)
        {
            return;
        }

        _label.Text = text;
        _label.LabelSettings ??= new LabelSettings();
        _label.LabelSettings.FontColor = color;
    }
}
