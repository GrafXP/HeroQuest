using Godot;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.Player;

namespace HeroQuest.World;

/// <summary>
/// A tool, a key or another thing that exists only once. Taking it is a moment of its own. It is gone when the hero
/// already owns it, or has taken it from here before. The gift of a dungeon has a mark of its own and waits for everyone.
/// </summary>
public partial class Keepsake : Node3D, IUsable
{
    [Export] public string Id = "torch";
    /// <summary>Metres above this node.</summary>
    [Export] public float Lift = .9f;
    /// <summary>It turns slowly in the light. Otherwise it lies where it is.</summary>
    [Export] public bool Floats = true;
    /// <summary>For the gift of a dungeon: the event of taking it here. It waits until then, even for a hero who owns one already.</summary>
    [Export] public string Event = "";

    public string Prompt => Lang.T("Take   {0}", Items.Of(Id).Name);
    public Vector3 Spot => GlobalPosition;
    public float Range => 1.9f;
    private string Mark => Event != "" ? Event : "took_" + Id;
    private Node3D _model;
    private float _time;

    public override void _Ready()
    {
        if (Event == "" && Items.Of(Id).Shelf == Shelf.Arms ? Satchel.Has(Id) : GameState.Done.Contains(Mark))
        {
            SetProcess(false);
            QueueFree();
            return;
        }
        AddToGroup(IUsable.Group);
        _model = ItemModels.Make(Id);
        _model.Position = Vector3.Up * Lift;
        AddChild(_model);
        VaultKit.Light(this, Vector3.Up * (Lift + .5f), new Color("ffe2a1"), 4.5f, 1.3f);
        SetProcess(Floats);
    }

    public override void _Process(double delta)
    {
        _time += (float)delta;
        _model.Rotation = new Vector3(0, _time * .8f, 0);
        _model.Position = Vector3.Up * (Lift + .05f * Mathf.Sin(_time * 1.8f));
    }

    public bool CanUse(PlayerController hero) => true;

    public void Use(PlayerController hero)
    {
        GameState.Finish(Mark);
        hero.Find(Id);
        QueueFree();
    }
}
