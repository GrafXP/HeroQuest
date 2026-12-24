# Field notes for the island puzzles

[Design guide](README.md) · [Atlas](atlas.html) · [Crossing solutions](j-the-long-way-home.md)

Use these notes alongside the [island](../../README.md), [world plan](../world_plan.py), [enemy plan](../enemies.md) and [dungeons](../dungeons/README.md). The puzzle books describe proposed additions. The existing game supplies the landmarks and many of the individual actions. The puzzle machines, clues and connections still need to be built.

## Map conventions

A pin locates the encounter in metres, X east and Z south. Use the named landmark and its local transform to place props. Do a final ground, water, clearance and sight-line check when dressing each site. The atlas samples the current height and water grids at 5 m spacing. Region tints and label offsets are illustrative. A dashed link connects puzzles that depend on one another. Follow the landscape for the actual walking route.

The design uses the existing toll house to Old farm road across the Sink as the reason for all the detours. Keep that gap in the road. J1–J4 restore useful **short** stretches on routes around it. A miniature rope model shows how a bag reaches a distant place. There is no need for a single long cable simulated from the cliffs across the island.

### What stays independent

The current game plan has three secrets for each tool. Each gets a nearby connection. The original pickup, reward and save event remain separate. Where a clue uses an existing completed action, the spent prop or an empty plinth must offer the same clue on an old journey. Never make the same treasure collectible twice.

| Existing secret or proposed site | Connected puzzle | How they share the location |
|---|---|---|
| Skerry, built | B2 | Missing seventh stone and blowhole. Keep the main vent free even while aligning the vane. |
| Eastern sea stack, built | G5 | The white rock at 1180, 520, with a pole for the leap at 1120, 524, and a second rock at 1160, 598. Take a bearing on the way back. Keep the launch, arrival and return safe with the mirror untouched. |
| Ledge below summit | F4 | Find the siphon after landing. Provide a way up whether or not the player found F3. |
| Two cliff lamps, built | B3 | Read the lit wall after the original lamp test. The second puzzle never douses a lamp. |
| Old oak chimes, built | A3 | Additional puppets use the finished state. Pull an independent cord to see them again. |
| Bell across the river, built | E3 | Record the reply on the outer wall. The vault keeps its own nine-second timer. |
| Raised rope bridge, built | D5 | The new drum is on the far side. Reconstruct its slat marks from the lowered bridge. |
| Moor root cellar, built | C4 | The door looks west, at 293, 292, and a path comes up from the bog. Put the onion grate on the south approach so arriving after the cellar is empty still works. |
| Hanging basket, built | B5 | Use the fixed upper mast, away from the basket’s old fall volume. |
| Home barrow, built | A4 | Exterior seating and jars work from the start. The greatsword reveals a later visual echo inside. |
| Cracked sea wall, built | G3 | It stands in the spit at 1086, 726, and breaking it sets the tide free. New scored plug north of the wall. Let both secrets survive destruction of the other. |
| Old gallery | F2 | The vent test runs on the apron. It must never collapse the gallery entrance. |
| Three knots | E5 | Use the same trees for a second row of moving seed rings. Separate sight lines and hit groups. |
| Moor stone row, built | C5 | It stands on the rock at 247 to 236, 272, and its line is that of the evening sun. A turf sled on the eastern approach can be operated from cover. Preserve the main row. |
| Three icicles | F5 | Mount the plugs beside the old ice. Give the two throws different lines and different feedback. |

### Terrain checks before building

- **Home and west.** Survey the oak at 668, 768 and the barrow at 474, 706 as placed in the game. The older treasure pins differ. The terrace is an assembled platform around 188, 505. Keep the west gap and the bridge arrival open. Place the B6 landing at forecourt height on a short scaffold or a cantilever. The ground changes abruptly just outside the wall.
- **Moor, built.** Between the Moor fire and the hill lies a bog now (253 to 300, 311 to 379), with a road of logs through it. C3 can use its bank, and C6 the peat cut at 304, 344. The [stone builder](../../scripts/World/Island/Landmarks.cs) makes thirteen circle stones with three shortened, and five hunting stones in a staggered line. C2's cut marks must follow the actual stone order. The Ninth Stone lair is close to the marked row. C5's control at 274, 248 is about 45 m from the giant. Check its wake and pursuit bounds in play. Use terrain cover and move the controls if it disturbs the puzzle. C4 is south of the Open Graves. Avoid placing the return path through the camp.
- **Mill.** D1 is a camp-area pin. Attach the crank to the shore apparatus near the actual western landing around 744.5, 594.6. Use the full and low states, 12 and 7 m. The chapel and well ground is about 7.8 m. Keep D2 and D3 inspectable from above and place their usable controls on dry ground after draining. Mount D4 on the dam mesh, never on the river bed at the pin. D6 sits downstream near the road bridge. It represents a small delivery lift with a separate water supply.
- **Peaks.** The early map marks for F2, F4 and F5 are on steep ground. Reserve level shelves for the prop, the hero, and the camera. Fit the F3 sight tubes to the finished peaks. Prove a glider landing and a return from F4 with 100 stamina. The stage counts assume a walking or staged climbing route to F3 and F1 before the Forge opens.
- **East.** The sea arch at 1092, 446 stands in water. G4 is on the landward shoulder at 1054, 446. Move the near posts rather than requiring the arch to move. G5's provisional launch at 1122, 524 is about 36 m above sea level. A 58 m flight at 6.5 m/s and 1.7 m/s sink loses about 15 m before turns. A return from 60 m can reach a 36 m ledge on paper. Test the lip, sea pull, vent rise and opening cost. The new eastern stack is a separate build. G3's pocket needs cover from Stranded Boats, and the route to G6 should go east of the Harbourmaster’s shore.
- **Sink.** The actual house follows the [rim at 331 degrees](../../scripts/World/Island/TheSink.cs). The [fallen half](../../scripts/World/Island/TheSink.Depths.cs) lies 23.5 m out from the centre in the same direction. Use their real window frames. H3 is on the existing cellar ledge and leaves all three mural shards free. H5's control is about 15 m from the shaft centre, beyond the seal radius of 9.6 m. Keep the flight clear of the spear pier. The [wind](../../scripts/World/Island/Breath.cs) stops when the seal is travelling or below. Test the independent north practice vent in that state. A pre-glider explorer must have a way back from the floor.
- **Salt works.** The existing pans sit in a rotated three-by-three frame. Label the top of the puzzle by a nick on the timber, regardless of camera yaw. Transfer that same nick from G6. Retain the hanging bucket shapes on the gantry and make the new controls a reachable rail beneath it.

## Working examples

### What happens if the player finds a crossing first?

| Site | First input only | Second input only | Both inputs |
|---|---|---|---|
| J1 | A6 parks a cart. Pull the drum to see the line fall slack. | B6 sends the kite past the empty axle. A hook scrapes the drum outline. | Try the high and low grooves and carry the bag across. |
| J2 | C6 throws a shadow path over the empty field. Two carved prints break at the ditch. | E6 reveals both routes and a folded plank. Their direction is unclear. | Orient the track board, then solve how the two walkers share the pivot. |
| J3 | D6 brings water. The player can flip pans. A route trial leaves no impression until the mask arrives. | G6 reveals the target mask. A dry model previews neighbours but the buckets stay empty. | Transfer the working pattern to the pan bed and lower the mask. Accept a correct pattern prepared before G6. |
| J4 | F6 heats the piston but it cannot rivet the wire. | H6 taps the comb, leaving chalk marks at the active slots. | Expand, latch, punch and cool. |
| J5 | A single delivery fills its napkin. The loaf clue is always visible. | Any different second delivery supplies the rest of the evidence. | The player can sit down. Additional napkins and the lantern work on later visits. |

### Salt pan proof

Read in the direction of the nick on the gantry. A filled circle means white in the first and last diagram, and a tip in the middle diagram.

```text
initial          tips              target
· ● ·            ● · ●             ● · ·
● · ●            · ● ●             · · ●
· ● ·            ● · ●             ● · ·
```

Tipping twice cancels. Each move flips its own square and its edge neighbours. The order makes no difference. The six marked tips are the unique subset of the nine buckets that works. After a long stall, the dry model can show the result of touching the middle pan from the initial position. Leave the player to deduce the corners.

### The table proof

Read left to right from the empty bowl. Four movable figures sit on a single straight bench. The ends do not touch. Bake the arrow direction into every clue. A loaf shared between baker and herder means they sit side by side. Carve each figure’s job emblem on its bowl as well as modelling its tool.

| Delivery | Constraint |
|---|---|
| J1 | Baker and miner take the two end seats. |
| J2 | The herder sits immediately left of the pilot. |
| J3 | The miner sits two positions to the right of the herder. |
| J4 | The pilot sits immediately left of the miner. |

Each clue alone still allows more than one seating with the bread. Any two plus the bread select baker, herder, pilot, miner. For example, with J2 and J4 the last three form an unbroken line. The baker can only share bread with the herder by sitting at the left end. A player who accidentally seats them early can leave the figures in place. The second napkin releases the folding stool and sitting confirms the result.

## State, recovery and rewards

- Give each proposed completion a separate key such as `trail_a1` in [GameState.Done](../../scripts/Core/GameState.cs). The `dungeon_` prefix increases the danger of the nights. Keep it exclusive to the story. The atlas uses the letters on paper only.
- Derive remote changes from committed facts. The hook at J1 gets its line from B6. The shared cam exists when either B4 or B5 is done. The baggage hoist appears when both are done. Never consume a part needed at another station. Use a fitted prop or camp rubbing for remembered facts so the satchel does not need 53 new entries.
- Commit each solution together with its local gift, after the winning interaction. Keep a separate unclaimed provision if the satchel is full. A supply is a one-time bonus. Do not respawn it on reset. Save a prepared wet pan arrangement as nine bits if the player leaves it before finding the mask. All other uncommitted trials can restart at their local lever.
- When a destination wakes, rebuild the correct state from those facts. A cart, bird or signal that crossed the unloaded part of the island should already be there. Coalesce duplicate sources. If the hero arrives halfway through a world change, let the large change settle, then restore local controls.
- Provide one deliberate, reachable reset per machine. Round scar and a short tug sound. Keep sight marks where they were discovered. No mandatory fight to recover a mechanism. Check giant aggro, normal roaming groups and nighttime pressure at real play distance. Provide a lit retreat where a puzzle asks the player to stand still. Never require a particular random animal, a live boss, a consumable or a long wait.
- All shot puzzles need a refill in range. All long aiming tasks happen on solid ground. Recall uses a plain wall for the throw and separate hittable objects for the returning blade. Glides have short returns. A bell has a visible flap. A shadow has a tactile or engraved equivalent. A signal can be replayed from either end without granting another gift.

## First passes

1. **Prove one connection.** With a new hero, finish the bread road without the bow. With the glider, use the skerry and terrace. Enter J1 in each of its four states. Ask a new player to find the missing part from the destination alone.
2. **Prove the permanent change.** Work the ferry tickets before draining and after draining on separate saves. Leave during the ebb. Check D2–D6 after loading, prepare the salt pattern before G6, and complete the coast chart by each route.
3. **Prove the clue system.** Solve C3 without a sun or real-time wait. Remove all live deer. Play the reed reply with audio muted. Try the two walkers backwards. Verify short, long and paired prints are legible with colour removed.
4. **Prove difficult access.** Visit the peaks before finding the glider. Test both cold feeds, pressure relief and a thawed revisit. Jump into the Sink before gaining the wing. Move the seal, reload, and finish H5 on the alternative vent. Check the rail at J4 works after the ending.
5. **Prove the finale.** Visit the table first, then after only one crossing and after each pair. Bring the other two in reverse order. Leave and return before sitting, after sitting and after folding up the lantern. Check that all eight camps agree and the existing ending still plays.

## Updating the atlas

The trail books are the source for the site names, coordinates, gates, time estimates and solutions. With Python 3.10 or later, run these from the project root.

```powershell
python docs/overworld/build_atlas.py --check
python docs/overworld/build_atlas.py
```

The first command checks the dependency counts, the salt and seating solutions and whether the embedded data still matches the current island. The second refreshes the data inside [atlas.html](atlas.html). The generator reads the island files and writes only the atlas. The atlas itself needs only a browser. If the design changes, update the expected counts and the example checks along with the books.
