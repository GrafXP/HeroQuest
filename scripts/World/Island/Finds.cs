using Godot;

namespace HeroQuest.World.Island;

/// <summary>
/// Things to find, all over the island. On a journey from the beginning the tools lie where their dungeons are going
/// to be, until those exist: the glider in the monastery, the bow in the lighthouse, and so on. So the chain of the
/// story can already be walked.
/// </summary>
public partial class Finds : Section
{
    protected override void Raise()
    {
        // The torch waits at the first fire.
        Tool("torch", On(503.2f, 822.6f), .12f);
        Tool("glider", new Vector3(245.5f, 55.05f, 634.5f), .5f);
        Tool("bow", new Vector3(72f, 64.65f, 505f) + Painter.Radial(1.5f) * 3.3f, .5f);
        Tool("axe", On(725f, 588f), .5f);
        Tool("greatsword", On(988f, 263f), .3f);
        Tool("spear", On(536f, 201f), .15f);

        // Pieces of the painting behind the falling river. The first one lies in the half house, see TheSink.
        Put(new Keepsake { Name = "Shard2", Id = "shard_2", Lift = .45f }, Stand(231.4f, 624.6f));
        Put(new Keepsake { Name = "Shard3", Id = "shard_3", Lift = .45f }, new Transform3D(Basis.Identity, On(472.2f, 704.4f)));

        // The Gnarls have the key to the coffer of the pilgrims.
        Put(new Keepsake { Name = "DenKey", Id = "den_key", Lift = .25f }, Stand(443.4f, 657.2f));
        Chest("PilgrimCoffer", 344.3f, 686.9f, -6f, "den_key", 0, "pocket");
        Chest("TollCoffer", 423.12f, 600.44f, 143f, "", 10, "bread:2", "berries:2");
        Chest("WreckCoffer", 612.2f, 854f, -60f, "", 0, "fish:2");
        Chest("RidgeCoffer", 202.2f, 599.4f, -45f, "", 10, "sunwort:2");
        Chest("SinkCoffer", 588.4f, 466.4f, -120f, "", 0, "pocket");
        Chest("SummitCoffer", 690.8f, 129.8f, -31f, "", 0, "honey:2", "sunwort");

        // Honey where nobody has robbed it yet, and fish at the ferry.
        foreach (var (x, z) in new[] { (672.6f, 771.8f), (228.2f, 634.4f), (905.4f, 341.2f) }) Island.Larder.Add("honey", On(x, z), 3f);
        foreach (var (x, z) in new[] { (741.2f, 616.8f), (742.2f, 617.9f) }) Island.Larder.Add("fish", On(x, z), 2f);
    }

    private void Tool(string id, Vector3 at, float lift) => Put(new Keepsake { Name = "Find_" + id, Id = id, Lift = lift }, new Transform3D(Basis.Identity, at));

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
