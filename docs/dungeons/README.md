# The six island dungeons

Design draft · 23 December 2026 · [Game plan](../game-plan.md) · [Mechanics](../mechanics.md) · [Enemy patterns](../enemies.md)

**125 rooms, including 18 optional discoveries.** Each dungeon aims for a first clear within an hour. The six main routes add up to **5 hours 4 minutes**. A player who finds every side room has **5 hours 53 minutes** of planned play inside. These are budgets for the first blockouts. Actual times need playtesting.

Open the [puzzle workbench](puzzles.html) in a browser to try the central mechanisms offline. Switch between dungeons to compare them. Each tab remembers its moves until the page is closed or reloaded. The room books below include solutions and ending spoilers.

| Dungeon | Rooms | Main route | With detours | What the player has to figure out |
|---|---:|---:|---:|---|
| [1 · Cliff Monastery](01-cliff-monastery.md) | 20 | 47 min | 56 min | How to be heavier in one place and lighter in another, with the same freight |
| [2 · Lighthouse](02-lighthouse.md) | 20 | 49 min | 58 min | How to send a ray down, then reverse its path through a second pair of mirrors |
| [3 · Drowned Mill](03-drowned-mill.md) | 21 | 51 min | 59 min | Where to call an axe back from, and how to divide eight measures between two boats |
| [4 · Overgrown Crypt](04-overgrown-crypt.md) | 21 | 52 min | 60 min | How to cast exactly the shadow that holds up a bridge while opening both ends |
| [5 · Forge in the Snow](05-forge-in-the-snow.md) | 21 | 52 min | 60 min | How to arrange the empty space in a mould and cast a bridge across the furnace |
| [6 · Beneath the Land](06-beneath-the-land.md) | 22 | 53 min | 60 min | How to make one extra footprint take the place of five absent guards |

The order, themes, gifts, one scene for each dungeon and the story turn come from the game plan. Room layouts, names, encounters, the temporary spear loan (built like this, to be judged), the state of the lake after the Mill and the nature of the final creature are proposals. The Breathless Vault and Hourless Belfry remain separate test areas. These documents cover the new interiors. **The Cliff Monastery, the Lighthouse, the Drowned Mill, the Overgrown Crypt and the Forge in the Snow are built** and can be played from door to daylight; their room books say what turned out differently. The last one exists on paper only, and nobody has timed a human player yet.

## Reading a room book

The diagrams show connections. Repeated numbers mean the same space reached at another height. A normal line is a passage, an arrow has a direction and a double line needs a mechanism first. The text under each diagram specifies the catches and return routes. A branch marked **+** in the room book rejoins at its parent, is optional and includes the return trip. Room numbers are local to a dungeon.

Start the clock at the interior entrance interaction. Stop at the exit or the end of the closing scene. Include normal exploration, looking for clues, short mistakes, combat, item instruction, backtracking and the boss. Charge a return through a known room to the room that sends the hero back. Outdoor approaches, travel between dungeons, long pauses and repeated defeats sit outside these estimates. There is no countdown.

| Dungeon | Gift or central lesson | Main puzzle | Fight begins around | Fight and close |
|---|---|---|---:|---:|
| Monastery | Glider by minute 21 | 13–14, freight lift | 39 min | 8 min |
| Lighthouse | Bow by minute 17 | 12–14, three pairs of mirrors | 41 min | 8 min |
| Mill | Axe by minute 17 | 12–15, measuring tanks | 43 min | 8 min |
| Crypt | Greatsword by minute 19 | 12–14, drum screens | 43 min | 9 min |
| Forge | Borrow spear by minute 18 | 13–15, casting bed | 42 min | 10 min |
| Beneath | First footprint by minute 3 | 13–16, the sixth weight | 43 min | 10 min |

In the first five, let the player see a use for the gift before finding it. Leave them alone to try it. Give them a new problem with it, then let the warden change one familiar rule. The last dungeon hands over nothing. It asks the hero to combine everything they brought.

## From the island to the first room

Keep the approach and the gift separate. On a journey the current temporary pickups in [Finds.cs](../../scripts/World/Island/Finds.cs) allow the whole chain to be walked before the interiors exist. As each dungeon ships, move its pickup inside. Retain the outdoor silhouette or empty rest as a preview. The torch stays at the Home fire. Do not require the player to go back for it.

| Door | Arrival and handoff | Permanent gift | On completion |
|---|---|---|---|
| C7 · Monastery | Walk around the fallen stair behind the broken door. Preserve the whole forecourt. | Glider, 09 | Lift flags and wake the cliff updrafts. Return near the outdoor lift. |
| A6 · Lighthouse | Glide to the rock. Open the iron lid inside the tower. | Bow, 07 | Turn the night beam out to sea. Keep the tower stairs and homeward glide. |
| I6 · Mill | Shoot the switch to lower the lake. Open the west door. Unplug the grate in the hall. | Axe, 07 | Run the wheel and river. Keep the lane and chapel accessible in the drained basin. |
| J3 · Crypt | Cut the entrance roots with the axe. | Greatsword, 08 | Clear the old roads. Show the collapse at the Sink and why the wardens faced in. |
| F2 · Forge | Break the masonry with the greatsword. | Spear, 18 after the trial | Thaw the high pass. The Smith lets the hero choose to go down. |
| F5 · Beneath | Pierce all five seals with one throw. Ride the eye down to the door. | Ending, 19 | Keep all five gifts and provide a way back up. |

**Fixed order with a free exit.** A player can take a gift home early. Each previous warden's release also frees a visible catch at the next dungeon threshold. A taut cord with the previous emblem across the Lighthouse lid, the Mill grate, the Crypt's inner door or the Forge's inner lintel shows what remains to do. On inspection show the place it comes from. Allow the outdoor glide, lake switch, cut and broken wall to work early. If the catch was still taut, retract it on completion without requiring the player to repeat the approach. The fifth warden keeps the loaned spear inside until the trial is passed. Honour the same story order at the bottom door for older saves with all the temporary items. In fully equipped test mode allow direct entry to every interior.

This is a proposed solution to the gap between finding a tool and finishing a dungeon. Check **both** the previous clear and the physical entrance condition on journeys. An old save that owns an item can still visit its lesson and complete the warden. A pickup rest already empty must never block the room. Keep the fully equipped mode isolated from the journey.

**The gift waits for everyone** (decided on 24 December). The gift of a dungeon, and whatever wakes when it is taken, is there until it has been taken in that room, even if the hero owns one already. So a fully equipped test run sees the room as a journey does. Give the `Keepsake` an `Event` with the prefix of the dungeon, like `monastery_glider`, and let everything around it ask for that event instead of the satchel.

**Rooms must not overlap.** Their walls are only drawn from inside, so an overlap cannot be seen, but arrows and heroes run into it. The scenario `apart` in `tools/test_lighthouse.gd`, `tools/test_drowned_mill.gd` and `tools/test_crypt.gd` finds them. `rooms` in `tools/test_forge.gd` does it more strictly: it knows the inside of every room and lets nothing else reach into it.

**A gap is only a gap if the glider does not cross it.** From the second dungeon on the hero has one. Between banks of the same height a jump and the glider carry 10 m and more. Let the far side lie 1.2 to 2 m higher and give its edge no hold, or let the glider be the answer. `gaps` in `tools/test_crypt.gd` tries it.

**A mark needs room behind it.** Whoever aims a throw looks over the hero's shoulder, 3 m behind. A pillar, a wall or a feather box there pushes the view over his head or fills the screen. Leave 3 m free behind every mark.

**A scene of its own.** Every interior is a separate scene, as the Breathless Vault and the Hourless Belfry are (decided on 23 December). A `Portal` in the door frame on the island fades out and loads it; an `ArrivalPoint` on each side says where the hero stands and looks. So nothing has to fit below the terrain. Treat widths and depths as what the rooms need, and let a dungeon be larger than its hill. Keep three things alike on both sides of a door: the stone and colours, the direction the hero walks in, and the shape of the frame. Inside there is no island, so its clock stands still, no night comes and the outside hour is kept. Outside, show what the dungeon has done as soon as the hero steps out. Every one-time event is saved by name, and the island reads those names when it is built.

## Building a fair puzzle

- **Show the consequence.** Run a cable, light path, clear pipe or groove from the control to the effect. Give its two ends the same profile. Pair colour with a shape, light with movement, sound with something visible. Keep the warden order and signs from [the Sink](../../scripts/World/Island/TheSink.cs).
- **Show what lasts.** A smooth wheel follows the current input. Teeth, pins or a closed fist mean the result survives a change. One close view of a catch on the first use is enough. Let the player move as soon as the effect is readable.
- **Make the hard part a decision.** The first wrong move shows exactly where something stops. A player examining the mechanism after a stall can get a second clue. After repeated failures show the first useful move via a model or relief. Keep puzzle settings stable while the player looks around.
- **Give every failure a landing.** A fall should return to the last launch in roughly 15 seconds. Mark resets in red with a circular cut as in the weighing yard. Put a reset on each side of a movable barrier. Preserve permanent catches. Clear dangerous movement before returning a load, platform or player to a safe place.
- **Keep the route independent of loot.** Budget for five hearts, 100 stamina, an empty quiver, no food and no optional upgrades. Put a repeatable arrow rack within reach on each side of any necessary shot. Provide a healing pickup before each arena that refreshes on a retry. Side rooms give provisions, a view or part of a story, never a required key or extra permanent tool.
- **Protect the thinking space.** Use the fixed tells in the enemy book. Keep at most two simultaneous attackers, broad fighting floors and short sight lines to the next target. Close a fight only on solid ground. Keep enemies that weigh three away from live puzzle treads unless their weight is the point. A cleared puzzle space stays quiet.

### Numbers that affect a blockout

| System | Working constraint |
|---|---|
| Motion | Running 5 m/s. Jump about 1.4 m high. Rest every 8–12 m of climbing. Give rails, shafts and low tunnels a camera pass. Keep intended holds distinct from smooth walls. |
| Glider | At 6.5 m/s and 1.7 m/s sink, 20 m costs about 5.2 m of height in steady flight. Allow extra height to open and steer. A high exit needs a vent or a climbing path. |
| Swimming | Surface only. A dry spot before shooting, carrying or fighting. Keep required legs below 25 m in still water and exits within 1.25 m of the surface. Test every current with base stamina. |
| Loads | Jar 1, stone 2, hero 3, iron 4, block 8. A rider adds carried weight. An iron forbids jumping. The lift deck adds one. A basket must outweigh it. Ordinary scales lock when equal and nonempty. |
| Blades | Throwing starts with the axe. A plain wall holds a thrown blade up to 25 seconds. A hittable target returns it quickly. Recall travels through walls. A spear counts several targets on a single outward flight. Keep lanes comfortably under 46 m. |
| Torch | Sword and axe can share it. Greatsword, spear and bow stow it. Deep water douses it. Give a hands-free light source wherever a two-handed action is required in light. |

See the [controls and test meadow](../../README.md), [weight kit](../../scripts/Weights/CounterLift.cs), [throw behaviour](../../scripts/Combat/ThrownWeapon.cs) and [seal row](../../scripts/World/Island/SealRow.cs). New machinery to prototype includes the coupled optics, local water volumes, living roots, heat and casting, and the moving footprint. The outdoor sluice already changes the lake. The isolated chambers below it need their own levels.

## Leaving, dying and coming back

1. **Fall or failed attempt.** Return to the nearby stone landing. Local reset restores the current puzzle's loose objects and reversible controls. Never undo a gift, opened shortcut, optional coffer or latched machine.
2. **Death.** Use the last dry checkpoint in this visit. Reset the current encounter, preserving the exceptions for the Smith's passed tests and the Borrower's completed acts. Provide a direct walk from the final checkpoint to a new attempt.
3. **Quit.** The existing journey resumes at the last fire or resting place on the island. Keep that behaviour. On re-entry the hero stands at the door, and every opened stair, ladder and shutter is still open, so the way to the furthest point is short. Save only stable outcomes and the Forge's settled bar positions. Rebuild moving loads, water, beams and platforms from those outcomes. Give a physical way back to the door before every point of no return.
4. **Save the correct event.** [GameState.Dungeons](../../scripts/Core/GameState.cs) counts every completed ID beginning with `dungeon_`. Reserve one such ID per story clear. Use a separate prefix such as `mill_lower_` for rooms, catches and pickups. Award a gift and record its event in the same frame after the presentation. Save a won fight separately if the exit still has an interaction. Recreate a pending handoff on reload.
5. **After victory.** Keep an accessible exit and the route to all three detours. Apply each world change once. Intensify the nights after the first five clears. If the proposed ending stands, give its quiet-night result precedence over the normal night count. The optional mural in the Sink can foreshadow the truth but cannot be required for the reveal.

## Puzzle checks

These are checks on the written rules and the [workbench](puzzles.html). A move here is a control change. Walking, aiming, watching a machine settle and discovering the rule all take additional time in the game.

| Model | What the check established | What to watch in the blockout |
|---|---|---|
| [Freight lift](puzzles.html#monastery) | With the crown reserved, there is one division of the seven loose pieces by weight. Identical pieces are interchangeable. | If the player grasps the arithmetic but struggles with placement, enlarge the chute and the basket. |
| [Return beam](puzzles.html#lighthouse) | Four pair flips suffice and no shorter route opens the eye. Either first pair can go first. | A dark mirror must still show that it turned. |
| [Eight measures](puzzles.html#mill) | Sixteen water distributions are reachable. The shortest route to 4/4/0 takes seven full strokes. | Provide a quick repeat of a stroke and a clear view of the empty stripe. |
| [Five leaves](puzzles.html#crypt) | Each crossing has exactly one working pair among nine screen settings. | Distinguish an open slit from a leaf receiving light through both drums. |
| [Iron negative](puzzles.html#forge) | There are 480 reachable bar layouts. One exposes all nine studs. The shortest route from the drawing takes fourteen one-notch moves. | Make multiple notches easy to move from one station. Keep undo within reach. |
| [Sixth weight](puzzles.html#beneath) | The five lasting actions can be completed with a single active print. The desk model assumes successful movement and weapon hits. | Test whether a player knows which changes persist before switching away from a print. |

## What to test first

The Monastery is there to be tried. What only a person can answer: does the player notice their own weight, is the freight puzzle readable from the landing, and does the bowl explain itself in the fight? For each following dungeon, build its central mechanism in the meadow before giving it finished rooms. Check collision, camera, the feel of moving platforms and real completion times in the game.

For each first-time run record entry, gift or new rule, first solved major mechanism, boss arrival and exit. Mark each optional trip and each return to a reset. Try both branch orders where the route forks. Repeat once with an empty inventory and once from an old fully equipped save or test setup. Check the quest order on a fresh journey separately.

If most first clears exceed an hour, look at the longest stalled step. Improve its sight line, shorten a reset or move an unlock closer to the thing it changes. If people clear the main route in under 40 minutes because they never needed to understand a machine, check the shortcut or unintended solve. Keep good alternative solutions. Extra waves and longer corridors add little to the puzzle.
