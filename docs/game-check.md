# HeroQuest: second look at the whole game

25 December 2026 · `2ab575c` · [Open the illustrated list](game-check.html)

**26 findings and 2 questions.** This is a new pass over the whole game that does not follow the first audit's list. Besides measuring all shapes again it asked what no pass had asked before: can the hero get stuck, fall out of the world, reach every handle, and use things he should not reach yet? Sounds, texts, menus and the camera were checked as well. So far 26 of them are repaired.

Coordinates are X, Y, Z in metres within the scene.

| Priority | Meaning | Entries |
| --- | --- | ---: |
| P1 | Breaks something: One can leave the world, skip a puzzle or get stuck. | 4 |
| P2 | Clearly visible: Solid-looking things that are not, and one sheet of water in the air. | 13 |
| P3 | Small: Seen from close by, nothing depends on it. | 9 |
| Review | Your decision: May well be intended. | 2 |

## P1 · Breaks something

- [x] **[GC01](game-check.html#GC01) · Drowned Mill · The moat's wall in the Ferryman's arena is only painted: one can swim out of the world**<br>
  Flood Court, all the way round (−55, 3.2 to 5.2, 84), radius 7.6<br>
  Below the round floor nothing solid stands behind the painted stones. Whoever falls into the moat can swim or walk through the wall into a hollow under the whole arena, and from there past the outer wall into the void. In the engine 100 heroes jumped about at random on the arena floor: 19 got under the floor, two of them fell 70 m out of the world. The fall ends at the last resting place with full hearts, and the fight begins anew.<br>
  **Fix** — Give the ring of 36 painted stones a solid wall from the bed (3.2) to the underside of the floor (5.2). As a second lock, let the outer wall reach down to the foundation. Then repeat the test with the 100 heroes.<br>
  [`scripts/Mill/DrownedMill.Court.cs` L97–110](../scripts/Mill/DrownedMill.Court.cs#L97)<br>
  **Repaired** — Behind the painted stones stands a ring of 36 boxes, from the bed to the underside of the floor. The hundred heroes of the first test jumped again: none got under the floor, and 66 fell in and climbed out again. The second lock was left out on purpose: should anybody ever get in there, the fall brings him back, and a closed hollow would not. The play-test `moat` swims against the wall from 24 sides.

- [x] **[GC02](game-check.html#GC02) · Three dungeons · Five treasure chests open without the puzzle that guards them**<br>
  Lighthouse: ShellChoir/ChoirCoffer (52.6, −8.2, −17.6) through the floor · Bunk/BunkCoffer (34.6, −28, 36.6) through the wall<br>
  Drowned Mill: EightMeasures/GhostCoffer (−18.8, 1.7, 66.4) through the platform<br>
  Monastery: Founder/CellCoffer (44.4, 28, −17.4) through the lowered bell · Proofing/LoafCoffer (−26.2, 0, 14.1) through the grille<br>
  The chests wait under the floor, behind the wall, under the bell or behind bars until something is solved. The key prompt only knows the distance, so “Open” appears in front of bare tiles. In the engine the hero stood at these places, pressed the key, and all five opened.<br>
  **Fix** — Best at the root: offer a thing only if there is a free line from the hero's chest or head to it (walls and grilles block it, the thing itself does not). That settles GC03 as well. In addition the chests that rise later should refuse to open until they are up. Repeat the scan of all 1,000 usable things afterwards.<br>
  [`scripts/Player/PlayerController.Torch.cs` L119–133](../scripts/Player/PlayerController.Torch.cs#L119) · [`scripts/World/Coffer.cs` L151–152](../scripts/World/Coffer.cs#L151)<br>
  **Repaired** — The hero is only offered what his hands can reach: there must be a free line from hip, chest or head to the thing, and walls, floors and grilles block it. The five chests stay shut until their puzzle is solved and open as before afterwards. All 985 usable things were tried again, and only the chests that are hidden at first have become unreachable. Signs can still be read through a grille.

- [x] **[GC03](game-check.html#GC03) · Monastery, Drowned Mill · Two machines can be released through a wall, from the wrong room**<br>
  Monastery: Refectory/HoistPin (−4.6, 20, −10.5) from the bellows room at (−4, 20, −12.3)<br>
  Drowned Mill: WindingHouse/PumpBrake (6.4, 1.2, 26.5) from the measuring loft at (7, 1.2, 28.3)<br>
  The same cause as GC02. “Let the hoist down” and “Release the pump” are offered on the far side of the wall, and both really let go when the key is pressed there.<br>
  **Fix** — The free line of GC02 cures both. Check that the two pins still answer from their own side.<br>
  [`scripts/Monastery/Brake.cs` L33–35](../scripts/Monastery/Brake.cs#L33) · [`scripts/Player/PlayerController.Torch.cs` L119–133](../scripts/Player/PlayerController.Torch.cs#L119)<br>
  **Repaired** — Settled with GC02: both pins are silent on the far side of the wall and answer on their own.

- [x] **[GC04](game-check.html#GC04) · Lighthouse, Hourless Belfry · Behind a jar in a corner the hero hangs in the air and cannot get away**<br>
  Lighthouse: Foghorn (62.3, −7, −8.2)<br>
  Belfry: west wing (−17.8, 7, −8.3)<br>
  Whoever jumps into the corner behind the jar gets caught between its rim and the two walls. He neither stands nor falls, walking and jumping do nothing, and a plunging blow never lands. In some tries a blow broke the jar and freed him, in others even that hung. What is left then is F4 or, in a journey, “Back to the entrance”. Among 17,600 drops around small things in all scenes these are the only two such places one can really get into.<br>
  **Fix** — Move both jars 40 cm out of the corner. As a net under everything: a hero who hangs in the air without moving for half a second is pushed off to the freest side.<br>
  [`scripts/Lighthouse/Lighthouse.Upper.cs` L431](../scripts/Lighthouse/Lighthouse.Upper.cs#L431) · [`scenes/HourlessBelfry.tscn` L1957–1958](../scenes/HourlessBelfry.tscn#L1957)<br>
  **Repaired** — Both jars stand 40 cm further out, with room to get down behind them and out again. In addition a hero who has hung in the air for a third of a second without moving hops off towards the freest side. With the jars put back into the corner he freed himself in all tries, also in the middle of a plunging blow.


## P2 · Clearly visible

- [x] **[GC05](game-check.html#GC05) · Forge Peaks · One walks straight through the third chimney above the forge**<br>
  (547.4, 98 to 106, 180.1)<br>
  The two chimneys beside it are solid, this one, 9 m high, has no collision at all. In the engine the hero crossed it from one side to the other.<br>
  **Fix** — Give it a body like the other two.<br>
  [`scripts/World/Island/ForgePeaks.Forge.cs` L178–180](../scripts/World/Island/ForgePeaks.Forge.cs#L178)<br>
  **Repaired** — The third chimney has walls like the others, up to its jagged rim. While checking it another trap came to light: whoever glided into the mouth of the first, the second or the cold one on the terrace sat at the bottom for good, because no way leads out below. Soot and fallen bricks now close all four half a metre under the rim. From each of them the hero got out again.

- [x] **[GC06](game-check.html#GC06) · Lighthouse · The water under the ship floats above the pavement**<br>
  Upward Boat (−23, −43.5, 63 to 69)<br>
  The sheet of water lies half a metre above the floor between the two quays and simply ends in the air at both open ends, so that one sees the floor beneath it. This is the last room of the dungeon, and one walks in right towards it.<br>
  **Fix** — A low kerb across both ends, as high as the water, or a sunken basin.<br>
  [`scripts/Lighthouse/Lighthouse.Lens.cs` L191](../scripts/Lighthouse/Lighthouse.Lens.cs#L191)<br>
  **Repaired** — A stone kerb, 58 cm high, closes the water at both ends between the quays.

- [x] **[GC07](game-check.html#GC07) · Lighthouse · The lift home flickers in the floor when it stands below**<br>
  HomeShaft/HomeHoist, lower stop (−20, −32, 8.8), 9 m²<br>
  The planks of the deck lie at exactly the height of the floor, which goes on beneath them. With every step of the camera wood and stone change places. Of the twelve lifts in the dungeons only this one does it; the Mill's stop 3 cm above the floor.<br>
  **Fix** — Raise its lower stop by 3 cm, or take the floor out beneath it.<br>
  [`scripts/Lighthouse/Lighthouse.Chart.cs` L226](../scripts/Lighthouse/Lighthouse.Chart.cs#L226)<br>
  **Repaired** — The deck comes to rest 3 cm above the floor. In the difference picture it is black now, and the scan no longer finds it.

- [x] **[GC08](game-check.html#GC08) · The Sink, High Cliffs, Forge Peaks, Mill Water · Roofs that do not carry**<br>
  Hoist at the cliffs (256, 112.9, 624) · headframe on the peaks (595.2, 163.1, 188.2) · dam (880.5, 19.9, 679.7) · shaft head (249, 58.6, 624) · front gable of the refectory (243.1, 86, 640.6) · house at the edge of the Sink, parts (628, 32.4, 443)<br>
  Whoever climbs up or lands there with the glider falls through the tiles: under the hoist's roof 57 m deep, under the headframe's 13 m. On the dam he stands in the attic with his head out of the roof.<br>
  **Fix** — Paint these roofs as solid, as the mill's and the camps' roofs are.<br>
  [`scripts/World/Island/HighCliffs.Monastery.cs` L670](../scripts/World/Island/HighCliffs.Monastery.cs#L670) · [`scripts/World/Island/HighCliffs.Monastery.cs` L162](../scripts/World/Island/HighCliffs.Monastery.cs#L162) · [`scripts/World/Island/HighCliffs.Monastery.cs` L440](../scripts/World/Island/HighCliffs.Monastery.cs#L440) · [`scripts/World/Island/ForgePeaks.Heights.cs` L196](../scripts/World/Island/ForgePeaks.Heights.cs#L196) · [`scripts/World/Island/MillWater.cs` L168](../scripts/World/Island/MillWater.cs#L168)<br>
  **Repaired** — All six roofs carry, and so do the small roof on the way up the cliffs and the old flume on the peaks, which the scan found as well. The hero dropped onto each of them and stood.

- [x] **[GC09](game-check.html#GC09) · The Sink · The five stone wardens are hollow from the chest up**<br>
  (572, 49, 404) · (637, 43, 456) · (609, 45, 530) · (533, 48, 532) · (503, 50, 456)<br>
  Plinth and robe are solid and can be climbed. Above, chest, shoulders and hood are air: whoever climbs up ends up standing inside the statue.<br>
  **Fix** — Make chest and head solid as well.<br>
  [`scripts/World/Island/TheSink.cs` L225–333](../scripts/World/Island/TheSink.cs#L225)<br>
  **Repaired** — Hood, back and arms are solid. A correction to the finding: the robe was solid up to the shoulders, only what is above and in front of it was not.

- [x] **[GC10](game-check.html#GC10) · The Sink · A dozen leaning slabs around the rim let the hero through**<br>
  Among others (633, 31, 506) · (554.6, 34, 552.6) · (556, 34, 398.6) · (588.6, 36, 410) · (520.6, 33, 413.6) · (497, 40, 480) · (589, 33, 544)<br>
  The old boundary stones, up to 2.4 m high, stand right beside the way and have no collision.<br>
  **Fix** — Paint the slabs as solid. The small rubble around them may stay as it is.<br>
  [`scripts/World/Island/TheSink.cs` L706–727](../scripts/World/Island/TheSink.cs#L706)<br>
  **Repaired** — All stones that still stand are solid. One goes on stepping over the rubble.

- [x] **[GC11](game-check.html#GC11) · Strongholds · The smaller stone beside each big rock is not solid**<br>
  Barrow meadow: (873, 14, 492.6) · (878, 14, 477.6) · (897, 14, 463.6) · (908, 14, 474.6) · (913, 14, 498.4), and in the three other strongholds with such rocks, 16 stones in all<br>
  The big rock is solid, the one leaning on it, half a metre high and up to 2 m wide, is not. The hero stands in it up to the waist.<br>
  **Fix** — One line: paint the second boulder before the solid part ends.<br>
  [`scripts/Foes/Strongholds.cs` L696–705](../scripts/Foes/Strongholds.cs#L696)<br>
  **Repaired** — Solid at all 16 rocks in the four strongholds.

- [x] **[GC12](game-check.html#GC12) · Monastery · The straw court's bales are air**<br>
  Around (−45, −4.6, 8.5) and (−45, −4.6, −5.2)<br>
  Thirteen bales, 1.5 × 0.8 × 0.9 m, tied with rope. They look like something to stand on, and the hero wades through them. The loose heaps are fine.<br>
  **Fix** — Make the bales solid. Check that falling from the loft still ends softly.<br>
  [`scripts/Monastery/Monastery.Flight.cs` L116–123](../scripts/Monastery/Monastery.Flight.cs#L116)<br>
  **Repaired** — All thirteen bales bear, and sound like straw underfoot. The loose heaps stay soft.

- [x] **[GC13](game-check.html#GC13) · Drowned Mill · Three eel baskets and three thick pipes in the way are not solid**<br>
  Eel Ladder (−80.2, 1.7, −39.4) · (−80.7, 1.7, −41) · (−62.5, 0, −42)<br>
  Eight Measures (6.5, 1.5, 56) · (7.4, 1.5, 61) · (−4.4, 1.5, 58.5)<br>
  The woven baskets are as high as a barrel, and the hero can stand inside them. The pipes between the tanks, half a metre thick, cross the floor, and he walks through them as if they were not there.<br>
  **Fix** — Give the baskets a cylinder. Make the pipes solid; they are low enough to step on.<br>
  [`scripts/Mill/DrownedMill.Races.cs` L268–270](../scripts/Mill/DrownedMill.Races.cs#L268) · [`scripts/Mill/DrownedMill.Tanks.cs` L210](../scripts/Mill/DrownedMill.Tanks.cs#L210)<br>
  **Repaired** — The baskets are solid. The pipes have been let into the floor, so that they are no higher than a step: solid as well, but nobody has to jump.

- [x] **[GC14](game-check.html#GC14) · Monastery · The great copper pipe of the bellows is not solid**<br>
  Bellows (−6.4, 16.4, −25.3), 3.6 m long<br>
  A pipe 80 cm thick leads from the bellows to the air grate at knee height. The hero walks through it.<br>
  **Fix** — A solid pipe, with room beneath or a step over it.<br>
  [`scripts/Monastery/Monastery.Flight.cs` L241](../scripts/Monastery/Monastery.Flight.cs#L241)<br>
  **Repaired** — Solid. One jumps over it or walks around it.

- [x] **[GC15](game-check.html#GC15) · Overgrown Crypt · A stone step and a grave slab one walks through**<br>
  Listening Post (20.6, −7, 7.4), 11 m long · Empty Grave (24, −5.6, 19.2)<br>
  The step under the wall with the root is half a metre high, and the hero stands in it up to the knees. The raised slab over the grave, 2.7 × 4.2 m, cuts through him.<br>
  **Fix** — Make both solid. Under the slab the way down must stay free.<br>
  [`scripts/Crypt/OvergrownCrypt.Graves.cs` L60](../scripts/Crypt/OvergrownCrypt.Graves.cs#L60) · [`scripts/Crypt/OvergrownCrypt.Graves.cs` L100–102](../scripts/Crypt/OvergrownCrypt.Graves.cs#L100)<br>
  **Repaired** — The sill is solid and only 33 cm high now, so that one steps over it. The slab is a slope one can walk up from its low end. The sword is within reach as before.

- [x] **[GC16](game-check.html#GC16) · The Sink · The giant chains are air where they reach the ground**<br>
  Chain 5 at (523, 13.2, 462) · chain 3 at (577.6, −45.7, 485.6)<br>
  Links as thick as a man end on the ledges and at the seal, and the hero passes through them.<br>
  **Fix** — A body for the lowest links of each chain is enough.<br>
  [`scripts/World/Island/GreatSeal.cs` L83](../scripts/World/Island/GreatSeal.cs#L83)<br>
  **Repaired** — Where a chain comes within reach of the ground or of the stone it can be felt, and it is gone as soon as the chain falls.

- [x] **[GC17](game-check.html#GC17) · Letters on the Wind · The hint at the wind letters' frame can hardly be read**<br>
  FinderLook (203.2, 93.2, 599.3)<br>
  “Look at it” is offered on only 4 of 51 places in reach, a strip a quarter of a metre wide at the edge of the cliff. Everywhere else the three levers of the frame take the prompt. Of all signs in the game this is the only one so hidden.<br>
  **Fix** — Move the sign to the free side of the frame, or make the levers' reach smaller (1.2 m now).<br>
  [`scripts/World/Island/Trails/LettersOnTheWind.cs` L131–134](../scripts/World/Island/Trails/LettersOnTheWind.cs#L131)<br>
  **Repaired** — The words come first, wherever one stands before the frame, until they have been read. After that the levers come first, and the words can still be read from the left end.


## P3 · Small

- [x] **[GC18](game-check.html#GC18) · Monastery, Lighthouse, Drowned Mill · Half columns and lamp posts in three round arenas do not hold the hero off**<br>
  Monastery, founders' court: half columns along the wall · Lighthouse, lens chamber: four half columns and six lamp posts · Drowned Mill, flood court: half columns<br>
  In a fight along the wall the hero disappears halfway into the pillars.<br>
  **Fix** — A box or a cylinder for each.<br>
  [`scripts/Monastery/Monastery.Court.cs` L150](../scripts/Monastery/Monastery.Court.cs#L150) · [`scripts/Lighthouse/Lighthouse.Lens.cs` L130–140](../scripts/Lighthouse/Lighthouse.Lens.cs#L130) · [`scripts/Mill/DrownedMill.Court.cs` L141–142](../scripts/Mill/DrownedMill.Court.cs#L141)<br>
  **Repaired** — Every half column has a cylinder, and so has each of the six lamp posts. The hero stops in front of them, in all three arenas.

- [x] **[GC19](game-check.html#GC19) · Monastery, High Cliffs · Scale pans full of stone let the hero through**<br>
  Practice cloister (23.4, 28.2, 2.2) · gatehouse (248, 56.5, 638.5)<br>
  The great bowl over the pressure plate and the block on the scales in the gatehouse are only seen, not felt.<br>
  **Fix** — A body that moves with them. It must not push the hero into the floor.<br>
  [`scripts/Monastery/Monastery.Court.cs` L52](../scripts/Monastery/Monastery.Court.cs#L52)<br>
  **Repaired** — The bowl can be felt while it lies. Whoever stands on it keeps it down, because it is then too heavy to go up. On its way up or down it is still air, and it turns solid again only when nobody stands in its place, so it presses nobody into the floor. The block on the scales in the gatehouse has a body too.

- [x] **[GC20](game-check.html#GC20) · Forge in the Snow · Hearth furniture and coke ovens**<br>
  Banked Fire: bellows (51.8, 0, −3.8) · Second Cup: stool (−94.2, −11.2, 1.2) · Coke Ovens: sills (2.3, −1.6, 23 and 28; 6 to 14, −1.6, 33.7) · three heaps of coke (3.6, −1.6, 16) · (19.4, −1.6, 16.4) · (19.6, −1.6, 21.6)<br>
  Bellows, stool and the sills of the ovens are not solid. With the heaps it is the other way round: a flat cylinder 80 cm high stands over them, and at the edge the hero hovers half a metre above the coke.<br>
  **Fix** — Bodies for the first three, and for the heaps a lower and narrower one, or none.<br>
  [`scripts/Forge/ForgeInTheSnow.Tunnel.cs` L50](../scripts/Forge/ForgeInTheSnow.Tunnel.cs#L50) · [`scripts/Forge/ForgeInTheSnow.Hearth.cs` L86–88](../scripts/Forge/ForgeInTheSnow.Hearth.cs#L86)<br>
  **Repaired** — Bellows and stool are solid, and so are the sills, jambs and arches of all five ovens. The coke heaps have two low steps, 28 and 56 cm, instead of one of 80, and the hero stands on the coke.

- [x] **[GC21](game-check.html#GC21) · Forge Peaks · Beside the ice bell one stands on air**<br>
  Icicle row (722, 157.8, 95.6)<br>
  The bell is round on top, its body a flat cylinder. At the edge the hero hovers up to 90 cm above the ice.<br>
  **Fix** — A sphere or a hull in the shape of the bell.<br>
  [`scripts/World/Island/ForgePeaks.Secrets.cs` L142](../scripts/World/Island/ForgePeaks.Secrets.cs#L142)<br>
  **Repaired** — The body has the shape of the bell, so nobody hovers beside its top any more.

- [x] **[GC22](game-check.html#GC22) · Island · Small stone and wooden things one stands in**<br>
  Road hatch (938.6, 29.8, 302.6) · lid of the onion bed (299.6, 23.8, 300.6) · drain stone in the wet field (726, 14.9, 380.6) · hearth in the great chimney (641, 143, 116) · beacon pyre (786, 41.6, 194) · candle plinths in the barrow (474.6, 14, 705) and in the veil cellar (521, 10.5, 442)<br>
  All between 40 and 70 cm high and without a body.<br>
  **Fix** — Bodies as simple boxes. The lid must keep opening.<br>
  [`scripts/World/Island/Rootwood.Trails.cs` L133](../scripts/World/Island/Rootwood.Trails.cs#L133) · [`scripts/World/Island/Trails/TheMissingHour.Board.cs` L93](../scripts/World/Island/Trails/TheMissingHour.Board.cs#L93) · [`scripts/World/Island/ForgePeaks.Secrets.cs` L48](../scripts/World/Island/ForgePeaks.Secrets.cs#L48) · [`scripts/World/Island/Landmarks.cs` L187–212](../scripts/World/Island/Landmarks.cs#L187)<br>
  **Repaired** — All of them are solid. The lid can be stood on while it is shut, and it also stands in the way once it is open; only while it swings is it air. On the pyre one lands on the logs, and nobody gets in between them. The “drain stone” is the pipe in the second ditch.

- [x] **[GC23](game-check.html#GC23) · Island · Furniture, wreckage and chimneys without a body**<br>
  Fallen cart (560, −44.4, 495) · fallen beams in the drowned houses (771.6, 7.8, 571.6) and (813.6, 7.8, 575.6) · table in the house at the edge (629.6, 29.9, 447.6) · hopper in the mill (869, 14.6, 595.6) · flywheel (550, 21, 283.6) · bunks in the road hut (277, 12.3, 342.6) · flower boxes (244.6, 65.5, 625) · four chimneys on the hanging houses (242, 86, 644) · (243.6, 72.5, 649) · (237, 98.8, 643) · (238.6, 98.7, 643)<br>
  Seen only from close by, and nothing depends on it.<br>
  **Fix** — Only where it is cheap: cart, beams, chimneys and bunks first.<br>
  [`scripts/World/Island/TheSink.Depths.cs` L470](../scripts/World/Island/TheSink.Depths.cs#L470)<br>
  **Repaired** — All of them are solid, not only the cheap ones: cart with shafts and wheel, beams and beds in all four drowned houses, table and stool, hopper, flywheel, bunks and table in the hut, flower boxes, chimneys. The great gear over the hopper got a body as well, or one would stand in it now. There are three chimneys, not four: at (237, 98.8, 643) only the thin spike at the end of a ridge can be walked through, and it stays that way.

- [x] **[GC24](game-check.html#GC24) · Monastery, Lighthouse, Drowned Mill, Forge in the Snow · Lanterns, a hood and iron sleeves hang from nothing**<br>
  Monastery: two lanterns of the hanging hall, 3.4 m left and right of its middle · Lighthouse: hood of the pilot lamp, swung open (54.4, −19, 48.4)<br>
  Sleeves after the rope has been cut: Mill (−77.3, 2.7, 33.7) · (−54, 2.7, 34.6) · (−48, 10.5, 14.6) · (−44, 10.5, 20.4) · (−20.5, 7.6, 79.3) · (15.5, 2.7, 47.5), Forge (38.6, −0.1, 32)<br>
  The lanterns have a hook on top, but nothing above it. The hood leaves its holder behind when it opens. With the cut line the rope goes, and its iron sleeve stays in the air over the bollard.<br>
  **Fix** — Two cords up to the hall's ropes, an arm that moves with the hood, and sleeves that slide down onto the bollard when the line goes.<br>
  [`scripts/Monastery/HangingHall.cs` L102–107](../scripts/Monastery/HangingHall.cs#L102) · [`scripts/Lighthouse/Lighthouse.Stores.cs` L234](../scripts/Lighthouse/Lighthouse.Stores.cs#L234) · [`scripts/Mill/Lines.cs` L66–118](../scripts/Mill/Lines.cs#L66)<br>
  **Repaired** — Two ropes run across between the stays of the hall, and each lantern hangs from one of them on a cord. The hood runs on a rail along the wall and holds on to it with an arm. The sleeves slide down onto their bollards when the line is cut, and stand there on every later visit.

- [x] **[GC25](game-check.html#GC25) · Drowned Mill, Overgrown Crypt · Thin strips that flicker once things have moved**<br>
  Eight Measures: rims of the two rafts at the upper floor (0, 6.2, 49.7) and (0, 6.2, 66.8), 1 to 1.5 m² each<br>
  Crypt: copper strip under the raised doors GraveDoor (34.5, −3.1, 18.5), RestDoor (−30.5, −17.1, −2.5) and CrownGate (−50, −15.7, −11), 1 m² each<br>
  Two faces share the same height. One sees it only from below the door or right beside the tank.<br>
  **Fix** — Pull one of the two faces back by a centimetre.<br>
  [`scripts/Mill/DrownedMill.Tanks.cs` L169–171](../scripts/Mill/DrownedMill.Tanks.cs#L169)<br>
  **Repaired** — The brass sills end where the gallery and the decks begin, the beams of the rafts lie a finger below the deck, and the stone of the Crypt's doors ends a finger above the bronze. In the new scans all of these strips are gone, and no new ones have come.

- [x] **[GC26](game-check.html#GC26) · Menus · The region's name shines through the title of the pause**<br>
  Pause menu, rest menu, help page<br>
  Pausing in the first seconds after entering a region puts “Pause” or “Rest at the fire” right on top of the region's name and its motto, and neither can be read. In the help page a remark of the hero runs across the list.<br>
  **Fix** — Hide the announcement and the remark while a menu or the help is open.<br>
  [`scripts/UI/PauseMenu.cs` L26–33](../scripts/UI/PauseMenu.cs#L26) · [`scripts/UI/RestMenu.cs` L30–36](../scripts/UI/RestMenu.cs#L30) · [`scripts/UI/Hud.cs` L149–178](../scripts/UI/Hud.cs#L149)<br>
  **Repaired** — The region's name waits while a menu or the list of the keys is open, and comes back afterwards for the rest of its time. The hero's remark is hidden as well.


## Review · Your decision

- [ ] **[GC27](game-check.html#GC27) · Island · Empty resting places of the weapons are not solid**<br>
  Glider (247, 55, 639.6) · bow (72, 64.6, 508) · axe (875, 7.8, 594.6) · greatsword (985, 30.6, 251)<br>
  The hero stands in the stone discs up to the shins. A note in the code says that this is on purpose: the way past them was to stay free.<br>
  **Fix** — Leave it, or a flat body that one steps onto.<br>
  [`scripts/World/Island/Finds.cs` L70–90](../scripts/World/Island/Finds.cs#L70)

- [ ] **[GC28](game-check.html#GC28) · Dungeons · Soft heaps: should one sink into them?**<br>
  Flour sacks in the Monastery and the Mill, coils of rope in the Lighthouse and the Mill, soot and coal in the Forge and Beneath the Land, salt on the coast, snow at the chimneys<br>
  The hero wades through all of them up to the knees. For snow, salt and soot that is believable, for sacks and coils less so. I would leave them as they are.<br>
  **Fix** — Decide. If they should be solid: a low body per group.

## Checked and found in order

- **Wandering hero.** From 5,762 places in eight dungeons and test areas and 2,212 on the island a hero ran, jumped, climbed and rolled about at random for five to seven seconds. Apart from GC01 and GC04 he always got away again, and nowhere else did he leave the world.
- **Everything usable.** All 985 handles, chests, jars, signs and fires are offered to a hero who stands before them, except those whose turn has not come yet.
- **Resting places.** On all 165 of them, the hero comes back on his feet and can walk off in every direction.
- **Camera.** Of 4,620 views in seven dungeons 7 had the corner of something in between, none was inside a wall.
- **Sounds, texts, files.** All 299 sounds exist and all names used in the code are known. All 1,445 texts are translated, without missing parts, doubled words or typing mistakes that a comparison of words can find. No file is missing, none of the 742 assets is unused, no chest has the same name as another, and every item given away exists.
- **Menus in German.** Main menu, settings, satchel, pause, fire, enemy menu and the longest hints fit on a screen of 1280 × 720.
- **Shapes.** All scenes were scanned again at the beginning of the journey, the six dungeons after their last step and the island at low water as well: holes, faces missing from behind, faces at the same height, loose parts. Apart from GC07, GC24 and GC25 this gave the same rows as after the repairs.
- **Lifts.** Nine decks were compared with the floors at both stops. The three at the ends of the Monastery, the Lighthouse and the Mill stand clear of their floor and lead outside.

## Looked suspicious, turned out fine

- Heroes stuck in hollow walls, under stairs, behind pillars and inside the mound over the moor cellar: only the test could put him there. From outside nobody gets in.
- Steps into the void at the entrances of the Monastery, the Lighthouse, the Mill and the Crypt: the test had switched the doors to the outside off.
- Root bridges that seemed to carry although no root was to be seen: in the engine the hero falls through until they have grown.
- Chests and signs in the Crypt that nobody can reach at first: they come up when their puzzle is solved.
- The chimneys' mouths, the bog's blanket, the glass floor, the grille over the race and the iron lid over the Hollow: meant that way.
