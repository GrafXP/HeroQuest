# HeroQuest: game plan

Draft 2, 22 December 2026, last changed on 23 December. The island is being built now, section by section; section 6 says how far it is.
**Decided** means you said so. Everything else is a proposal to change or throw out. All names are working titles.

![World map](world-map.png)

## 1. Decided

- A personal project. No release work.
- A compact open world.
- All dungeons in the game are new.
- One item per dungeon.
- The story moves forward from dungeon to dungeon, so they have a fixed order.
- Every dungeon entrance is blocked by something that needs an item from an earlier dungeon.
- The island is one piece, without loading screens. It keeps the size of the map, 1200 by 1000 m.
- **Every dungeon is a scene of its own**, like the two test dungeons. The hero walks through a door on the island, the picture goes dark for a moment, and the first room is there.
- The hero can swim. There is no horse; instead the island is full of animals that can be hunted.
- Day and night pass, and monsters come in the night.
- The hero has an inventory, with healing items and quest items.
- The wardens are the lock, not the threat. The hero opens it without knowing.
- The order of the dungeons, their themes and their items are final.
- The open land has at least 25 kinds of enemies, in camps and roaming, up to huge sub-bosses that hide in it. Every kind has a pattern that can be learned. See [enemies.md](enemies.md).

What has to be built for all this is in [mechanics.md](mechanics.md).

## 2. Story

Long ago, five wardens sealed something beneath the land. So that none of them could ever give in and open it, they locked each other in: **each warden's door opens only with what the warden before carries.** That is why the order exists, and why every lock is where it is.

| Part | Dungeons | What the player believes | What the land shows |
|---|---|---|---|
| Beginning | 1 and 2 | The land is failing and the wardens are to blame. The first door has been broken open. | Something returns after each victory. The Sink in the middle gets a little deeper. |
| Middle | 3 and 4 | It is working, but the price grows. | Cracks run out from the Sink. Murals show the wardens facing *inwards*, as guards. |
| Turn | after 4 | The wardens were not the threat. They were the lock, and the hero has been opening it. | The ground at the Sink breaks away. |
| End | 5 and 6 | The fifth warden does not fight to keep the hero out, but to see if they are strong enough, and then hands over the spear. | The hero goes down to finish what the five could not. |

It is told through murals, places and changes in the land, with little text.

**The nights.** The monsters of the night climb out of the Sink. In the beginning there are few. With every dungeon the hero finishes, the Sink opens further and the nights get worse. The player feels that something is wrong long before the murals say so.

## 3. The chain

The hero starts with sword, shield and climbing.

| # | Dungeon | Map | Main idea | Entrance blocked by | Opened with | Gives |
|---|---|---|---|---|---|---|
| 1 | Cliff Monastery | C7 | Weights and counterweights | Nothing, the door is broken | | **Glider** |
| 2 | Lighthouse | A6 | Light beams and mirrors | A gorge too wide to jump | Glider | **Bow** |
| 3 | Drowned Mill | I6 | Water levels and wheels | A gate switch far out over the water | Bow | **Axe**, with throw and recall |
| 4 | Overgrown Crypt | J3 | Roots that retreat from light | A door bound shut with roots | Axe | **Greatsword** |
| 5 | Forge in the Snow | F2 | Heat, cold and molten metal | A walled-up tunnel | Greatsword | **Spear** |
| 6 | Beneath the Land | F5 | All earlier ideas together | Five seals in a row, pierced by one throw | Spear | The ending |

Each dungeon first teaches its item in a safe place, then asks for it in puzzles, then in the fight with its warden. From dungeon 3 on, puzzles also mix in the items found before.

## 4. The entrances

The map was checked against how the hero moves today: running at 5 m/s, gliding up to 130 m on full stamina, climbing up to 15 m without a rest.

1. **Cliff Monastery.** The way up is the first test of climbing: about 40 m of climbing from the meadow, in four stages of 8 to 12 m with a rest after each. (Whoever does not want to climb the first step can walk around it in the south.) The broken door is the first question of the story.
2. **Lighthouse.** From the crown of the monastery a path leads down the ridge and over a rope bridge to a terrace 66 m above the sea, with the lighthouse straight ahead. The gorge is 89 m wide. The glide loses 23 m of height and two thirds of the stamina, and arrives with 15 m to spare. The way back is a 111 m glide from the lamp room. It needs 85 % of the stamina, so it is the bolder of the two. The hero can swim to the rock, but its walls are 22 m of smooth stone without a hold. The only way in is from above.
3. **Drowned Mill.** The mill stands on a rock in the lake, and its door lies five metres below the water. There is no diving. The rooms above can be reached by ferry or by swimming, and from there one looks down into the flooded hall. The switch is on a pillar in the lake, 57 m from the shore and too smooth to climb. An arrow opens the dam, the lake falls, and the old village, its road and the door come free.
4. **Overgrown Crypt.** It lies under a mound, and the oldest tree of the wood stands on it. Four roots as thick as an arm bind its door. Every other weapon bounces off, so the player can find it early and remember it. Behind the door a stair winds around the taproot, down to pale roots that shrink from the light. They are met before, at a hollow tree nearby.
5. **Forge in the Snow.** The tunnel is bricked up and firelight shines through the gaps. Only the greatsword breaks the wall.
6. **Beneath the Land.** Five seals hang one behind the other in the arches of a pier at the northern rim of the Sink. They break only if all five are struck in one throw. Until then, whoever climbs down finds a great seal of stone, held shut by the chains of the wardens who have not let go yet. When the seals are broken nothing holds it any more, and it sinks with the hero to the door below. The door at the bottom leads into the last dungeon.

## 5. The world

One island, 1200 by 1000 m. Running across takes 4 minutes. The Sink lies in the middle and can be seen from nearly everywhere, and the story runs around it: from the west across the south to the east, then north and back to the middle. Every region can be entered from the start; only the dungeons and the secrets are locked.

| Region | Map | Character | Dungeon |
|---|---|---|---|
| Home Meadows | D8 to G9 | Gentle start, old oak, first barrow | |
| High Cliffs | B6 to D8 | Two steps of rock above the sea | 1, and the way to 2 |
| Grey Moor | B3 to D5 | Bog, standing stones, few trees | |
| Forge Peaks | C1 to H2 | Snow, ridges, the highest viewpoint | 5 |
| Rootwood | I1 to K4 | Dense forest that swallows its paths | 4 |
| Mill Water | H5 to J7 | Lake, river, ferry house | 3 |
| Salt Coast | J7 to K9 | Beaches, ruins, a long spit of land | |
| The Sink | E4 to G6 | Dead ground, cracks, five standing seals | 6 |

**Story route.** Running time without fights, puzzles or detours:

| Leg | Distance | Time |
|---|---|---|
| Start to Cliff Monastery | 320 m | 1.1 min |
| Monastery to Lighthouse | 207 m, partly by glider | 0.7 min |
| Lighthouse to Drowned Mill, past the Sink | 735 m | 2.4 min |
| Mill to Overgrown Crypt | 316 m | 1.1 min |
| Crypt to Forge | 431 m | 1.4 min |
| Forge to the Sink | 215 m | 0.7 min |

The long leg from the Lighthouse to the Mill passes the Sink on purpose. It is the first time the player sees from close up what is happening there.

**What each dungeon gives back**

1. The wind: updrafts rise along the cliffs and make travel faster.
2. The light: at night the beam shows ways over the sea, and the monsters stay out of it.
3. The river: it runs again, and the mill and its bridges work.
4. The wood: it draws back and opens its old roads.
5. The forge: it burns, ice melts and the high pass is free.

And every time the Sink grows a little deeper.

**Camps** are places to rest and to return to: Home fire, Pilgrims' rest, Moor fire, Edge camp, Ferry house, Woodcutters' camp, Miners' hut, Salt huts.

### Secrets

Three for each item, most of them in regions the player already knows. They are the reward for coming back. What they hold is still open: hearts, stamina, more arrows, or a pocket for the satchel.

| Needs | Places |
|---|---|
| Glider | Skerry below the high cliffs (B8), sea stack in the east (L6), ledge below the summit (G2) |
| Bow | Two lamps in the cliff wall (D6), chimes in the old oak (H8), bell across the river (H4): its vault only stays open while the echo lasts |
| Axe | Raised rope bridge (I9) to a rock in the gorge, root cellar on the moor (C3), hanging basket at the cliff (C8) |
| Greatsword | Barrow in the home meadow (F8), cracked sea wall (K8), old gallery (D2) |
| Spear | Three knots in the wood (K4), row of moor stones (C3), three icicles in a row (H2) |

## 6. One island without loading, and a scene for each dungeon

The island is one piece: whoever sees a place can walk there. This works if three things are done differently from today's test meadow, which builds everything at once. The meadow is 140 by 140 m and holds 103,000 tufts of grass. The island has 35 times as much land, so the same method would mean 3.6 million tufts and a long wait at the start.

| Part | How it works | Why it is enough |
|---|---|---|
| Ground | One tile for each square of the map, 102 with land. Near tiles are detailed, far ones coarse, and all are always there. | The whole island stays visible, so the Sink and the lighthouse can guide the player. |
| Grass, stones, small things | They exist only around the hero and move along. | Grass already fades out at 38 m. Within that circle there are about 24,000 tufts, a quarter of what the meadow holds now. |
| Enemies, camps, secrets | They wake when the hero comes near and sleep when the hero has gone. | Only a few are close at any time. |

**The dungeons are scenes of their own** (decided on 23 December; before, they were to lie under the island). A door on the island leads in, with a short fade, and the same door leads out again. A dungeon the size of the Belfry takes about a third of a second to load, so the dark moment is short.

What this gives, and what it asks for:

- **A dungeon does not have to fit into the ground.** It may be larger than the hill it stands in, and nothing has to be dug for it. It has its own light, haze, music and sky.
- **Only one of the two is loaded.** While the hero is inside there is no island: its clock stands still, no animals move and nobody comes in the night. The hour outside is the same when the hero comes out.
- **The door on the island is a real place.** What blocks it, and what is seen behind it, stays on the island. A step inside the frame starts the change.
- **Some things have to look the same on both sides,** or the two do not belong together: the stone and colours of the front, the direction in which the hero walks through the door, and the hour, if a room has a window.
- **What happens inside is remembered by name** (`GameState.Done`). The island looks at these names when it is built, so a finished dungeon can change the land.
- The view reaches 600 m today. The island measures 1560 m corner to corner, so far things need simple versions, and haze helps.

**Measured on a GTX 1070 Ti at 1600 by 900.** After the scenery pass, 24 fixed views in `tools/look_world.gd` ran at 176 to 300 frames per second with VSync off. The land took 0.97 seconds to build. The earlier tour used different views and recorded 210 to 340 frames per second and a half-second build.

### How far it is

![Progress](world-progress.png)

`uv run docs/world_progress.py` draws this from the code of the game: green with a tick is built, hollow is planned.

The ground, water, paths, bridges, forests and rocks of the whole island are there and can be walked. What makes a region a place is built section by section:

| Section | State |
|---|---|
| 1. Home Meadows | Done: the five stones at the start, Home fire, barrow, old oak, wreck and jetty, two Gnarl dens, field walls, lookout |
| 2. High Cliffs | Done: the climb in four stages, Pilgrims' rest, the monastery with its broken door, the lift to the crown, ridge path, terrace, lighthouse with stairs to the lamp room, three secrets, a pair of Whistlers |
| 3. The Sink | Done: cliffs, cracks and a ledge down to the floor, five wardens whose chains fall one after the other, the pier with the five seals, the great seal, the door under it with a landing and a plate that calls the seal, a cellar behind the waterfall, the broken road with half a house, a wind that rises from the depth, three dens |
| 4. Mill Water | Done: the lake that falls, the dam, the switch, the rope ferry, the drowned village with its chapel, the mill with hall, rooms, wheel and garden, the bell vault, the raised rope bridge, two fishing stages |
| 5. Rootwood | Done: the Elder Root on its mound, the bound door with the stair below, the canopy way with a hut, a nave of roots over the swallowed road, the woodcutters' yard, the hollow giant with roots that fear the light, the three knots, the hunters' beach |
| 6. Forge Peaks | Done: the road up to the walled-up forge with its firelight, the miners' way in seven climbs with shelter and terrace, the ropeway, the frozen lake, the high pass full of ice, the ridge to the summit, the great chimney, the three icicles, the old gallery |
| 7. Grey Moor | Done: the bog that gives way, with its three isles, the hut and the sunken road of logs, the peat cut, the root cellar, the row of stones that lines up with the evening sun, the stair up the rock, the bench above the western cliffs, the mist, a rod in the middle of the stone circle |
| 8. Salt Coast | Done: the beach behind the jaws of a whale, the spit and its lagoon, the walled-up gate and the tide that begins when it is broken, the bones in the hand, the pier, the bow of a ship, the salt works with its wind pump, the white rock and the pilot's rock with their winds |

**Enemies** are not bound to the sections: 28 kinds live on the whole island, in ten camps, about 120 roaming groups and six lairs of giants. The camps give the unfurnished regions a first goal each. [enemies.md](enemies.md) has the places and the patterns.

**Dungeons:** all six are built, the Cliff Monastery ([its room book](dungeons/01-cliff-monastery.md), 20 rooms and the Bearer), the Lighthouse ([its room book](dungeons/02-lighthouse.md), 20 rooms and the Lamplighter), the Drowned Mill ([its room book](dungeons/03-drowned-mill.md), 21 rooms and the Ferryman), the Overgrown Crypt ([its room book](dungeons/04-overgrown-crypt.md), 21 rooms and the Gardener), the Forge in the Snow ([its room book](dungeons/05-forge-in-the-snow.md), 21 rooms and the Smith) and Beneath the Land ([its room book](dungeons/06-beneath-the-land.md), 22 rooms and the Borrower). With it the story has an end, and the island stays open afterwards.

**Small puzzles:** 39 of the 53 planned in [overworld](overworld/README.md) are built: the baker's cart, the mail kites, the hours of the moor, the deer of Rootwood, the last boat of the drowned village, the pilot's two charts, and the three crossings where these trails meet.

The toll house and old farm also stand along the inland routes. The hero swims in the lake, the rivers and along the coast, and about 40 m out the sea carries everybody back. Campfires set a return point, and the huts have closed doors. On a new journey the hero starts with sword and shield. The glider hangs inside the monastery, the bow below the lighthouse, the axe below the mill, the greatsword in the crypt, the spear in the forge, the torch at the Home fire. So the chain can be walked from the first gift to the last. 24 kinds of animals live on the whole island, each where the land suits it, and can be hunted. Food grows all over the island, twenty-one coffers hold provisions and more, and three lost pieces complete the painting in the Sink.

## 7. What we have and what is missing

**Usable as it is:** the hero with all moves, all five weapons, throwing and recall, the glider, 32 kinds of enemies, the boss framework, music that follows the action, and the test tools.

**Usable in new dungeons:** vents, moving platforms, ropes and drawbridges, sliding stones, wind sails, gongs and bells, stones that rise, cracked walls, pendulums, gates and latches, things to carry, throw and push, plates that sink, scales, a lift with a counterweight.

**The two existing dungeons**, the Breathless Vault and the Hourless Belfry, stay as test grounds. They are not part of the game.

**Missing:**

- people, if there are to be any (see the open questions)
- enemies that find their way over longer distances (they now walk around trees, rocks and tents)
- what is not marked as built in [mechanics.md](mechanics.md)

## 8. Open questions

1. **Old dungeons:** is it right to leave both out of the game?
2. **What the secrets hold:** for now the barrow, the two lamps, the skerry, the bell vault, the three knots, the old gallery, the row of moor stones and the sea wall give a heart vessel, the old oak, the hanging basket, the rock in the gorge, the great chimney, the three icicles, the root cellar, the hut in the bog and the white rock a breath vessel. Is that right?
3. **The thing beneath the land.** Built as a proposal: the Borrower has no weight and no shape of its own, and holds on to what others leave behind. The hero does not kill it with a blade but gives it three things that it cannot carry. Is that the right end for this story? Its [room book](dungeons/06-beneath-the-land.md) says how it is told.
4. **The sea:** a current now turns swimmers back about 40 m from the coast. Is that right, or should strong swimmers get further? And should strength come back while the hero holds still in the water?
5. **Secrets at sea:** the skerry was meant for the glider, so basalt columns keep swimmers out. The white rock in the east has got the same. Or should there be more than one way?
6. **People:** quest items need someone who asks for something. Proposal: one person at each of the eight camps, each with one short task and few words. Or nobody at all, and quest items are only keys and finds.
7. **The Sink breathes.** This is new and only a proposal: every 22 seconds a cold wind rises from the depth and carries a glider out. It suits a thing that sleeps below, and it is the quick way up. Should it stay?
8. **The five chains.** Decided and built: one chain falls with each finished dungeon, and the eye of that warden goes out. So the rim shows how far the story is, and the player sees what they are doing long before anyone says it. The five seals on the pier are the last hold. Still open: is the moment right? The chain falls a few seconds after the hero has come out of the dungeon, and is heard from afar.
9. **Falling.** A fall never hurts. So the shortest way into the Sink is a jump of 75 m. Should high falls cost hearts?
10. **How hard are the nights?** For now one or two Umbers come about every 30 to 60 seconds to whoever walks in the dark. Too many, too few?
11. **The river.** The plan says that dungeon 3 gives the river back. Proposal: the lake stays low for good, and when the hero comes out of the mill the wheel turns in the old river and the machinery runs again.
12. **Food.** Is it right that the satchel holds six kinds and five of each? And that eating is safe inside the satchel, but takes a moment outside?
13. **Animals.** Are bears, wolves and boars strong enough? Should seals, otters and foxes be fair game, or left alone?
14. **The loan.** Whoever leaves the forge early has given the spear back, and it lies on the anvil again. Is that understandable, or is it annoying? Falls into the slag cost nothing, glowing castings cost one heart. The Smith never takes the last heart. Is that right?
15. **The bog.** Going under costs one heart, as drowning does. Is it fair that running makes one sink faster? And is the white cotton grass clear enough as a sign, without anybody saying so?
16. **The tide.** Breaking one wall lets the sea of the whole island go out and come in, twice a day. Low water falls on the two hours at which one gets up from a camp fire. Is 2.6 m the right measure, and should other places on the coast use it?
17. **The hand.** At the bottom of the lagoon five furrows run in to the bones of a whale, as if something had held on to it. It is the first hint at what lies beneath the land, and follows the story proposal of the last dungeon. Should it stay?
18. **After the end.** The nights are quiet, nobody climbs out of the ground any more, and the Sink has a steady draught instead of a breath. Is that a reward, or is the island too empty then? Camps, roaming groups and giants stay.
19. **Enemies.** Is the way to the first dungeon too crowded, or too empty? Are the giants the right size for a hero with five hearts? Each of them leaves a vessel, six in all: too generous?

## 9. Next planning steps

1. Answer the open questions and settle the story.
2. Correct the map: regions, distances, secrets. (The path from the moor to the forge has moved inland; before, it ran through the sea and over a mountain spur.)
3. Plan each dungeon on paper, one at a time: rooms, puzzles, how the item is taught, the warden.
4. Build and try the mechanics in a test area, in the order given in [mechanics.md](mechanics.md).

## About the map

Every place is a line of numbers in metres in `docs/world_plan.py`, and the shape of the ground is computed there. `uv run docs/world_map.py` draws `docs/world-map.png` from it, and prints the distances and whether the glides still work. `uv run tools/gen_world.py` builds the ground of the game from the same numbers. So after changing a place, run both.
