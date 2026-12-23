using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.Player;

namespace HeroQuest.World;

/// <summary>Something to eat that lies on the ground or grows there. A small glint gives it away.</summary>
public partial class Forage : Node3D, IUsable
{
    [Export] public string Id = "apple";
    /// <summary>Set for places where it grows again: the hour of the harvest is kept under this name.</summary>
    public string Key = "";

    public string Prompt => Lang.T("Take   {0}", Items.Of(Id).Name);
    public Vector3 Spot => GlobalPosition;
    public float Range => 1.55f;

    private static Mesh _star;
    private MeshInstance3D _glint;
    private float _time;

    /// <summary>Puts something down here. It looks for the ground itself.</summary>
    public static Forage Lay(Node parent, string id, Vector3 at)
    {
        var thing = new Forage { Id = id };
        parent.AddChild(thing);
        var space = thing.GetWorld3D().DirectSpaceState;
        var hit = space.IntersectRay(PhysicsRayQueryParameters3D.Create(at + Vector3.Up * 1.2f, at + Vector3.Down * 4f, Layers.World));
        thing.GlobalPosition = hit.Count > 0 ? (Vector3)hit["position"] : at;
        return thing;
    }

    public override void _Ready()
    {
        AddToGroup(IUsable.Group);
        AddToGroup("forage");
        var model = ItemModels.Make(Id);
        model.Scale = Vector3.One * 1.55f;
        model.Rotation = new Vector3(0, GD.Randf() * Mathf.Tau, 0);
        AddChild(model);
        _star ??= Star();
        AddChild(_glint = new MeshInstance3D { Mesh = _star, Position = Vector3.Up * .34f, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityRangeEnd = 26f });
        _time = GD.Randf() * 3f;
    }

    private static Mesh Star()
    {
        var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        for (int i = 0; i < 4; i++)
        {
            var d = Vector2.Up.Rotated(i * Mathf.Pi / 2f) * .13f;
            var n = d.Orthogonal() * .14f;
            foreach (var p in new[] { d, n, -n }) tool.AddVertex(new Vector3(p.X, p.Y, 0));
        }
        tool.SetMaterial(new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color("fff4cf"), BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled, BillboardKeepScale = true, CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        });
        return tool.Commit();
    }

    public override void _Process(double delta)
    {
        _time += (float)delta;
        float t = _time % 2.7f / .55f;
        _glint.Visible = t < 1f;
        if (t < 1f) _glint.Scale = Vector3.One * Mathf.Sin(t * Mathf.Pi);
    }

    public bool CanUse(PlayerController hero) => true;

    public void Use(PlayerController hero)
    {
        if (Satchel.Add(Id) == 0)
        {
            hero.Remark(Satchel.Count(Id) > 0 ? "I carry enough of these." : "My satchel has no room for another kind.");
            return;
        }
        if (Key != "") GameState.Taken[Key] = GameState.Now;
        Sfx.Play("item_take", GlobalPosition);
        RemoveFromGroup(IUsable.Group);
        SetProcess(false);
        _glint.Visible = false;
        var up = CreateTween();
        up.TweenProperty(this, "global_position", hero.GlobalPosition + Vector3.Up * 1.1f, .2f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        up.Parallel().TweenProperty(this, "scale", Vector3.One * .15f, .2f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        up.TweenCallback(Callable.From(QueueFree));
    }
}
