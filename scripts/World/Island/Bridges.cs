using Godot;
using static HeroQuest.World.Painter;

namespace HeroQuest.World.Island;

/// <summary>A wooden bridge wherever a path crosses a river: hung on ropes over a gorge, arched over a brook.</summary>
public partial class Bridges : Section
{
    protected override void Raise()
    {
        var plank = Paint("8d6a45");
        var post = Paint("5b3d2a");
        var rope = Paint("c4ac7c");
        for (int n = 0; n < Land.Bridges.Length; n++)
        {
            var (from, to, water) = Land.Bridges[n];
            var flat = (to - from) with { Y = 0 };
            float length = flat.Length();
            var along = flat / length;
            var side = Vector3.Up.Cross(along);
            bool gorge = Mathf.Min(from.Y, to.Y) - water > 4f;
            // An arch has to clear the water, a rope bridge sags a little.
            float bend = gorge ? -length * .028f : Mathf.Max(.35f + length * .02f, water + 1.25f - (from.Y + to.Y) / 2f);
            Vector3 Deck(float t) => from.Lerp(to, t) + Vector3.Up * (.1f + bend * 4f * t * (1f - t));

            int planks = Mathf.CeilToInt(length / .42f);
            Paint.Firm = true;
            for (int i = 0; i < planks; i++)
            {
                var a = Deck(i / (float)planks);
                var b = Deck((i + .93f) / planks);
                float wide = Paint.Range(2.1f, 2.3f);
                Paint.Beam(a, b, wide, .12f, plank * Paint.Range(.8f, 1.12f), side);
            }
            Paint.Firm = false;
            int posts = Mathf.Max(2, Mathf.RoundToInt(length / (gorge ? 3f : 2f)));
            foreach (int k in new[] { -1, 1 })
            {
                for (int i = 0; i <= posts; i++)
                {
                    bool end = i == 0 || i == posts;
                    var foot = Deck(i / (float)posts) + side * k * 1.12f;
                    if (end)
                    {
                        Paint.Firm = true;
                        Paint.Shaft(foot - Up(1f), foot + Up(1.55f), .15f, .12f, post, 7);
                        Paint.Firm = false;
                        Paint.Shaft(foot + Up(1.5f), foot + Up(1.62f), .2f, .17f, Bronze, 7);
                    }
                    else Paint.Shaft(foot - Up(gorge ? .05f : 1.6f), foot + Up(gorge ? .92f : 1f), gorge ? .025f : .075f, gorge ? .025f : .065f, gorge ? rope : post, gorge ? 4 : 6);
                    if (i == 0) continue;
                    var last = Deck((i - 1) / (float)posts) + side * k * 1.12f;
                    float h0 = i == 1 ? 1.35f : .92f, h1 = end ? 1.35f : .92f;
                    if (gorge)
                    {
                        Paint.Shaft(last + Up(h0), foot + Up(h1), .04f, .04f, rope, 5);
                        Paint.Shaft(last - Up(.06f), foot - Up(.06f), .05f, .05f, rope, 5);
                    }
                    else Paint.Beam(last + Up(.95f), foot + Up(.95f), .1f, .08f, plank);
                }
            }
            Flush($"Bridge{n}", 420f, group: "wood");
        }
    }
}
