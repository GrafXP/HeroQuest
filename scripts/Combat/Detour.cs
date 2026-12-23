using Godot;

namespace HeroQuest.Combat;

/// <summary>
/// Past a tree, a rock or a tent in the way: along it for a moment, and on the same side until it is
/// behind. Whoever gets nowhere like that, in a corner between two things, tries the other side.
/// Used by Gnarls and by animals that hunt.
/// </summary>
public sealed class Detour
{
    private float _left, _side = 1f, _sideFor, _watch;
    private Vector3 _mark;

    /// <summary>The way to take for somebody who wants to go this way. Ask once per physics step, before MoveAndSlide.</summary>
    public Vector3 Around(CharacterBody3D who, Vector3 way, float dt)
    {
        _left -= dt;
        _sideFor -= dt;
        if ((_watch -= dt) <= 0f)
        {
            if (_sideFor > 0f && Flat(who.GlobalPosition - _mark).Length() < .7f) (_side, _left, _sideFor) = (-_side, 1.5f, 4f);
            (_watch, _mark) = (.9f, who.GlobalPosition);
        }
        for (int i = 0; i < who.GetSlideCollisionCount(); i++)
        {
            var hit = who.GetSlideCollision(i);
            var normal = Flat(hit.GetNormal());
            if (hit.GetCollider() is CharacterBody3D || normal.Length() < .7f || way.Dot(normal.Normalized()) > -.35f) continue;
            if (_sideFor <= 0f)
            {
                // Whichever side leads more towards the goal.
                float lean = way.Dot(normal.Cross(Vector3.Up));
                _side = Mathf.Abs(lean) > .15f ? Mathf.Sign(lean) : GD.Randf() < .5f ? -1f : 1f;
                (_watch, _mark) = (.9f, who.GlobalPosition);
            }
            _sideFor = 3f;
            _left = Mathf.Max(_left, .45f);
            break;
        }
        return _left > 0f ? way.Rotated(Vector3.Up, -_side * 1.35f) : way;
    }

    private static Vector3 Flat(Vector3 v) => new(v.X, 0, v.Z);
}
