using Godot;
using static Godot.Mathf;
using static HeroQuest.World.Painter;

namespace HeroQuest.World.Island;

public partial class TheSink
{
    /// <summary>
    /// The fourth warden has let go, and a piece of the rim has gone with it: cracks run through the ground around his
    /// statue, and fresh stones lie below. The five chains on the great seal still hold.
    /// </summary>
    private void FreshFall()
    {
        if (!HeroQuest.Crypt.OvergrownCrypt.Over) return;
        var at = Hollow.Wardens[3];
        float angle = RadToDeg(Atan2(at.Z - Middle.Z, at.X - Middle.X)), rim = Hollow.RimAt(angle);
        Paint.At = Transform3D.Identity;
        // Cracks: from the edge outwards, past both sides of him.
        for (int k = 0; k < 7; k++)
        {
            float a = DegToRad(angle + (k - 3) * 4.6f), r = Hollow.RimAt(angle + (k - 3) * 4.6f) + .6f;
            var p = On(Middle.X + Cos(a) * r, Middle.Z + Sin(a) * r);
            for (int i = 0; i < 8; i++)
            {
                r += Paint.Range(.7f, 1.5f);
                a += Paint.Range(-.026f, .026f);
                var q = On(Middle.X + Cos(a) * r, Middle.Z + Sin(a) * r);
                var side = (q - p).Cross(Vector3.Up).Normalized();
                float w = .22f * (1f - i / 8f), v = .22f * (1f - (i + 1) / 8f);
                Paint.Quad(p - side * w + Up(.05f), p + side * w + Up(.05f), q + side * v + Up(.05f), q - side * v + Up(.05f), Night * .5f);
                p = q;
            }
        }
        Flush("RimCracks", 200f);
        for (int i = 0; i < 46; i++)
        {
            float a = DegToRad(angle + Paint.Range(-11f, 11f)), r = rim - Paint.Range(3f, 24f);
            var p = On(Middle.X + Cos(a) * r, Middle.Z + Sin(a) * r);
            if (Land.NormalAt(p.X, p.Z).Y < .74f) continue;
            float size = Paint.Range(.4f, 1.9f);
            Paint.At = new Transform3D(Basis.FromEuler(new Vector3(Paint.Range(-.5f, .5f), Paint.Range(0, 3f), Paint.Range(-.5f, .5f))), p);
            Paint.Block(-Up(size * .3f), new Vector3(size, size * .8f, size * 1.1f), Pale * Paint.Range(.7f, 1f), rough: .06f);
        }
        Flush("FreshFall", 320f);
        AddChild(new Tremor { Name = "Tremor", Position = at, Edge = at - Up(4f) });
    }
}
