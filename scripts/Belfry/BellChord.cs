using System.Collections.Generic;
using System.Linq;
using Godot;
using HeroQuest.Audio;
using HeroQuest.Combat;

namespace HeroQuest.Dungeon;

/// <summary>
/// Small bells hanging one behind the other (along local -Z) that share one voice. Only when all of
/// them are struck in the same breath do they turn the tower to their hour, or set Target going.
/// A thrown spear goes through the whole row.
/// </summary>
public partial class BellChord : Node3D
{
    [Export] public int Count = 3;
    [Export] public float Spacing = 1.3f;
    [Export] public Hour Hour;
    [Export] public NodePath Target;
    [Export] public float Chain = 2.4f;

    private const float Window = .5f;
    public int Chords { get; private set; }
    private readonly List<ChordBell> _bells = new();
    private readonly List<float> _struck = new();
    private float _time;

    public override void _Ready()
    {
        for (int i = 0; i < Count; i++)
        {
            var bell = new ChordBell { Row = this, Index = i, Hour = Hour, Chain = Chain, Position = Vector3.Forward * i * Spacing };
            _bells.Add(bell);
            _struck.Add(-9f);
            AddChild(bell);
        }
    }

    public override void _PhysicsProcess(double delta) => _time += (float)delta;

    internal void Struck(int index)
    {
        _struck[index] = _time;
        Sfx.Play("bell_small", _bells[index].GlobalPosition, 0f, 1f + .25f * index);
        if (_struck.Any(t => _time - t > Window))
        {
            if (index == 0) DungeonDirector.Hud(this)?.Whisper("One thin note, and it dies alone. The three bells want to sound in one breath.");
            return;
        }
        for (int i = 0; i < Count; i++) _struck[i] = -9f;
        if (Target != null && !Target.IsEmpty)
        {
            Chords++;
            foreach (var bell in _bells) bell.Shine();
            (GetNodeOrNull(Target) as IMechanism)?.Set(true);
        }
        else if (BelfryDirector.Of(this)?.Ring(Hour) == true)
        {
            Chords++;
            foreach (var bell in _bells) bell.Shine();
            Sfx.Play("bell_" + Hour.ToString().ToLowerInvariant(), GlobalPosition);
        }
    }
}
