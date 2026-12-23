using Godot;
using HeroQuest.Core;
using HeroQuest.Player;

namespace HeroQuest.UI;

/// <summary>An independent idle pose, including when the hero is climbing, swimming or mid-swing.</summary>
public partial class SatchelPortrait : Control
{
    public PlayerController Hero { get; init; }
    private const float InitialElevation = .12f;
    // Look past the raised torch so the flame doesn't obscure the face.
    private float Front => Hero.TorchOut ? .34f : -.32f;
    private float _yaw, _elevation = InitialElevation;
    private Camera3D _camera;
    private PlayerAnimator _animator;
    private GradientTexture2D _backdrop;
    private bool _dragging, _pad;

    public override void _Ready()
    {
        MouseDefaultCursorShape = CursorShape.Drag;
        ClipContents = true;
        _backdrop = new GradientTexture2D
        {
            Width = 330, Height = 520, Fill = GradientTexture2D.FillEnum.Radial,
            FillFrom = new Vector2(.5f, .37f), FillTo = new Vector2(1.13f, .75f),
            Gradient = new Gradient { Colors = new[] { new Color("46757a"), new Color("122332") } },
        };
        var view = GD.Load<PackedScene>("res://scenes/SatchelStudio.tscn").Instantiate<SubViewport>();
        AddChild(view);
        _animator = view.GetNode<PlayerAnimator>("Animator");
        _camera = view.GetNode<Camera3D>("Orbit");
        _animator.Torch.Forward = Vector3.Back;
        _yaw = Front;
        _pad = Keys.Pad;
        Equip();
        AddChild(new TextureRect
        {
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, Texture = view.GetTexture(), Size = Size,
            MouseFilter = MouseFilterEnum.Ignore,
        });
    }

    public void Equip()
    {
        _animator.SetWeapon(Hero.Weapon, Hero.Drawn, Hero.WeaponAway);
        _animator.SetTorch(Hero.TorchOut);
        _animator.Torch.Light(Hero.TorchLit);
        Frame();
    }

    private void Frame()
    {
        // Frame the reach of each idle pose. Following the moving blade itself would
        // make the camera bob with the hero's breathing.
        var right = Vector3.Right.Rotated(Vector3.Up, _yaw);
        var (height, reach) = (Hero.Weapon.Id, Hero.Drawn && !Hero.WeaponAway) switch
        {
            (WeaponId.Greatsword, true) => (2.74f, new Vector3(-.24f, 0, -.85f)),
            (WeaponId.Spear, true) => (2.92f, Vector3.Zero),
            (WeaponId.Spear, false) when !Hero.WeaponAway => (3.18f, Vector3.Zero),
            (WeaponId.Sword, true) => (2.32f, new Vector3(-.91f, 0, .64f)),
            (WeaponId.Axe, true) => (2.32f, new Vector3(-.88f, 0, .57f)),
            (WeaponId.Bow, true) => (2.32f, new Vector3(.89f, 0, -.16f)),
            _ => (2.32f, Vector3.Zero),
        };
        float side = right.Dot(reach), aspect = Size.X / Size.Y;
        if (Hero.TorchOut) height = Mathf.Max(height, 2.58f);
        _camera.Size = Mathf.Max(height, (Mathf.Abs(side) + .82f) / aspect);
        float margin = _camera.Size * aspect * .5f - .085f;
        var target = Vector3.Up * (_camera.Size * .39f) + right * (side - Mathf.Clamp(side, -margin, margin));
        var offset = Vector3.Back.Rotated(Vector3.Right, -_elevation).Rotated(Vector3.Up, _yaw);
        _camera.LookAtFromPosition(target + offset * 4.5f, target);
        QueueRedraw();
    }

    private void Orbit(Vector2 turn)
    {
        _yaw = Mathf.Wrap(_yaw - turn.X, -Mathf.Pi, Mathf.Pi);
        _elevation = Mathf.Clamp(_elevation + turn.Y, .045f, .53f);
        Frame();
    }

    public override void _GuiInput(InputEvent e)
    {
        if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left } click)
        {
            if (_pad) { _pad = false; QueueRedraw(); }
            _dragging = click.Pressed;
            if (click.DoubleClick)
            {
                (_yaw, _elevation) = (Front, InitialElevation);
                Frame();
            }
            AcceptEvent();
        }
        else if (_dragging && e is InputEventMouseMotion motion)
        {
            Orbit(motion.Relative * new Vector2(.014f, .006f));
            AcceptEvent();
        }
    }

    public override void _Process(double delta)
    {
        var stick = Input.GetVector(GameInput.LookLeft, GameInput.LookRight, GameInput.LookUp, GameInput.LookDown);
        if (stick.IsZeroApprox()) return;
        _pad = true;
        Orbit(stick * new Vector2(2.8f, 1.2f) * (float)delta);
    }

    public override void _Draw()
    {
        DrawTextureRect(_backdrop, new Rect2(Vector2.Zero, Size), false);
        var gold = new Color("ffe2a1");
        var center = new Vector2(Size.X * .5f, Size.Y * .39f);
        DrawCircle(center, 142f, new Color(gold, .17f), false, 1f, true);
        DrawCircle(center, 148f, new Color(gold, .17f), false, 1f, true);
        var feet = _camera.UnprojectPosition(Vector3.Zero) * Size / (Vector2)_camera.GetViewport().GetVisibleRect().Size;
        DrawSetTransform(feet, 0f, new Vector2(1f, .1f + _elevation * .6f));
        DrawCircle(Vector2.Zero, 92f, new Color("07172666"), true, -1f, true);
        DrawCircle(Vector2.Zero, 71f, new Color("07172677"), true, -1f, true);
        DrawSetTransform(Vector2.Zero);
        DrawString(ThemeDB.FallbackFont, new Vector2(0, Size.Y - 14f), Lang.T(_pad ? "Right stick to rotate" : "Drag to rotate"),
            HorizontalAlignment.Center, Size.X, 15, new Color(gold, .91f));
    }
}
