using Godot;

namespace HeroQuest.Wild;

/// <summary>Where the camera is and what it looks at, worked out once per tick for all animals together.</summary>
internal static class Eye
{
    private static readonly float Usual = Mathf.Tan(Mathf.DegToRad(62f) * .5f);
    private static ulong _tick = ulong.MaxValue;
    private static Vector3 _ahead = Vector3.Forward;
    private static float _edge = -1f;

    public static Vector3 At { get; private set; }
    /// <summary>1 for the usual lens, less when it is zoomed in: then everything looks closer.</summary>
    public static float Zoom { get; private set; } = 1f;

    public static void Open(Node who)
    {
        ulong now = Engine.GetPhysicsFrames();
        if (now == _tick) return;
        _tick = now;
        var view = who.GetViewport();
        if (view.GetCamera3D() is not { } camera) { _edge = -1f; return; }
        float half = Mathf.Tan(Mathf.DegToRad(camera.Fov) * .5f);
        var size = view.GetVisibleRect().Size;
        (At, _ahead, Zoom) = (camera.GlobalPosition, -camera.GlobalBasis.Z.Normalized(), half / Usual);
        // A cone around the whole picture, up to its corners and a little more.
        _edge = Mathf.Cos(Mathf.Atan(half * new Vector2(size.X / Mathf.Max(1f, size.Y), 1f).Length()) + .12f);
    }

    /// <summary>Whether this place is in the picture, no matter what stands in front of it.</summary>
    public static bool Sees(Vector3 at) => (at - At).Dot(_ahead) > _edge * at.DistanceTo(At);
}
