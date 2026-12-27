using System.Collections.Generic;
using Godot;
using HeroQuest.World.Island;
using static Godot.Mathf;

namespace HeroQuest.UI;

/// <summary>The signs of the places, for the map, for the log and for the note when something has been found.</summary>
public static class MapSigns
{
    public static readonly Color Ink = new("172435"), Gold = new("ffe2a1"), Jade = new("60f5d2"), Pale = new(.93f, .98f, .95f), Red = new("ff5d56");
    /// <summary>Every trail has a colour of its own.</summary>
    private static readonly Dictionary<char, Color> Trails = new()
    {
        ['a'] = new("e0a040"), ['b'] = new("5fb8e8"), ['c'] = new("b48be0"), ['d'] = new("3fa99c"), ['e'] = new("9bbf4a"), ['f'] = new("ea6a45"), ['g'] = new("4f7fd6"), ['h'] = new("d977a6"), ['j'] = new("e6d25a"),
    };

    public static Color Tone(Atlas.Place place) => place.Kind switch
    {
        Atlas.Kind.Dungeon => new Color("d0483a"), Atlas.Kind.Puzzle => Trails[place.Trail], Atlas.Kind.Secret => new Color("d98ae0"), Atlas.Kind.Fire => new Color("ff9a3c"),
        Atlas.Kind.Hold => new Color("b5402f"), Atlas.Kind.Giant => new Color("8a2c3c"), Atlas.Kind.Lookout => new Color("7fc6d8"), _ => new Color("b9a888"),
    };

    /// <summary>How large its sign is beside the others.</summary>
    public static float Size(Atlas.Kind kind) => kind switch { Atlas.Kind.Dungeon => 1.45f, Atlas.Kind.Puzzle or Atlas.Kind.Fire or Atlas.Kind.Giant => 1.05f, Atlas.Kind.Secret or Atlas.Kind.Hold => 1f, _ => .82f };

    public static void Rhomb(CanvasItem c, Vector2 at, float r, Color color, float wide = .86f) =>
        c.DrawColoredPolygon(new[] { at + Vector2.Up * r, at + Vector2.Right * r * wide, at + Vector2.Down * r, at + Vector2.Left * r * wide }, color);

    /// <summary>Draws the sign of a place. r: half its height. What is done has a jade rim and a tick.</summary>
    public static void Draw(CanvasItem c, Atlas.Place place, Vector2 at, float r, float alpha = 1f)
    {
        var tone = new Color(Tone(place), alpha);
        bool done = place.Finished;
        Color ink = new(Ink, alpha), rim = new(done ? Jade : Gold, alpha);
        void Poly(Color color, params float[] xy)
        {
            var points = new Vector2[xy.Length / 2];
            for (int i = 0; i < points.Length; i++) points[i] = at + new Vector2(xy[i * 2], xy[i * 2 + 1]) * r;
            c.DrawColoredPolygon(points, color);
        }
        bool round = place.Kind is Atlas.Kind.Fire or Atlas.Kind.Lookout or Atlas.Kind.Landmark;
        if (round)
        {
            c.DrawCircle(at, r + 1.5f, ink, true, -1f, true);
            c.DrawCircle(at, r, rim, true, -1f, true);
            c.DrawCircle(at, r * .84f, ink, true, -1f, true);
        }
        else
        {
            Rhomb(c, at, r * 1.18f + 2f, ink, .95f);
            Rhomb(c, at, r * 1.18f, rim, .95f);
            Rhomb(c, at, r * .98f, place.Kind == Atlas.Kind.Puzzle ? tone.Darkened(done ? .45f : .62f) : ink, .95f);
        }
        switch (place.Kind)
        {
            case Atlas.Kind.Dungeon:         // a gate
                Poly(tone, -.42f, .4f, -.42f, -.12f, -.26f, -.42f, 0f, -.55f, .26f, -.42f, .42f, -.12f, .42f, .4f);
                Poly(ink, -.2f, .4f, -.2f, -.02f, 0f, -.24f, .2f, -.02f, .2f, .4f);
                break;
            case Atlas.Kind.Puzzle:
                int size = Max(8, RoundToInt(r * 1.12f));
                var font = ThemeDB.FallbackFont;
                string n = place.Number.ToString();
                float w = font.GetStringSize(n, HorizontalAlignment.Left, -1, size).X;
                c.DrawString(font, at + new Vector2(-w / 2f, size * .37f), n, HorizontalAlignment.Left, -1, size, done ? new Color(Jade, alpha) : tone.Lightened(.45f));
                break;
            case Atlas.Kind.Secret:          // a heart in a vessel, more or less
                Poly(tone, 0f, .5f, -.46f, -.02f, -.4f, -.32f, -.2f, -.4f, 0f, -.22f, .2f, -.4f, .4f, -.32f, .46f, -.02f);
                break;
            case Atlas.Kind.Fire:
                Poly(tone, 0f, .52f, -.38f, .3f, -.42f, -.04f, -.12f, -.26f, .02f, -.68f, .2f, -.24f, .42f, .02f, .36f, .32f);
                Poly(new Color(Gold, alpha), 0f, .46f, -.18f, .26f, -.02f, -.12f, .18f, .24f);
                break;
            case Atlas.Kind.Lookout:         // an eye
                Poly(tone, -.62f, 0f, -.3f, -.3f, 0f, -.38f, .3f, -.3f, .62f, 0f, .3f, .3f, 0f, .38f, -.3f, .3f);
                c.DrawCircle(at, r * .2f, ink, true, -1f, true);
                break;
            case Atlas.Kind.Landmark:        // a tower
                Poly(tone, -.3f, .5f, -.22f, -.2f, -.36f, -.2f, -.36f, -.52f, .36f, -.52f, .36f, -.2f, .22f, -.2f, .3f, .5f);
                break;
            case Atlas.Kind.Hold:            // a tent
                Poly(tone, 0f, -.5f, -.52f, .36f, .52f, .36f);
                Poly(ink, 0f, -.12f, -.16f, .36f, .16f, .36f);
                break;
            case Atlas.Kind.Giant:           // a claw
                foreach (float x in new[] { -.34f, 0f, .34f }) Poly(new Color("e8687a", alpha), x - .13f, -.5f, x + .13f, -.5f, x * .7f + .02f, .46f);
                break;
        }
        if (!done) return;
        var tick = at + new Vector2(r * .82f, r * .74f);
        c.DrawCircle(tick, r * .46f, ink, true, -1f, true);
        c.DrawPolyline(new[] { tick + new Vector2(-.24f, .02f) * r, tick + new Vector2(-.06f, .2f) * r, tick + new Vector2(.26f, -.2f) * r }, new Color(Jade, alpha), Max(1.5f, r * .15f), true);
    }
}
