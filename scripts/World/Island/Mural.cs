using Godot;
using HeroQuest.Audio;
using HeroQuest.Core;
using HeroQuest.Dungeon;
using HeroQuest.Player;

namespace HeroQuest.World.Island;

/// <summary>
/// The painting that somebody has struck off the wall behind the falling river. Its three missing pieces fit back
/// in, in any order. Whoever completes it sees what happened whenever one of the lights went out.
/// </summary>
public partial class Mural : Node3D, IUsable
{
    public readonly MeshInstance3D[] Pieces = new MeshInstance3D[3];

    public string Prompt => "Set the piece in";
    public Vector3 Spot => GlobalPosition;
    public float Range => 2.3f;
    public int Placed { get; private set; }

    private static string Mark(int i) => $"mural_{i + 1}";

    public override void _Ready()
    {
        AddToGroup(IUsable.Group);
        for (int i = 0; i < 3; i++)
        {
            Pieces[i].Visible = GameState.Done.Contains(Mark(i));
            AddChild(Pieces[i]);
            if (Pieces[i].Visible) Placed++;
        }
    }

    private static int Carried()
    {
        for (int i = 0; i < 3; i++) if (Satchel.Count($"shard_{i + 1}") > 0) return i;
        return -1;
    }

    public bool CanUse(PlayerController hero) => Carried() >= 0;

    public void Use(PlayerController hero)
    {
        int i = Carried();
        if (i < 0 || !Satchel.Remove($"shard_{i + 1}")) return;
        GameState.Done.Add(Mark(i));
        Placed++;
        var piece = Pieces[i];
        piece.Visible = true;
        // It slides the last hand's breadth into its place.
        var rest = piece.Position;
        piece.Position = rest + piece.Basis.Y * .35f;
        var tween = CreateTween();
        tween.TweenProperty(piece, "position", rest, .5f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        tween.TweenCallback(Callable.From(() =>
        {
            Sfx.Play("stone_stop", piece.GlobalPosition, -4f, 1.4f);
            Fx.Dust(GetParent(), piece.GlobalPosition, .5f);
            if (Placed < 3) hero.Remark(Placed == 1 ? "It fits. Two pieces are still missing." : "One piece is still missing.");
            else Whole(hero);
        }));
    }

    private void Whole(PlayerController hero)
    {
        Music.Sting("solved");
        hero.Remark("Five lights, four, three, two, one. And every time the dark had grown.");
        var wait = CreateTween();
        wait.TweenInterval(3.4f);
        wait.TweenCallback(Callable.From(() => { if (hero.Hearts > 0) hero.Find("breath_vessel"); }));
    }
}
