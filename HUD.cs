using Godot;

public partial class HUD : CanvasLayer
{
    private Label? _info;
    private Label? _fps;
    private Label? _health;
    private CanvasItem? _crosshair;
    private CanvasItem? _gameOver;

    public override void _Ready()
    {
        _info = GetNodeOrNull<Label>("Info");
        _fps = GetNodeOrNull<Label>("FPS");
        _health = GetNodeOrNull<Label>("Health");
        _crosshair = GetNodeOrNull<CanvasItem>("Crosshair");
        _gameOver = GetNodeOrNull<CanvasItem>("GameOver");

        Events.Instance.PlayerSpeed += SetSpeed;
        Events.Instance.PlayerHealth += SetHealth;

        if (_crosshair != null)
        {
            _crosshair.Visible = true;
        }

        if (_gameOver != null)
        {
            _gameOver.Visible = false;
        }
    }

    public void SetSpeed(double kmh)
    {
        if (_info != null)
        {
            _info.Text = $"{Mathf.Round(kmh):000}km/h";
        }

        if (_fps != null)
        {
            _fps.Text = $"FPS {Engine.GetFramesPerSecond()}";
        }
    }

    public void SetHealth(int health)
    {
        if (_health != null)
        {
            _health.Text = $"HP: {health:000}";
        }

        if (health <= 0)
        {
            if (_crosshair != null)
            {
                _crosshair.Visible = false;
            }

            if (_gameOver != null)
            {
                _gameOver.Visible = true;
            }
        }
    }

    public void set_speed(double kmh) => SetSpeed(kmh);

    public void set_health(int health) => SetHealth(health);
}
