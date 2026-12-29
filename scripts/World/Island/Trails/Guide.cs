using System;
using System.Collections.Generic;
using System.Linq;
using HeroQuest.Core;
using HeroQuest.Mill;
using static HeroQuest.Core.Lang;

namespace HeroQuest.World.Island.Trails;

/// <summary>
/// What is said about every puzzle: a sentence for the mood, then plainly what has to be done and what can be moved, and a
/// hint for whoever asks. Below that stands what each of them needs from elsewhere. UI.GuideCard shows it at the puzzle, the
/// map and the log show it everywhere.
/// </summary>
public static class Guide
{
    public sealed record Page(string Mood, string Task, string Hint);

    /// <summary>Something from elsewhere. Tool: the hero has to own it. Everything else is a part that lies at the puzzle once it has been earned.</summary>
    private sealed record Need(Func<bool> Met, Func<string> What, bool Tool = false);

    // [texts]
    private static readonly Dictionary<string, Page> Pages = new()
    {
        ["trail_a1"] = new("An old bread oven. Somebody has used its door as a stamp.",
            "The three bricks in the open door print their pictures into the ash when you close it. Swap them until the new print matches the old one above it: whole ear, half ear, bare stalk. Then close the door.",
            "The door closes like the page of a book, so the print comes out mirrored. What belongs on the left of the print has to sit on the right of the door."),
        ["trail_a2"] = new("This signpost has been pointing the wrong way for a long time.",
            "Two wheel tracks leave from here, each past a stone with a picture. Turn the pointers until each one points along the track with the same picture. Tilt the third pointer down like a ramp. Then let the iron hub roll.",
            "The track with the oak runs east, the one with the door in the hill northwest. A click tells you when a pointer is right."),
        ["trail_a3"] = new("The old oak has watched everybody who left. It never forgot a step.",
            "The prints in the flour come in pairs: a left boot outside, a right one inside. Turn the tray until the two boots of every pair stand side by side, with the same pattern on their soles. Then press the stamp once for each person who walked here.",
            "Two feet make one person. Compare the soles: lines, dots, a cross. The small boots count as well."),
        ["trail_a4"] = new("Three people waited here for the rain to stop, with two jars of water.",
            "Load the bench the way it was loaded then. Put the two jars into the hollows where jars used to stand, slide the armrest between the jars and the other seats, and sit down on a free seat.",
            "Jars leave rings of clay, and a small hole lets their water out. Where people sat, heels have scraped the stone below."),
        ["trail_a5"] = new("Whoever wanted bread up here had to send something heavy down.",
            "Two carts hang on one rope: the heavier one rolls down and pulls the other one up. Load them so that the upper cart weighs at least 4, and exactly 1 more than the lower one. Then pull the lever.",
            "Every golden stud is 1. The iron weighs 4, the stone 2, and the jug in the lower cart 1. You can climb in as well: you weigh 3."),
        ["trail_a6"] = new("Nobody passes without paying. This house counts in weight, not in coins.",
            "Roll the cart through both bars. The golden studs above each bar show how much the cart has to weigh there: 7 at the first, 4 at the second. It waits at each bar until the weight is right. When it rocks in the dip at the end, pull the brake.",
            "The iron weighs 4, you weigh 3. Ride along as far as the first bar, and then get off. Pull the brake when the wheels are at the lowest point."),
        ["trail_b1"] = new("Somebody looked at this coast for so long that it ended up carved in wood.",
            "The frame has three rings: for the tower, the lamp and the bell. Bring them over the same three pictures in the carved coast. You can turn the frame over and push it along. When all three fit, pull the pin.",
            "The small pictures on the frame stand on their heads, so turn it over first. In the right place the two halves of the feather at the bottom meet as well."),
        ["trail_b2"] = new("Six stones stand around this rock. There is room for seven.",
            "Turn the vane until its fork points into the gap where the seventh stone is missing, and fix it there. Then let the rising wind carry your glider, and fly through the striped cloth that appears in it.",
            "Three carved birds stand around you, and all of them look into the gap. If you miss the cloth, it hangs a little lower the next time."),
        ["trail_b3"] = new("At night a bird with three wings sits on this wall. By day one only sees its outline.",
            "Two lamps throw two shadows onto the wall. Bring both of them onto the outline of the bird. The lever slides one shadow. An arrow at the feather on the cliff turns the other one. Then pull the ring in the floor.",
            "The shadow with two wings belongs in the middle. The one with a single wing has to hang straight down."),
        ["trail_b4"] = new("This letter has come back three times already.",
            "The toy glider flies through three winds, one after the other. The three tabs decide whether its wings are spread or folded in each of them. Set the tabs, then pull the lever and watch where it fails.",
            "The wind only carries spread wings. But the second hoop is narrow, like the slit in the cloth: nothing with spread wings fits through."),
        ["trail_b5"] = new("Two ropes hold this crane. From the front no blade gets at them.",
            "Cut both tarred ropes with the axe. Iron protects them from the front, but a thrown axe also cuts on its way back to you. Stand on the first mark and throw it into the wooden plank. Then go to the second mark and call it back. Hold {throw_weapon} to aim and let go to throw. Press it again to call the axe back.",
            "The axe returns in a straight line. From the second mark both ropes stand exactly between you and the plank."),
        ["trail_b6"] = new("The mail has to get over this wall. It used to fly there every day.",
            "Send the kite through the frame on the wall, at the height of the ribbon. The heavier it is, the lower it flies: take its two bags off or hang them on, then pull the lever. When it has made it across, glide after it and loosen its line.",
            "The golden studs show the weights: the kite 1, the letters 1, the stones 2. To pass at the ribbon it has to weigh exactly 2."),
        ["trail_c1"] = new("Somebody sat here from the first light to the last.",
            "Print three marks into the black soot: one in the morning, one at noon, one in the evening. Move the little sun, slide the cup, and press it down. It only leaves a mark while it stands in the shadow.",
            "The pin in the middle throws its shadow away from the sun. With the sun on the left the cup belongs on the right."),
        ["trail_c2"] = new("Thirteen stones, and three of them never grew.",
            "The small stones in the middle are a model of the big circle. Turn them until the three low ones stand in the same directions as the three low ones of the big circle. Then press the right one of the thirteen pegs.",
            "Count clockwise from one low stone to the next: 5 steps, 5 steps, 3 steps. The right peg lies beside the low stone where the two long ways begin."),
        ["trail_c3"] = new("A whole day, pressed as flat as a leaf.",
            "The strip of soot hides a picture. Turn it around, slide it until its short mark lies over the crack in the wall, and fold it there. If a boot appears, press the two plates in front of it, in the way a foot comes down.",
            "The chipped end of the strip belongs on the right. And a foot comes down with the heel first, then with the toes."),
        ["trail_c4"] = new("Somebody planted onions here the way others write letters.",
            "Cut the rope that holds the lid down: that takes the axe. On the inside of the lid are three rows of dark stains. Turn the three rollers until their onions match those rows, then close the lid.",
            "The lid folds down from the back. So its lowest row meets the roller at the back, and its highest row the one in front."),
        ["trail_c5"] = new("Two stones ring together. The third one is always late.",
            "Throw the spear through all three bronze rings, with one single throw. The middle ring hangs too low: the windlass on the right raises it. Throw from the low step with the two footprints. Hold {throw_weapon} to aim and let go to throw.",
            "All three rings have to touch the string above them. If the middle one hangs too high, keep hauling: it starts again at the bottom. The ring in the puddle is only a reflection."),
        ["trail_c6"] = new("Nine slabs, and one hour that no sundial shows.",
            "Step on four slabs in the right order, and on no other one. Begin at the slab with the cup. The boot in the frame shows the direction, the hook shows the shape of the way. Put the stone on the last slab so that it stays down, then pull up the lid of the spring.",
            "From the cup the toe points west: two slabs straight on. Then once around the corner, towards the setting suns."),
        ["trail_d1"] = new("Four tickets for the last boat. Each shows a piece of a village that is gone.",
            "Hang the four tickets so that their roofs form one unbroken line. One of them hangs the wrong way round and shows a hand: take it off and turn it over at the left end of the rope. Then run the rope with the crank on the right.",
            "Look at the edges: where one picture ends, the next one has to go on at the same height."),
        ["trail_d2"] = new("This bell only rang while the water was high.",
            "Raise the block of cork with the winch, up to where the water once stood. Then the five cords are tight. Pull the one that belongs to the right roof tile.",
            "The old water line still runs around the walls of the chapel, and the scale on the post is pale up to that height. The drawing at the ferry house marked the third tile."),
        ["trail_d3"] = new("This well gives more than water, if one knows whom to ask.",
            "Send the bucket into the miller's flour chute. Lower it to the iron ring halfway down: only there can the head of the well be turned. Point it at the right house, lower the bucket to the bottom, and haul it up.",
            "The ring is two steps down. The pictures on the rim stand for the houses around the well. A miller needs a millstone."),
        ["trail_d4"] = new("A small fish has to climb a very small mountain.",
            "Build a staircase of water for the fish: from left to right the four pools have to stand at 1, 2, 3 and 4. Each wheel raises the two pools beside it by 1. The lever on the right lowers the pool under the sieve by 1. The lever on the left lets the fish go.",
            "All pools begin at 1. Work from the right: the last wheel three times, the middle one once. After that only one pool is too high."),
        ["trail_d5"] = new("This wheel turns for nobody, and two ropes keep it at its work.",
            "The ropes hang behind the turning wheel. Cut both of them with the axe: throw it through the gap in the wheel. Everywhere else the boards stop it. Hold {throw_weapon} to aim and let go to throw. Press it again to call the axe back.",
            "Watch one full turn first, then throw just before the gap gets there. One rope hangs on the left, one on the right. The axe also cuts on its way back."),
        ["trail_d6"] = new("A boat that climbs a hill. Nobody in the village believed it, until it did.",
            "The screws between the rails only grip the boat at the right weight. The golden studs beside the track show it: 4 for the lower half, 2 for the upper half. Load the boat, pull the lever, and change the load at the stop halfway up.",
            "A stone weighs 2. Both stones for the lower half. Halfway up put one of them into the basket beside the track: it needs 2 as well. Do not stand in the boat, you weigh 3."),
        ["trail_e1"] = new("Somebody walked beside the deer and leaned on a stick.",
            "Three casts of tracks belong into three places. The picture above each place shows the rhythm of the steps: close together, far apart, or beside scratched bark. The real tracks run through the mud behind you. Swap the casts until all three fit.",
            "Do not go by size. The big hoof takes short steps. The little one had to run to keep up, so its prints lie far apart. The round mark is the end of the stick."),
        ["trail_e2"] = new("Five dead trees stand down there. One of them only pretends.",
            "Find the false tree among the five pale trunks below. Walk along the wall and watch them: the false one moves between the others. Turn the antler until its long tine points at it. That unlocks it. Then go down and swing the trunk aside.",
            "What is closer seems to move more as you walk. Four trunks stand in one row, the false one stands in front of them, nearer to the tower."),
        ["trail_e3"] = new("The bell asks a question. For years nobody has answered.",
            "Shoot the bell over the river with an arrow. The wall then calls three times: big, small, both together. Answer with the three levers. But do not repeat the question: the painting beside the levers shows the right order.",
            "In the painting the calf goes first, its mother follows, and at the end both are together."),
        ["trail_e4"] = new("Five stone hunters. As long as an eye is open, it misses nothing.",
            "Bring the wooden deer past all five stones. Each pull of the lever pushes it on to the next hurdle, right past one eye. Only pull while that eye is closed. If an open eye sees the deer, it runs back to the start.",
            "Always watch the next eye in front of the deer. Pull right after it has closed: then there is time enough."),
        ["trail_e5"] = new("Here the wind has learned to count, knot by knot.",
            "Tie the three cords to the three cleats so that all three rings hang at the same height. The longer a cord, the further away its cleat. Then throw the spear through all three rings with one throw, from the stone with the two hooves. Hold {throw_weapon} to aim and let go to throw.",
            "The knots show the length: one knot for the nearest cleat, three for the furthest. A ring that hangs too high is tied too far away."),
        ["trail_e6"] = new("A fence for the big ones, low doors for the small ones, and a mother who will not go alone.",
            "Bring the calf and the doe through both gates, together. Choose a picture with the handle, then let them walk. Branch: the calf slips through its next low door. Deer: the big gate opens for the doe. Hunter: both run back to the start.",
            "They have to meet between the two gates. The calf goes in first, the doe follows, and then the calf leads the way out."),
        ["trail_f1"] = new("Something breathes inside the mountain, slowly, as if it were asleep.",
            "One of these three pipes breathes by itself, and its breath clouds the polished plate above them. Find out which one it is, and fit the hose there. You can push the mitten over one pipe at a time.",
            "Cover one pipe after the other and watch the plate. If it stays clear, the mitten is on the right pipe. Push the mitten away again before you fit the hose."),
        ["trail_f2"] = new("The steam wants to get out. It only matters where it goes first.",
            "The steam has to push the copper pipe under the beam before it may escape at the top. A stone on the tread keeps the upper flap shut. The greatsword breaks the plug in the lower hole. The drawing beside it shows the order.",
            "First the stone onto the tread, then break the plug. When the copper pipe sits under the beam, take the stone off again."),
        ["trail_f3"] = new("Three cups of ice. Once they stood level, and the ice remembers it.",
            "Turn the three cups until the line frozen into each of them is level again. Every wheel turns two cups at once. Then let the lid down. Beside the bench you can look over the cups and compare the lines with the horizon.",
            "The order of the turns does not matter, only their number. After five turns a wheel is back where it began. From the start four turns in all are enough."),
        ["trail_f4"] = new("Last winter the water climbed over this hump all by itself.",
            "Make the spring flow over the hump again. Hang the copper weight on the right one of the three hooks. Fill the tube with the pump while the tap is closed. Then open the tap.",
            "Water only climbs over the hump if the tube is full and its far end hangs lower than the basin. The weight can pull that soft end down."),
        ["trail_f5"] = new("Three mouths for the wind, and somebody has closed all of them.",
            "Open all three shutters at the same time, then throw the spear through the three brass mouths with one throw. The picture above each hook shows which shutters the weight opens there. The clip holds the two outer shutters where they are. Hold {throw_weapon} to aim and let go to throw.",
            "One hook opens both outer shutters. Set the clip so that they stay open. Then move the weight to the hook for the middle one."),
        ["trail_f6"] = new("An old pump, half buried in the snow. It only has to get warm once.",
            "Let the three teeth fall into the wheel, one after the other. A tooth only falls while the needle points at its number: first 1, then 3, then 2. Steam raises the needle by 2, cold water lowers it by 1.",
            "The needle may never go above 3, or the steam blows out. Steam first and then water makes 1."),
        ["trail_g1"] = new("The ship lies on the beach, but its deck still remembers the harbour.",
            "Two posts stand in the trough, and the round panel above them has two holes. Turn the panel until each hole lies exactly over a post, then let it down. You can only see the holes in their reflection in the water.",
            "Do not mind the coast in the picture. Look for the two bright dots in the water: each of them has to meet a post."),
        ["trail_g2"] = new("Some leaves in this chart belong to a different sea.",
            "The coast on the chart jumps wherever a wrong leaf has been glued in. Fold the wrong leaves away until the coast, the route and the ship run on without a break. Then push the needle through.",
            "Two leaves are wrong. One of them cuts the ship in half."),
        ["trail_g3"] = new("The sea has written on these stones how high it once stood.",
            "One of the three mortar patches in the wall is hollow. Find it and break it with the greatsword. A beam swings out behind it: move its support with the crank until the beam lies level.",
            "The wall is as old as the older of the two breakwaters beside it, the half-fallen one. The hollow patch sits as high as the shells on that one."),
        ["trail_g4"] = new("Two gulls that have never moved, and still they can fly together.",
            "There are seven places along the rail. From one of them the two brass gulls merge into one, right in the opening of the rock arch. Look along the gulls from each place. When you have found the right one, pull the lever.",
            "Walk along the rail in one direction: the gulls come closer together, meet, and drift apart again. For the lever the place counts from which you looked last."),
        ["trail_g5"] = new("Out here there is only one thing to look at: the way back.",
            "Somebody has painted a hook on the cliff across the water. Set the two boards so that you see this hook through both slits. One slit moves sideways, the other one up and down. Look through to check, then pull the catch.",
            "Each slit has five positions and then begins anew. Change only one of them at a time, and look through after every step."),
        ["trail_g6"] = new("The pilot drew this coast twice: once for the land, and once for the sea.",
            "Make the table ready for the print. The chart has two sides, and the pilot came from the sea. The strip with the shallow rocks belongs on the side of the water, the notch on the side of the land. Then close the frame.",
            "Turn the chart over: it lies like the reflection at the wreck. Then the sea is on the left. The strip goes there, and the notch goes opposite, on the right."),
        ["trail_h1"] = new("The cart is long gone. Its rhythm has stayed in the road.",
            "Send the little cart along the model road and listen: at some stones it knocks, at one it stays silent. Step on the big slabs in the ground in the same pattern, and leave the silent one out. Then raise the bar with the lever.",
            "Knock, knock, nothing, knock. Begin at the end with the sign of the toll house, like the cart. The model was built from the other side, so there it is on the right."),
        ["trail_h2"] = new("Half a house stands on the edge. The other half lies at the bottom.",
            "Send the beam of light down the chimney. Swing the shutter and tip the mirror until the light falls into one of the two flues. One flue is blocked, so look down both of them first.",
            "Down the left flue you can see something green, far below: that one is open. The mirror sets the height of the light, the shutter its direction."),
        ["trail_h3"] = new("Three pots under three drips. The last one would like to sing.",
            "Fill the last pot, on the right, to the brim. A pot with a lid catches nothing: its water runs on into the next pot. The middle pot has a crack and leaks to that side, but you can turn it. And the last pot has a second hole further down.",
            "One lid belongs on the lower hole of the last pot. Then all three drips have to end up in that pot, the middle one through its crack."),
        ["trail_h4"] = new("Down here lies the window. Up there hangs its other half.",
            "Make this window fit the half shutter that still hangs up on the rim. Where that one has a slat, this one needs a gap, and the other way round. Look up to the rim, fold the slats up or down, then raise the window with the lever.",
            "The two halves face each other, so everything is mirrored. Count the slats from the red hinges on both of them."),
        ["trail_h5"] = new("A bird of cloth, and four hoops up into the wind. It only knows one rhythm.",
            "Set the four flaps, then let the bird go. A raised flap lifts the bird through its hoop, a flat one lets it pass. The strip on the rail shows the pattern, from the bottom to the top. When the bird is through, ride the wind after it with the glider.",
            "The left handle belongs to the lowest hoop. The pattern is the one of the little cart and of the singing pot: two, a gap, one."),
        ["trail_h6"] = new("The water runs down. The call wants to go up.",
            "Send the bird's call through the pipe, from right to left, against the water. Turn both bends so that their wide, red mouths catch the call. Then pull the plugs at both ends and strike the drum. The bends only turn while no water presses on them.",
            "The call comes from the right, so both red mouths have to face right. Pull the left plug first, so that the water can get out, and the right one last."),
        ["trail_j1"] = new("A bag of letters hangs on the wrong side of this grille. So close, and so far.",
            "When the cart rolls down, it can pull the loop of rope up in front of the grille. Glide from the wooden ramp through the raised loop to free the bag. Then wind the cart up so that the bag comes along. The peg decides which way the line pulls.",
            "The peg has two grooves. With the line under the peg the loop goes up. With the line over the peg the bag comes up to the cart."),
        ["trail_j2"] = new("Two of them crossed this wet field. They went different ways and arrived together.",
            "Bring the calf and the doe across both ditches. Turn the drawing until the boot fits the painted gate. Lay the plank over the first ditch, put the staff into the ground beside it, and decide who goes first. The tracks in the field show the way.",
            "The heel belongs at the gate. Follow the small prints: where they turn aside, the calf needs the plank. The staff swings the plank over to the second ditch, but only after the calf has crossed."),
        ["trail_j3"] = new("Nine pans of salt, and a message that can only be read in white.",
            "Make exactly three pans white: those under the three holes of the mask. All the others have to be wet. Each bucket changes its own pan and the pans directly beside it, from white to wet or back. Then lower the mask.",
            "The arrow on the beam points north, so the mask lies over the pans like a map. The order of the buckets does not matter, and tipping one twice changes nothing. From the start six buckets are enough."),
        ["trail_j4"] = new("This wire broke on a cold day. It has to be mended on a hot one.",
            "Rivet the broken wire. Let steam in: hot iron grows and closes the gap. Hold it there with the pawl. Set the four pins to the rhythm of the knocks, and let the knocks in to drive the rivet. At the end the iron has to cool down.",
            "The knocks come as two, a gap, one: a raised pin passes a knock on, a lowered one fits the gap. And shut the steam off before the cold water comes."),
        ["trail_j5"] = new("Four sit at this table, and there is a bowl for a fifth.",
            "Seat the four guests in the right order, then sit down with them. The pictures behind the bench show who sits where: the loaf is the baker, the hoof the herder, the boat the pilot, the mitten the miner. The baker and the herder share the bread, so they sit side by side.",
            "Read the pictures from left to right. An empty circle is a seat for somebody else. Every crossing you solve adds a picture, and two of them are enough."),
    };
    // [/texts]

    public static Page Of(string id) => Pages.GetValueOrDefault(id);

    // ---- what is missing --------------------------------------------------------------------------------------
    private static bool Did(string id) => GameState.Done.Contains(id);

    /// <summary>A tool, and the dungeon in which it waits.</summary>
    private static Need Tool(string item, string what, string dungeon) => new(() => Satchel.Has(item), () => T("{0}   (dungeon: {1})", T(what), T(Atlas.Of(dungeon).Name)), true);
    private static readonly Need Glider = Tool("glider", Key("the glider"), "dungeon_1_monastery"), Bow = Tool("bow", Key("the bow"), "dungeon_2_lighthouse"), Axe = Tool("axe", Key("the axe"), "dungeon_3_mill"),
        Greatsword = Tool("greatsword", Key("the greatsword"), "dungeon_4_crypt"), Spear = Tool("spear", Key("the spear"), "dungeon_5_forge");

    /// <summary>A part that one of these puzzles gives.</summary>
    private static Need Part(string what, params string[] from) => new(() => from.Any(Did), () =>
    {
        var first = Atlas.Of(from[0]);
        string numbers = from.Length == 1 ? first.Number.ToString() : T("{0} or {1}", first.Number, Atlas.Of(from[1]).Number);
        return T("{0}   (puzzle {1} of “{2}”)", T(what), numbers, T(Atlas.TrailOf(first.Trail).Title));
    });
    private static Need Event(string what, Func<bool> met) => new(met, () => T(what));

    private static readonly Need Lake = Event(Key("a lower lake: shoot the bronze disc in the lake with an arrow"), () => Did(Sluice.Id));

    private static readonly Dictionary<string, Need[]> Needs = new()
    {
        ["trail_a2"] = new[] { Part(Key("the iron hub"), "trail_a1") },
        ["trail_a3"] = new[] { Bow, Event(Key("the three chimes high up in the oak: hit all of them with arrows"), () => Did("old_oak") || Chimed?.Invoke() == true) },
        ["trail_a6"] = new[] { Part(Key("the ramp"), "trail_a2"), Part(Key("the strip with three seats"), "trail_a3", "trail_a4"), Part(Key("the shoe of the brake"), "trail_a5") },
        ["trail_b2"] = new[] { Glider },
        ["trail_b3"] = new[] { Bow, Event(Key("light in both lamps on the cliff: light them with arrows"), () => Did("two_lamps") || Did("trail_b3") || LampsLit?.Invoke() == true) },
        ["trail_b4"] = new[] { Part(Key("the reel of thread"), "trail_b1") },
        ["trail_b5"] = new[] { Axe },
        ["trail_b6"] = new[] { Part(Key("the reel of thread"), "trail_b1"), Part(Key("the striped line"), "trail_b2", "trail_b3"), Part(Key("a brass cam"), "trail_b4", "trail_b5"), Glider },
        ["trail_c3"] = new[] { Part(Key("the strip of soot"), "trail_c1"), Part(Key("the frame with three slits"), "trail_c2") },
        ["trail_c4"] = new[] { Axe },
        ["trail_c5"] = new[] { Axe, Spear },
        ["trail_c6"] = new[] { Part(Key("the plate with the boot"), "trail_c3"), Part(Key("the tile with the hook"), "trail_c4", "trail_c5") },
        ["trail_d2"] = new[] { Part(Key("the handle of the winch"), "trail_d1"), Lake },
        ["trail_d3"] = new[] { Lake },
        ["trail_d4"] = new[] { Part(Key("water for the pools"), "trail_d2"), Part(Key("the copper sieve"), "trail_d3") },
        ["trail_d5"] = new[] { Axe },
        ["trail_d6"] = new[] { Event(Key("the running mill: finish the dungeon in the lake"), () => Did(DrownedMill.Story)), Part(Key("water for the upper screw"), "trail_d4"), Part(Key("the brake for the lower screw"), "trail_d5") },
        ["trail_e3"] = new[] { Part(Key("the two calls of reed"), "trail_e1"), Bow },
        ["trail_e5"] = new[] { Part(Key("the key shaped like a hoof"), "trail_e1"), Axe, Spear },
        ["trail_e6"] = new[] { Part(Key("the lever behind the branches"), "trail_e2"), Part(Key("the two tracks for the walkers"), "trail_e4"), Part(Key("an open bolt"), "trail_e3", "trail_e5") },
        ["trail_f2"] = new[] { Part(Key("the warm breath of the mine"), "trail_f1"), Greatsword },
        ["trail_f4"] = new[] { Part(Key("the copper weight"), "trail_f3") },
        ["trail_f5"] = new[] { Part(Key("the copper weight"), "trail_f3"), Axe, Spear },
        ["trail_f6"] = new[] { Part(Key("the steam"), "trail_f2"), Part(Key("the cold water"), "trail_f4", "trail_f5") },
        ["trail_g2"] = new[] { Part(Key("the brass needle"), "trail_g1") },
        ["trail_g3"] = new[] { Greatsword },
        ["trail_g5"] = new[] { Glider },
        ["trail_g6"] = new[] { Part(Key("the pilot's chart"), "trail_g2"), Part(Key("the strip with the shallow rocks"), "trail_g3", "trail_g5"), Part(Key("the notch"), "trail_g4") },
        ["trail_h5"] = new[] { Part(Key("the tight cord from the house on the rim"), "trail_h2"), Part(Key("the window that stands upright"), "trail_h4"), Part(Key("the strip or the roll with the rhythm"), "trail_h1", "trail_h3"), Glider },
        ["trail_h6"] = new[] { Part(Key("the call of the bird"), "trail_h5") },
        ["trail_j1"] = new[] { Part(Key("the iron drum"), "trail_a6"), Part(Key("the mail kite"), "trail_b6"), Glider },
        ["trail_j2"] = new[] { Part(Key("the drawing of the field"), "trail_c6"), Part(Key("the two wooden deer"), "trail_e6") },
        ["trail_j3"] = new[] { Part(Key("salt water in the channels"), "trail_d6"), Part(Key("the slate mask"), "trail_g6") },
        ["trail_j4"] = new[] { Part(Key("the steam from the peaks"), "trail_f6"), Part(Key("the knocks from the river"), "trail_h6") },
        ["trail_j5"] = new[] { Event(Key("two of the four crossings: puzzles 1 to 4 of “The Long Way Home”"), () => Enumerable.Range(1, 4).Count(i => Did($"trail_j{i}")) >= 2) },
    };

    /// <summary>Set by the trails while the island is open: the chimes ring and the lamps burn before anything of it is solved.</summary>
    internal static Func<bool> Chimed, LampsLit;

    private static IEnumerable<Need> Open(string id) => Did(id) || !Needs.TryGetValue(id, out var needs) ? Array.Empty<Need>() : needs.Where(n => !n.Met());
    /// <summary>Everything that is still missing for a puzzle, in the language of the player: first the tools, then the parts.</summary>
    public static List<string> Missing(string id) => Open(id).OrderBy(n => n.Tool ? 0 : 1).Select(n => n.What()).ToList();
    /// <summary>The same without the tools: what the machine itself lacks.</summary>
    public static List<string> Parts(string id) => Open(id).Where(n => !n.Tool).Select(n => n.What()).ToList();
    /// <summary>The machine has all its parts.</summary>
    public static bool Complete(string id) => !Open(id).Any(n => !n.Tool);

    // ---- what has been read --------------------------------------------------------------------------------------
    /// <summary>Marks the hint in the log.</summary>
    public static readonly string HintHead = Key("Hint");
    /// <summary>The hero has seen the note of this puzzle.</summary>
    public static bool Read(string id) => Of(id) is { } page && Chronicle.Words.Exists(w => w.Spot == id && w.Text == page.Task);
    /// <summary>Map and log may show the note: it has been read at its question mark, or there is nothing left to give away.</summary>
    public static bool Shows(string id) => Did(id) || Read(id);
    public static readonly string Unread = Key("You have not read the question mark there yet.");
    /// <summary>The hero has asked for the hint.</summary>
    public static bool Hinted(string id) => Of(id) is { } page && Chronicle.Words.Exists(w => w.Spot == id && w.Text == page.Hint);
    /// <summary>These words belong to the note itself, and the log shows them there.</summary>
    public static bool Holds(Chronicle.Word word) => word.Spot != "" && Of(word.Spot) is { } page && (word.Text == page.Task || word.Text == page.Hint);

    public static void Remember(string id, bool hint)
    {
        if (Of(id) is not { } page || Atlas.Of(id) is not { } place) return;
        if (Atlas.Posts.TryGetValue(id, out var post)) Chronicle.Discover(id, post);
        Chronicle.Write(Atlas.TrailOf(place.Trail).Title, id, hint ? page.Hint : page.Task, hint ? HintHead : "");
    }
}
