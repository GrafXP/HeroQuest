using Godot;
using HeroQuest.Combat;
using static HeroQuest.World.Painter;

namespace HeroQuest.World.Island;

/// <summary>
/// One furnished part of the island. A section paints its things with Paint, puts them down with Stand
/// or On, and bakes them into the scene with Flush. Shapes painted while Paint.Firm is set are solid.
/// </summary>
public abstract partial class Section : Node3D
{
    protected Land Land { get; private set; }
    protected Island Island { get; private set; }
    protected Painter Paint { get; private protected set; }
    private static ShaderMaterial _paint;
    protected static ShaderMaterial Material
    {
        get
        {
            if (_paint != null) return _paint;
            _paint = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/valley.gdshader") };
            _paint.SetShaderParameter("weathered", true);
            return _paint;
        }
    }

    public void Build(Island island)
    {
        (Island, Land, Paint) = (island, island.Land, new Painter(GetType().Name.Length * 101));
        Raise();
    }

    protected abstract void Raise();

    protected Vector3 On(float x, float z) => Land.On(x, z);

    /// <summary>A frame standing on the ground at x, z. Its -Z looks along yaw (0 = north).</summary>
    protected Transform3D Stand(float x, float z, float yawDeg = 0f, float lift = 0f) =>
        new(new Basis(Vector3.Up, Mathf.DegToRad(yawDeg)), On(x, z) + Vector3.Up * lift);

    /// <summary>Keep close-up ornament in its own mesh, without advancing the builder's random sequence.</summary>
    protected MeshInstance3D Detail(string name, float sight, System.Action draw, bool climbable = true)
    {
        var building = Paint;
        Paint = new Painter(name.Length * 101) { At = building.At };
        try
        {
            draw();
            return Flush(name, sight, climbable);
        }
        finally { Paint = building; }
    }

    /// <summary>Bakes what has been painted since the last call into one mesh and one body.</summary>
    protected MeshInstance3D Flush(string name, float sight = 0f, bool climbable = true, string group = "")
    {
        Paint.At = Transform3D.Identity;
        Paint.Firm = false;
        if (Paint.TakeBody() is { } shape)
        {
            var body = new StaticBody3D { Name = name + "Body", CollisionLayer = Layers.World, CollisionMask = 0 };
            body.AddChild(new CollisionShape3D { Shape = shape });
            if (!climbable) body.AddToGroup("noclimb");
            if (group != "") body.AddToGroup(group);
            AddChild(body);
        }
        var mesh = new MeshInstance3D { Name = name, Mesh = Paint.Bake(Material), CastShadow = GeometryInstance3D.ShadowCastingSetting.DoubleSided, VisibilityRangeEnd = sight };
        AddChild(mesh);
        return mesh;
    }

    /// <summary>What has been painted since the last call, as a body that something else may move. It has been painted around its own origin.</summary>
    protected AnimatableBody3D Loose(string name, Transform3D at, float sight, string group = "")
    {
        Paint.At = Transform3D.Identity;
        Paint.Firm = false;
        var body = new AnimatableBody3D { Name = name, CollisionLayer = Layers.World, CollisionMask = 0, SyncToPhysics = false };
        body.AddToGroup("noclimb");
        if (group != "") body.AddToGroup(group);
        if (Paint.TakeBody() is { } shape) body.AddChild(new CollisionShape3D { Shape = shape });
        body.AddChild(new MeshInstance3D { Mesh = Paint.Bake(Material), CastShadow = GeometryInstance3D.ShadowCastingSetting.DoubleSided, VisibilityRangeEnd = sight });
        return Put(body, at);
    }

    protected T Put<T>(T node, Transform3D at) where T : Node3D
    {
        node.Transform = at;
        AddChild(node);
        return node;
    }

    /// <summary>A ring of stones with crossed logs and a fire.</summary>
    protected Campfire Hearth(Transform3D at, float size)
    {
        Paint.At = at;
        for (int i = 0; i < 9; i++) Paint.Boulder(Radial(i * Mathf.Tau / 9f) * .82f * size + Up(.04f), .22f * size, Paint("77797a"), .8f, .1f, 2, 6);
        for (int i = 0; i < 3; i++)
        {
            var d = Radial(i * Mathf.Pi / 3f + .3f) * .62f * size;
            Paint.Shaft(-d + Up(.08f), d + Up(.24f), .09f, .08f, Paint("4b3a2f"), 6);
        }
        Paint.Ring(Up(.02f), .8f * size, .8f * size, Paint("3a322d"), 14);
        return Put(new Campfire { Size = size, Camp = true }, at);
    }

    /// <summary>The surface over a hollow in the ground, in the same paint as the land around it.</summary>
    protected void Cover(string name, float headroom)
    {
        var roof = System.Array.Find(Land.Roofs, r => r.Name == name);
        float Top(int i, int j) => roof.Heights[j * roof.Width + i];
        bool Dug(int i, int j) => Top(i, j) - Land.Point(roof.X + i, roof.Z + j) > .3f;
        var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        var faces = new System.Collections.Generic.List<Vector3>();
        for (int j = 0; j < roof.Depth - 1; j++)
            for (int i = 0; i < roof.Width - 1; i++)
            {
                if (!Dug(i, j) && !Dug(i + 1, j) && !Dug(i, j + 1) && !Dug(i + 1, j + 1)) continue;
                if (Mathf.Min(Mathf.Min(Top(i, j), Top(i + 1, j)), Mathf.Min(Top(i, j + 1), Top(i + 1, j + 1))) < roof.Floor + headroom) continue;
                foreach (var (a, b) in new[] { (i, j), (i + 1, j), (i, j + 1), (i + 1, j), (i + 1, j + 1), (i, j + 1) })
                {
                    float West(int di, int dj) => Top(Mathf.Clamp(a + di, 0, roof.Width - 1), Mathf.Clamp(b + dj, 0, roof.Depth - 1));
                    var p = new Vector3(roof.X + a, Top(a, b), roof.Z + b);
                    tool.SetNormal(new Vector3(West(-1, 0) - West(1, 0), 2f, West(0, -1) - West(0, 1)).Normalized());
                    tool.AddVertex(p);
                    faces.Add(p);
                }
            }
        tool.SetMaterial(Island.Ground.Paint);
        AddChild(new MeshInstance3D { Name = name + "Roof", Mesh = tool.Commit(), CastShadow = GeometryInstance3D.ShadowCastingSetting.DoubleSided });
        var shape = new ConcavePolygonShape3D { BackfaceCollision = true };
        shape.SetFaces(faces.ToArray());
        var body = new StaticBody3D { Name = name + "RoofBody", CollisionLayer = Layers.World, CollisionMask = 0 };
        body.AddToGroup(Ground.Group);
        body.AddChild(new CollisionShape3D { Shape = shape });
        AddChild(body);
    }
}
