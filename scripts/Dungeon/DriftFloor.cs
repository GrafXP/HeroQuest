using System.Collections.Generic;
using System.Linq;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;
using HeroQuest.Core;

namespace HeroQuest.Dungeon;

/// <summary>
/// Sliding-stone puzzle. A struck drift stone glides away from the blade until something stops it:
/// the rim, a stump or another stone. A stone resting on every plate opens the gate. In the belfry
/// some stumps only stand in one hour.
/// Cells are (column, row) with +X and +Z; the node sits at the centre of the grid.
/// </summary>
public partial class DriftFloor : Node3D
{
    [Export] public int Cells = 7;
    [Export] public float CellSize = 2f;
    [Export] public Vector2[] Stumps = System.Array.Empty<Vector2>();
    [Export] public Vector2[] Stones = System.Array.Empty<Vector2>();
    [Export] public Vector2[] Plates = System.Array.Empty<Vector2>();
    /// <summary>Stumps that rise from the floor in one hour only.</summary>
    [Export] public Vector2[] DuskStumps = System.Array.Empty<Vector2>();
    [Export] public Vector2[] DawnStumps = System.Array.Empty<Vector2>();
    [Export] public Vector2[] NoonStumps = System.Array.Empty<Vector2>();
    [Export] public Vector3 ResetAt = new(9, 0, 6);
    [Export] public NodePath Gate;

    public bool Solved { get; private set; }
    private readonly List<DriftStone> _stones = new();
    private readonly List<ShaderMaterial> _plateGlow = new();

    private sealed class HourStump
    {
        public Vector2I Cell;
        public Hour Hour;
        public AnimatableBody3D Body;
        public ShaderMaterial Glow;
        public bool Up;
        public float Rise;
    }

    private const float Sunk = 1.62f;
    private readonly List<HourStump> _hourStumps = new();

    public Vector3 CellCenter(Vector2I cell) => new((cell.X - (Cells - 1) / 2f) * CellSize, 0, (cell.Y - (Cells - 1) / 2f) * CellSize);
    public Vector2I StoneCell(int index) => _stones[index].Cell;
    public bool Settled => _stones.All(s => !s.Moving);

    public override void _Ready()
    {
        var line = new StandardMaterial3D { AlbedoColor = new Color("8a6428"), Roughness = 1f };
        float half = Cells * CellSize / 2f;
        for (int i = 0; i <= Cells; i++)
        {
            bool rim = i == 0 || i == Cells;
            float at = i * CellSize - half, width = rim ? .16f : .035f;
            foreach (bool across in new[] { true, false })
                AddChild(new MeshInstance3D
                {
                    Mesh = new BoxMesh { Size = across ? new(2 * half + .16f, .02f, width) : new(width, .02f, 2 * half + .16f), Material = line },
                    Position = across ? new(0, .008f, at) : new(at, .008f, 0),
                    CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                });
        }
        foreach (var cell in Stumps)
        {
            var stump = new StaticBody3D { Position = CellCenter((Vector2I)cell), CollisionLayer = Layers.World, CollisionMask = 0 };
            stump.AddToGroup("noclimb");
            AddChild(stump);
            VaultKit.Make("ColumnBase", stump);
            var shaft = VaultKit.Make("ColumnShaft", stump, Vector3.Up);
            shaft.Scale = new Vector3(1, .7f + .5f * (((int)cell.X * 3 + (int)cell.Y) % 3), 1);
            VaultKit.Cylinder(stump, .78f, 1.6f);
        }
        foreach (var (hour, cells) in new[] { (Hour.Dusk, DuskStumps), (Hour.Dawn, DawnStumps), (Hour.Noon, NoonStumps) })
            foreach (var cell in cells)
                Plant((Vector2I)cell, hour);
        foreach (var cell in Plates)
            _plateGlow.Add(VaultKit.OwnGlow(VaultKit.Make("DriftPlate", this, CellCenter((Vector2I)cell)), "Core"));
        foreach (var cell in Stones)
        {
            var stone = new DriftStone { Floor = this, Home = (Vector2I)cell, Position = CellCenter((Vector2I)cell) };
            _stones.Add(stone);
            AddChild(stone);
        }
        var reset = new StrikeStone { Position = ResetAt };
        reset.Struck += Reset;
        AddChild(reset);
        Refresh();
        SetPhysicsProcess(_hourStumps.Count > 0);
    }

    private void Plant(Vector2I cell, Hour hour)
    {
        var body = new AnimatableBody3D { Position = CellCenter(cell) + Vector3.Down * Sunk, CollisionLayer = Layers.World, CollisionMask = 0, SyncToPhysics = false };
        body.AddToGroup("noclimb");
        AddChild(body);
        VaultKit.Make("PierBase", body);
        VaultKit.Make("PierShaft", body, Vector3.Up).Scale = new Vector3(1, .6f, 1);
        VaultKit.Cylinder(body, .78f, 1.6f);
        var sign = Hours.Sign(body, hour, Vector3.Up * 1.605f, 0f, 2.2f);
        sign.Rotation = new Vector3(-Mathf.Pi / 2f, 0, 0);
        _hourStumps.Add(new HourStump { Cell = cell, Hour = hour, Body = body, Glow = Hours.Paint(sign, hour, .3f) });
    }

    /// <summary>A stump waits below while a stone lies on it or slides over it.</summary>
    public override void _PhysicsProcess(double delta)
    {
        if (BelfryDirector.Of(this) is not { } tower) return;
        foreach (var stump in _hourStumps)
        {
            bool want = tower.Now == stump.Hour;
            if (want && !stump.Up && (!Settled || _stones.Any(s => s.Cell == stump.Cell))) want = false;
            stump.Up = want;
            stump.Rise = Mathf.MoveToward(stump.Rise, want ? 1f : 0f, (float)delta * 1.9f);
            stump.Body.Position = CellCenter(stump.Cell) + Vector3.Down * Sunk * (1f - Mathf.SmoothStep(0f, 1f, stump.Rise));
            stump.Glow?.SetShaderParameter("glow", want ? 1.6f : .25f);
        }
    }

    private bool Free(Vector2I cell) =>
        cell.X >= 0 && cell.Y >= 0 && cell.X < Cells && cell.Y < Cells &&
        !Stumps.Contains((Vector2)cell) && !_hourStumps.Any(s => s.Up && s.Cell == cell) && _stones.All(s => s.Cell != cell);

    /// <summary>Send a stone sliding. Returns false when it has nowhere to go.</summary>
    public bool Shove(DriftStone stone, Vector2I direction)
    {
        if (Solved || !Settled) return false;
        var to = stone.Cell;
        while (Free(to + direction)) to += direction;
        if (to == stone.Cell) return false;
        stone.SlideTo(to, CellCenter(to));
        return true;
    }

    public void Refresh()
    {
        for (int i = 0; i < Plates.Length; i++)
            _plateGlow[i]?.SetShaderParameter("glow", _stones.Any(s => !s.Moving && s.Cell == (Vector2I)Plates[i]) ? 3f : .45f);
        if (Solved || !Settled || !Plates.All(p => _stones.Any(s => s.Cell == (Vector2I)p))) return;
        Solved = true;
        foreach (var stone in _stones) stone.Lock();
        Music.Sting("solved");
        DungeonDirector.Rumble(this, .1f, 40f);
        GetNodeOrNull<Gate>(Gate)?.Open();
    }

    public void Reset()
    {
        if (Solved || !Settled) return;
        foreach (var stone in _stones) stone.GoHome(CellCenter(stone.Home));
        Refresh();
    }
}
