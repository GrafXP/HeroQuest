using Godot;

namespace HeroQuest.World.Island;

/// <summary>
/// Things to find, all over the island. On a journey from the beginning the tools lie where their dungeons are going
/// to be, until those exist: the bow in the lighthouse, the axe in the mill, and so on. So the chain of the story can
/// already be walked. Five dungeons exist: the glider is inside the monastery, the bow below the lighthouse, the axe
/// below the mill, the greatsword in the crypt, and the spear on the anvil of the forge.
/// </summary>
public partial class Finds : Section
{
    // [texts]
    private const string EmptyRest = "An empty rest, with the sign of a wing. Whoever broke the door did not take it: the dust leads inside.";
    private const string EmptyBowRest = "An empty rest, with the sign of an arrow. A chain runs from it down the well of the tower, and under the lid.";
    private const string EmptyAxeRest = "An empty rest, with the sign of an axe. A wet rope is tied to it. It runs across the floor and through the grate.";
    private const string EmptySwordRest = "An empty rest, with the sign of a sword. Pale roots have carried off what lay on it, a finger's breadth every year, through the arch.";
    private const string EmptySpearRest = "An empty rest, with the sign of a spear. No dust lies on it. Whoever took it down did so this morning.";
    // [/texts]

    protected override void Raise()
    {
        // The torch waits at the first fire.
        Tool("torch", On(503.2f, 822.6f), .12f);
        Tool("glider", new Vector3(247.2f, 55.05f, 639.6f), .5f, false);
        Put(new Sight { Name = "EmptyRest", Words = EmptyRest, Near = 1.8f }, new Transform3D(Basis.Identity, new Vector3(247.2f, 55.4f, 639.4f)));
        var bow = new Vector3(72f, 64.65f, 505f) + Painter.Radial(1.5f) * 3.3f;
        Tool("bow", bow, .5f, false);
        Put(new Sight { Name = "EmptyBowRest", Words = EmptyBowRest, Near = 1.8f }, new Transform3D(Basis.Identity, bow + Vector3.Up * .35f));
        // In the hall of the mill, which lies below the lake until its dam is opened.
        var axe = Land.Mill.Mill + new Vector3(4.9f, .06f, -1.3f);
        Tool("axe", axe, .5f, false);
        Put(new Sight { Name = "EmptyAxeRest", Words = EmptyAxeRest, Near = 1.8f }, new Transform3D(Basis.Identity, axe + Vector3.Up * .35f));
        // At the bottom of the round room, behind the roots that only the axe parts.
        var sword = new Vector3(Land.Wood.Crypt.X - 2.9f, Land.Wood.Deep + .05f, Land.Wood.Crypt.Z + 1.3f);
        Tool("greatsword", sword, .3f, false);
        Put(new Sight { Name = "EmptySwordRest", Words = EmptySwordRest, Near = 1.8f }, new Transform3D(Basis.Identity, sword + Vector3.Up * .35f));
        var spear = new Vector3(529.4f, Land.Peaks.Forge.Y + .05f, 184.7f);
        Tool("spear", spear, .3f, false);
        Put(new Sight { Name = "EmptySpearRest", Words = EmptySpearRest, Near = 1.6f }, new Transform3D(Basis.Identity, spear + Vector3.Up * .35f));

        // Pieces of the painting behind the falling river. The first one lies in the half house, see TheSink.
        Put(new Keepsake { Name = "Shard2", Id = "shard_2", Lift = .45f }, Stand(231.4f, 624.6f));
        Put(new Keepsake { Name = "Shard3", Id = "shard_3", Lift = .45f }, new Transform3D(Basis.Identity, On(472.2f, 704.4f)));

        // The Gnarls have the key to the coffer of the pilgrims.
        Put(new Keepsake { Name = "DenKey", Id = "den_key", Lift = .25f }, Stand(443.4f, 657.2f));
        Chest("PilgrimCoffer", 344.3f, 686.9f, -6f, "den_key", 0, "pocket");
        Chest("TollCoffer", 423.12f, 600.44f, 143f, "", 10, "bread:2", "berries:2");
        Chest("WreckCoffer", 612.2f, 854f, -60f, "", 0, "fish:2");
        Chest("RidgeCoffer", 198.8f, 601.8f, 135f, "", 10, "sunwort:2");
        Chest("SinkCoffer", 588.4f, 466.4f, -120f, "", 0, "pocket");
        Chest("SummitCoffer", 690.8f, 129.8f, -31f, "", 0, "honey:2", "sunwort");
        Chest("TerraceCoffer", 598.3f, 204.8f, 140f, "", 10, "sunwort:2");

        // In the miller's rooms: a deep breath for whoever gets to the island, by the ferry or on their own.
        Put(new Coffer { Name = "MillCoffer", Id = "coffer_MillCoffer", Holds = new[] { "breath_vessel" } }, new Transform3D(new Basis(Vector3.Up, Mathf.Pi), Land.Mill.Mill + new Vector3(4.9f, 5.44f, 4.5f)));

        // Honey where nobody has robbed it yet, and fish at the ferry.
        foreach (var (x, z) in new[] { (672.6f, 771.8f), (228.2f, 634.4f), (905.4f, 341.2f) }) Island.Larder.Add("honey", On(x, z), 3f);
        foreach (var (x, z) in new[] { (741.2f, 616.8f), (742.2f, 617.9f) }) Island.Larder.Add("fish", On(x, z), 2f);
    }

    /// <summary>here: the tool lies on its rest. Otherwise its dungeon has it.</summary>
    private void Tool(string id, Vector3 at, float lift, bool here = true)
    {
        var frame = new Transform3D(Basis.Identity, at);
        if (here) Put(new Keepsake { Name = "Find_" + id, Id = id, Lift = lift }, frame);
        // A low rest remains after the tool has gone. Keep the way past it clear.
        Detail("Rest_" + id, 80f, () =>
        {
            Paint.At = frame;
            if (id == "torch")
            {
                for (int i = -1; i <= 1; i++)
                {
                    var q = new Vector3(i * .18f, .035f, .04f * i);
                    Paint.Shaft(q + Vector3.Forward * .36f, q + Vector3.Back * .42f, .095f, .079f, Painter.Wood, 7);
                }
                foreach (int s in new[] { -1, 1 })
                    Paint.Block(new(0, .096f, .24f * s), new(.55f, .039f, .052f), Painter.Paint("ad8654"), rough: .004f);
                return;
            }
            int gift = id switch { "glider" => 0, "bow" => 1, "axe" => 2, "greatsword" => 3, _ => 4 };
            var color = TheSink.Signs[gift].SrgbToLinear();
            var base_ = Painter.Paint("645e5d");
            var top = Painter.Up(lift - .046f);
            Paint.Shaft(Painter.Up(-.38f), top - Painter.Up(.12f), .8f, .68f, base_, 10);
            Paint.Shaft(top - Painter.Up(.12f), top, .72f, .63f, Painter.Stone, 10);
            Paint.Ring(top + Painter.Up(.005f), .59f, .59f, Painter.Dark, 20);
            Paint.Ring(top + Painter.Up(.01f), .54f, .045f, Painter.Gold, 30, .14f);
            Paint.Ring(top + Painter.Up(.012f), .4f, .28f, color, 10, .1f);
            for (int k = 0; k < 5; k++)
            {
                var d = Painter.Radial(k * Mathf.Tau / 5f);
                var w = d.Cross(Vector3.Up);
                if (gift == 0)
                    Paint.Tri(top + d * .29f, top + d * .93f + w * .24f - Painter.Up(.12f), top + d * .59f - w * .11f, color);
                else if (gift == 1)
                {
                    var arrow = d * .66f;
                    Paint.Shaft(arrow, arrow * 1.36f + Painter.Up(.58f), .018f, .013f, Painter.Wood, 5);
                    Paint.Tri(arrow * 1.26f + Painter.Up(.44f), arrow * 1.39f + Painter.Up(.6f), arrow * 1.34f + Painter.Up(.58f) + w * .066f, color);
                }
                else
                    Paint.Boulder(d * .8f, Paint.Range(.12f, .27f), gift == 4 ? Painter.Dark : base_, .56f, 0, 2, 6, true);
            }
        });
    }

    /// <summary>A coffer lies the way the ground does, so that no corner of it hangs in the air.</summary>
    private void Chest(string name, float x, float z, float yaw, string key, int arrows, params string[] holds)
    {
        const float d = .45f;
        var up = (On(x, z + d) - On(x, z - d)).Cross(On(x + d, z) - On(x - d, z)).Normalized();
        var at = Stand(x, z, yaw);
        at.Basis = new Basis(new Quaternion(Vector3.Up, up)) * at.Basis;
        Put(new Coffer { Name = name, Id = "coffer_" + name, Key = key, Arrows = arrows, Holds = holds }, at);
    }
}
