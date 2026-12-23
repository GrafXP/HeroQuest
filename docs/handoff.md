# Handoff: animals and hunting

22 December 2026, late evening. For the next session. Delete this file when the work is finished and committed.

## Where things stand

- Branch `wildlife`. Last commit: `41db198` (swimming), already merged into `main`.
- **Everything about the animals is uncommitted.** It builds, and its own tests pass. Commit only when Martin says so.
- Martin's request: commit all (done), remove the horse, and instead fill the world with life: animals, birds and fish everywhere, and hunting. Some animals attack, others flee. At least 15 kinds, "goats in the mountains for example, be creative".

## What is built

**24 kinds**, about 324 homes on the island, found from the shape of the land. Animals only exist while the hero is near, 64 at most. Hunted ones come back after two days.

| Where | Kinds |
|---|---|
| Land | deer, hare, fox, goat, wolf, bear, boar, otter, hedgehog, seal, adder, frog, crab |
| Air | finch, duck, raven, gull, owl, heron, eagle |
| Water | trout, bream, pike, dolphin |

- **Attack:** wolf packs at night (one at a time, afraid of fire and torch), bear (rears up first), boar (charges, stunned by walls), pike (bites swimmers).
- **Stand their ground:** goat (butts, leaps from ledge to ledge), adder, crab, hedgehog (rolls up).
- **Special:** foxes, wolves, eagles and pike hunt other animals. Two ravens stay at every coffer that is still shut. Dolphins escort swimmers and carry a drowning hero ashore without the loss of a heart.
- **Sneaking counts:** `PlayerController.Presence` says how noticeable the hero is.
- **Hunting:** raw game, raw fish, hides, and arrows from feathers. An arrow does double damage to an animal that has not noticed the hero. Fish, frogs and crabs can be caught by hand when sneaking.
- **At a camp fire:** roast the catch; sew a pocket from 4 hides (twice at most).
- Butterflies, dragonflies and fireflies around the hero.
- **Test area:** a few animals live there. The post with the horn north of the pond (-19, 15.5) calls every kind, one after the other.

| Files | |
|---|---|
| `scripts/Wild/Species.cs` | All numbers of all kinds. Start here to tune |
| `scripts/Wild/Animal.cs`, `Beast.cs`, `Bird.cs`, `Fish.cs` | Shared body and senses; land, air, water |
| `scripts/Wild/Wildlife.cs` | Homes, coming and going, ledges, ravens, rescue |
| `scripts/Wild/Menagerie.cs`, `Flutter.cs` | Test area; butterflies |
| `art/blender/build_wildlife.py` | All models and clips |
| `tools/test_wildlife.gd` | 16 scenarios |

Also changed: `Items`, `ItemModels`, `Glyphs`, `RestMenu`, `SatchelMenu` ("Animals met"), `GameState` (`Met`), `Arrow` (noise), `PlayerController.Torch` (using things while swimming), `WaterFx.Burst`, `water.gdshader` (reads the real depth, so fish can be seen), `build_sfx.py` and `SoundBank` (animal sounds), `gen_test_room.py`.

## Still to do, in this order

1. **Run the older suites with the animals in the scenes.** I stopped that run after 3 of 31 parts, all green. 28 parts are open: the rest of swim, and world, mechanics, traversal, audio, weapons, combat, climb, belfry, vault.
2. **Measure the frame rate** on the island with animals. Before: 160 to 200 fps while playing, at 1600 x 900.
3. **Look at what nobody has seen yet:**
   - fish after the last change to the water shader (they were too faint before)
   - goats leaping, a wolf attack at night, a flock in the air
   - the fire menu with its new cards, "Animals met" in the satchel
   - models and pictures of raw game, raw fish, roast and hide
   - butterflies and fireflies
4. **Take the horse out of the plan:** `docs/game-plan.md` line 17; `docs/mechanics.md` entry 2, "riding", "Bow from the saddle", step 4, and "The horse needs a new place". Put animals and hunting in its place as step 4. "Enemies that hear and see less when the hero sneaks" is now true for animals, not yet for monsters. Cooking is partly built.
5. **README:** a section on animals and hunting, the post in the test area, the new food, `build_wildlife.py` in the pipeline, 423 recordings, `test_wildlife.gd`.
6. **Update the memory**, report to Martin, ask whether to commit.

After that, the next step in the plan is carrying and weights (7, 8).

## How to test

Build with `dotnet build`, then one part looks like this:

```
godot --headless --path . --fixed-fps 60 --script tools/test_wildlife.gd -- --only=flee,hunt
```

Scenarios: `kinds, flee, hunt, fire, wolves, charge, bear, small, birds, fish, chain, homes, ledges, watchers, pod, tour`.

The other suites also take `--only=`. Run up to six parts at once at low priority. My helper scripts are in `C:/Users/Martin/AppData/Local/Temp/claude/s/175934615909/scratchpad`, and Windows may clear that folder. The useful ones: `env.sh`, `old_tests.sh "suite parts" ...`, `wild_test.sh parts ...`, `isl.gd` (pictures of animals at their homes), `par.gd` (every kind close up), `perf3.gd`.

## Worth knowing

- Godot process 12044 is Martin's own window. Leave it alone.
- Somebody who stands still in the dark is hardly noticed. In tests, use `Alarm` to wake an animal up.
- In the tests, `tick(n)` keeps the last keys pressed. Call `keys([])` to let go.
- `python -` without input waits forever. Add `< /dev/null`.
- A new sound or model needs one `--import` run before the game finds it.

## Not decided by Martin yet

- **Animals:** are the numbers right (how many, how strong)? Should seals, otters and foxes be fair game?
- **Swimming:** is 40 m from the coast far enough? Should stamina come back while holding still in the water? May swimmers never reach the skerry?
- Nobody has judged the animal and water sounds by ear.
