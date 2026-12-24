# Mechanics to build

Draft 7, 23 December 2026. **Steps 1 to 5 are built:** day and night, resting at fires, the torch and the monsters of the night (3 to 6), then the satchel, food and remedies, quest items and finding things (13 to 16), then swimming (1), then animals and hunting (2), then carrying and weights (7, 8). Saving, the pause and the volume (19) are built as well, ahead of their step. All of it can be tried in the yard and the pond of the test meadow and works on the island. This list comes from the story and the six dungeons in [game-plan.md](game-plan.md), compared with what the code can do today. Everything here gets built and tried in a test area before it goes into the island.

## What the hero can do today

Walk, run, sprint, jump, roll, crouch, climb, pull up, glide. Five weapons with combos, spin and plunge, blocking, lock-on, bow, throwing and recall. In the test area everything is owned from the first minute; a new journey starts with sword and shield.

**Since step 1:** a torch in the left hand, resting at a fire, and a key for using things.
**Since step 2:** a satchel with four pages, eating from the hand, holding up what was found, coffers with and without a key.
**Since step 3:** wading, swimming on the surface, currents, pulling up out of the water, and going under without strength.
**Since step 4:** sneaking up on animals, hunting them with every weapon, catching small ones by hand, roasting the catch and sewing pockets at a fire.

**Enemies:** Gnarl, Clinker, Whistler, the Umber at night, and five bosses in the test dungeons. Of the animals, wolves, bears, boars and pike attack.
**Machines:** gates, latches, vents, moving platforms, ropes and drawbridges, sliding stones, wind sails, gongs and bells, rising stones, cracked walls, pendulums, plates that sink, scales, a lift with a counterweight.
**Partly there:** hearts and arrows can be picked up and work at once.
**Since step 5:** lifting, carrying and throwing jars, stones and irons, pushing and pulling blocks, and machines that go by weight.
**Not there at all:** light as a tool.

## The list

### A. Moving through the land

| # | Mechanic | What it includes | Needed for |
|---|---|---|---|
| 1 | **Swimming** (built) | Swim and swim fast on the surface, stamina, climbing out, soft landing after a fall, currents that push, running out of strength means waking up on the shore. No diving and no fighting in the water. | Coast, lake, dungeon 3 |
| 2 | **Animals and hunting** (built, in place of the horse) | 24 kinds on land, in the air and in the water. Some flee, some stand their ground, some attack. They see and hear the hero, and sneaking helps. Meat, fish, hides and feathers. | An island that is alive between the places of the story |

### B. Day and night

| # | Mechanic | What it includes | Needed for |
|---|---|---|---|
| 3 | **Day and night** (built) | Sun, moon, stars, colours of the sky, light and music that follow. Proposal: one day lasts 24 minutes, 8 of them night. | The whole land |
| 4 | **Monsters of the night** (built: the Umber) | They climb out of the ground near the hero after dusk and crumble at dawn. They keep away from fire. A new kind of enemy. Every finished dungeon makes the nights harder. | The story: they come from the Sink |
| 5 | **Camps and fire** (built) | Resting until morning, healing, return point. The light of the fire is safe ground. | Camps on the map |
| 6 | **Torch** (built) | Lights the way, sets things on fire, keeps monsters at a distance. It takes the place of the shield. | Night, dungeons 4 and 5 |

### C. Things for the dungeons

| # | Mechanic | What it includes | Needed for |
|---|---|---|---|
| 7 | **Carrying and pushing** (built) | Lift, carry, put down and throw stones, jars and weights; push heavy blocks | Dungeon 1 |
| 8 | **Weights** (built) | Scales, lifts with counterweights, plates that sink. The hero counts as weight too. A first lift runs at the Cliff Monastery (`Hoist.cs`), a second one sinks in the Sink (`GreatSeal.cs`). A wet stone remembers the one step that was taken last, with its weight (`WetStone`). | Dungeon 1 |
| 9 | **Beams and mirrors** (built) | A beam of light that can be turned with mirrors and opens things it falls on | Dungeons 2 and 4 |
| 10 | **Changing water** (built) | Water that rises and falls, currents, wheels, things that float | Dungeon 3 and its entrance |
| 11 | **Roots** (built) | The axe cuts them, light drives them back, in the dark they grow again | Dungeon 4 and its entrance |
| 12 | **Heat and cold** (built) | Hot floors, ice that melts, metal that flows and hardens. No gauge for freezing or burning: heat and cold act on things, not on the hero | Dungeon 5 |

### D. What the hero carries

| # | Mechanic | What it includes | Needed for |
|---|---|---|---|
| 13 | **Finding items** (built) | The hero starts with sword, shield and climbing and gets the rest one by one, with a proper moment for each | The chain |
| 14 | **Inventory** (built: the satchel) | One screen that pauses the game, with four pages: arms, food and remedies, quest items, treasures. Works with keyboard, mouse and gamepad. Limited room for food, none of the rest can be lost. | Everything below |
| 15 | **Healing items** (built) | Fruit, herbs and bread restore hearts, other things restore stamina, fight fatigue or hide the hero from Umbers. (Built. Food against cold and heat turned out not to be needed.) One key uses the chosen item without opening the inventory; eating takes a moment, so it is a risk in a fight. They grow on the island, lie in jars and are dropped by monsters. | Long nights, longer dungeons |
| 16 | **Quest items** (built: one key, three parts of a mural) | Dungeon keys, parts of the murals, things that belong to someone. Each has a short text and disappears when it is used. | The story, locked rooms, secrets |

### E. The frame that holds the story

| # | Mechanic | What it includes | Needed for |
|---|---|---|---|
| 17 | **A land that changes** (built: the wind along the cliffs after dungeon 1, the beam over the sea after dungeon 2, the wheel of the mill after dungeon 3, the clear road and the trembling Sink after dungeon 4, the free pass, the smoke and the wind in the chimney after dungeon 5; and at the Sink one chain falls after each of them; the tide, once the wall in the east is broken; quiet nights and a Sink that no longer breathes after dungeon 6) | It remembers finished dungeons: wind, light, river, wood, forge, and the growing Sink | The story |
| 18 | **Scenes without words** (begun: the flight around the island at the end of the story, see `Homecoming`) | The camera shows something: a door opening, a warden falling, the ground giving way | The story |
| 19 | **Saving and pause** (built) | One journey that saves itself at every camp fire, with every find, once a minute and when the hero leaves, satchel included; start menu, pause, volume, language | Any game longer than an evening |

### Good to have, not needed for the story

- Monsters that hear and see less when the hero sneaks. Animals do already (`PlayerController.Presence`), monsters take no notice of it yet.
- Enemies that find their way around obstacles.
- Rain, fog and storms.
- A raft or small boat.
- A map in the hand, drawn like ours.
- Cooking at the camp: two or three finds make a better meal. Roasting meat and fish is built.
- Money and a trader.

## Order

Each step ends with something that can be played in the test area.

| Step | Build | Why now |
|---|---|---|
| 1, done | Day and night, camps and fire, torch, monsters of the night (3 to 6) | The light changes how everything after it looks, so it should come first. |
| 2, done | Inventory, healing items, quest items, finding items (13 to 16) | Everything built later gives, uses or needs something the hero carries. The nights show at once whether healing is balanced. |
| 3, done | Swimming (1) | The island's coast and lake depend on it. |
| 4, done | Animals and hunting (2) | They fill the land between the places, and give bow, sneaking, food and fire something to do. |
| 5, done | Carrying and weights (7, 8) | Enough to start planning dungeon 1 in detail. |
| 6, half done | Scenes (18). Saving, pause and volume (19) are done. | Saving came first because everything built later has to fit into it. |
| 7, done | Beams, water, roots, heat (9 to 12), the changing land (17) | Each one right before the dungeon that needs it. |

## Where to test

- **The meadow** (140 by 140 m) is enough for day and night, camps, monsters, the torch, the inventory, the scales, and later the mirrors.
- **Weights** have a yard of their own in the far south, behind the Gnarl camp.
- **Water** has its pond in the south-west of the meadow, 26 m wide: a beach, steep banks, a pier, an island and a current.
- **Animals** live in the meadow in small numbers. The post with the horn north of the pond calls every kind of the island, one after the other.
