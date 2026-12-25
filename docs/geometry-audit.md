# HeroQuest geometry and placement audit

25 December 2026 · `51ef255` · [Open the illustrated report](geometry-audit.html)

**83 repairs and 4 items for review** across ten scenes. Neither pass changed gameplay or scene files; the repairs came afterwards. The first pass (Astra) found 52 repairs and 3 items for review. The second pass (Claude) added 31 repairs and 1 item, marked *second pass*.

**Repaired so far:** All 83 repairs are done on the branch geometry-fixes.

The four items to check are settled as well: the horn mirror (LH06) got a holder, and SC04, RW02 and RW06 stay as they are. The hero tried out the repaired controls, floors and waters in the engine, repairs that only change the look were checked in pictures, and the play-tests of all places touched passed.

The inspection covered the island, six campaign dungeons and two standalone test areas, Breathless Vault and Hourless Belfry, in Godot 4.8 stable .NET. All eight island regions and all nine trail groups were present in the world scan. Each entry groups one repair, sometimes across several locations. Priorities reflect likely player impact.

Coordinates are scene-global X, Y, Z in metres unless marked local or XZ. Source lines refer to commit 51ef255. Depths are vertical differences between sampled mesh vertices and the island height field. They do not measure physical penetration along the slope.

| Priority | Work | Groups |
| --- | --- | ---: |
| P1 | Interaction risks | 9 |
| P2 | Visible defects | 40 |
| P3 | Local polish | 34 |
| Review | Check intent | 4 |

Use the linked issue IDs to open the evidence in a browser. Cross-scene repairs are counted once. BT02 and CM04 also affect the Lighthouse and BV02 also affects the Hourless Belfry. BT09, CM06, BT10, CM07 and OC06 from the second pass also span several scenes.

## P1 · Interaction risks

Controls, supplies or rewards share space with other geometry or sit on the wrong floor. Test these first.

- [x] **[BT01](geometry-audit.html#BT01) · Beneath the Land · Three upper call stones spawn downstairs**<br>
  Cage (2.4, −19.8, 9.8) · ServiceLift (16.4, −31.8, 2.2) · SeatHoist (−28.4, −35.8, 39.6)<br>
  All three lifts use a local Y of 0.2 m for the upper stone. Hoist uses that offset directly. The cage stone intersects the lower wall and the other two hover 20 cm above the lower floor. The upper landings are near Y 0, −20 and 0 respectively. The cage test rides the lift both ways without calling it from above.<br>
  **Fix and verify** — Place each UpperStone on its upper landing using the rise of 20, 12 or 36 m plus actual trim height. Check clearance at the rim. Leave each unlocked car downstairs, call it from above, repeat from below and try again after reload.<br>
  [`scripts/Beneath/BeneathTheLand.Rim.cs` L175–196](../scripts/Beneath/BeneathTheLand.Rim.cs#L175) · [`scripts/Beneath/BeneathTheLand.Shaft.cs` L390–397](../scripts/Beneath/BeneathTheLand.Shaft.cs#L390) · [`scripts/Beneath/BeneathTheLand.Palm.cs` L392–404](../scripts/Beneath/BeneathTheLand.Palm.cs#L392) · [`scripts/World/Island/Hoist.cs` L9–12, 76–80](../scripts/World/Island/Hoist.cs#L9) · [`tools/test_beneath.gd` L319–334](../tools/test_beneath.gd#L319)<br>
  **Repaired** — The three upper stones now stand on their landings, 20, 12 and 36 m above the lower stop. In the engine the hero struck each stone from above with the lift at the bottom, then the lower one, and both again after leaving and coming back. All twelve calls bring the lift.

- [x] **[DM01](geometry-audit.html#DM01) · Drowned Mill · Both TankLift switches share space with solid props**<br>
  Eight Measures · upper (−6.2, 6.2, 45) · lower (−6.3, 1.2, 44.4)<br>
  The arrow rack at (−5.8, 6.2, 45.2) almost hides the upper target from the gallery. The 0.32 and 0.42 m collision radii overlap by 0.293 m. Below, the other target stands on the face of the 0.4 m pillar at X −6.4, Z 44.6. Both collisions registered in physics.<br>
  **Fix and verify** — Move the rack further along the gallery and move the lower switch off the pillar. Leave room to strike either target from its landing and refill arrows without hitting the switch. Check after releasing the tank lift.<br>
  [`scripts/Mill/DrownedMill.Tanks.cs` L154–167, 252](../scripts/Mill/DrownedMill.Tanks.cs#L154) · [`scripts/Belfry/ArrowRack.cs` L19](../scripts/Belfry/ArrowRack.cs#L19) · [`scripts/Dungeon/StrikeStone.cs` L19](../scripts/Dungeon/StrikeStone.cs#L19)<br>
  **Repaired** — The upper rack stands at (−1.8, 6.2, 44.9) by the rail, 4.4 m from the stone, and the lower stone at (−6.3, 1.2, 43.3) in front of the pillar. Both stones answer to sword and arrow, and refilling the quiver does not touch the lift.

- [x] **[OC01](geometry-audit.html#OC01) · Overgrown Crypt · An urn occupies the same point as StageRack2**<br>
  Walk of Names · (−64, −17.5, 37)<br>
  The crossing helper places the refill rack at the exact coordinates of a separately placed jug. Their colliders intersect. Only small gold pieces of the jug show through the barrel.<br>
  **Fix and verify** — Keep the refill point on the approach and move the jug more than 0.78 m away with extra clearance for the trim. Break the jug and test arrow refills in either order.<br>
  [`scripts/Crypt/OvergrownCrypt.Theatre.cs` L236, 294, 304](../scripts/Crypt/OvergrownCrypt.Theatre.cs#L236) · [`scripts/Dungeon/Urn.cs` L39](../scripts/Dungeon/Urn.cs#L39) · [`scripts/Belfry/ArrowRack.cs` L19](../scripts/Belfry/ArrowRack.cs#L19)<br>
  **Repaired** — The jug moved 1.8 m along the wall to (−64, −17.5, 35.2). It breaks and the quiver fills, in either order.

- [x] **[OC02](geometry-audit.html#OC02) · Overgrown Crypt · The last crossing buries half of StageRack3**<br>
  Last Procession · (−49, −17.5, 9)<br>
  The same offset puts the rack centre on the front face of the raised block by the last feather. The block spans X −50 to −48.2 and Z 9 to 11.4. The rack hits the room collider.<br>
  **Fix and verify** — Give this crossing its own rack offset on open floor. Keep the feather route and sightline clear. Refill from the approach, then run the last crossing.<br>
  [`scripts/Crypt/OvergrownCrypt.Theatre.cs` L236, 316, 324–328](../scripts/Crypt/OvergrownCrypt.Theatre.cs#L236)<br>
  **Repaired** — The crossing takes the place of its rack as a number, like that of its rest. This one stands at (−45.4, −17.5, 9) on open floor, clear of the wheel, the line to the feather and the wooden bridge.

- [x] **[LH01](geometry-audit.html#LH01) · Lighthouse · The lamp crank comes through the boat stairs**<br>
  Upward Boat · GreatCrank (−26.4, −44, 61.4)<br>
  The left flight runs through the handle base at X −26.2, Z 60.2 to 63. The treads conceal much of the stem and the handle collider intersects the stairs.<br>
  **Fix and verify** — Move GreatCrank onto the adjacent flat landing with room for the full arm sweep. Walk both directions on the stairs and turn the great lamp from the landing. Check that the boat releases.<br>
  [`scripts/Lighthouse/Lighthouse.Lens.cs` L176, 190, 209–212](../scripts/Lighthouse/Lighthouse.Lens.cs#L176)<br>
  **Repaired** — The crank stands on the flat floor in front of the great lamp, at (−28.6, −44, 59.3). It turns from three sides, the boat is released, and the left stair can be walked up and down.

- [x] **[FS01](geometry-audit.html#FS01) · Forge in the Snow · The foundry reset handle cuts through a column**<br>
  Foundry · BedReset (4.6, −12.6, 7.2)<br>
  The pillar at X 4.2, Z 7 passes through the horizontal bar and crowds the base. The handle also hits the gallery collision geometry.<br>
  **Fix and verify** — Shift the reset handle onto clear floor beside the column. Turn it while the bed can be reset. Check the full sweep, use prompt and route past the base.<br>
  [`scripts/Forge/ForgeInTheSnow.Foundry.cs` L183, 215](../scripts/Forge/ForgeInTheSnow.Foundry.cs#L183)<br>
  **Repaired** — The handle stands free at (5.6, −12.6, 4.9), between the bed and the wall. It puts the bars back from all four sides, and the hero can walk all around it. No play-test uses this handle, so this was checked separately.

- [x] **[HB01](geometry-audit.html#HB01) · Hourless Belfry · A pier runs through the Dusk bell**<br>
  West wing · RopeDusk (−18.2, 0, 7.8)<br>
  Pier2 at (−18.1, 0, 8.1) swallows the support and much of the bell. Two bell shapes overlap the pier in physics. The glyph can still be seen from one side.<br>
  **Fix and verify** — Move the decorative pier in the generator and regenerate the scene. Preserve the bell position and the ropewalk aim line. Check a strike and the resulting swing from both approaches.<br>
  [`tools/gen_belfry.py` L245, 252–256](../tools/gen_belfry.py#L245)<br>
  **Repaired** — The generator now sets this pier at (−22.5, 0, 8.1), between the urns and the candles. The scene differs in that one line. The bell rings from three places with the bow and from two sides with the sword.

- [x] **[MW01](geometry-audit.html#MW01) · Mill Water · A thwart crosses the barge chest lid**<br>
  Drained lake · BargeCoffer (824.62, 8.18, 636.88)<br>
  The middle bench crosses the closed lid. Its local Z is 0.575 m on the 11.5 m boat and the chest sits at Z 0.5. The chest collider also intersects the barge.<br>
  **Fix and verify** — Move the chest along the tilted deck into a clear bay or omit this bench on the wreck. Check the lid sweep, pickup and footing after the water recedes.<br>
  [`scripts/World/Island/MillWater.Village.cs` L201–218](../scripts/World/Island/MillWater.Village.cs#L201) · [`scripts/World/Island/MillWater.cs` L89–108](../scripts/World/Island/MillWater.cs#L89)<br>
  **Repaired** — The wreck has lost its middle bench. Nothing touches the chest or the way of its lid any more. The other boats keep their three benches.

- [x] **[OC04](geometry-audit.html#OC04) · Overgrown Crypt · The last crossing returns the hero inside the stairs** · *second pass*<br>
  Last Procession · StageRest3 (−47, −17.45, 15)<br>
  The shared crossing helper puts the resting place 3 m from the back of the approach. In this room a stair rises from X −44.4 to −47.2 at that spot. In the engine Respawn left the hero at (−47.01, −17.5, 15), inside the stone. Pushing forward or back for 1.5 s moved the hero 0 m. Only the two sides let them out. The other 164 resting places on the island and in all eight houses passed the same test.<br>
  **Fix and verify** — Give this crossing its own resting place on the open floor near X −43. Die and reload in the crossing, then walk off in all four directions. Combine this with OC02, which needs its own rack offset at the same call.<br>
  [`scripts/Crypt/OvergrownCrypt.Theatre.cs` L234, 316–318](../scripts/Crypt/OvergrownCrypt.Theatre.cs#L234) · [`scripts/Dungeon/Checkpoint.cs` L11–17](../scripts/Dungeon/Checkpoint.cs#L11)<br>
  **Repaired** — The crossing now takes the place of its rest as a number, and this one lies at (−43, −17.45, 15) between the stair and the arch. The hero can leave it in all four directions.

## P2 · Visible defects

Clear placement, support or duplication errors. Fix the shared builders before adjusting individual props.

- [x] **[BT02](geometry-audit.html#BT02) · Beneath the Land · Two hoist wheels collapse and diagonal ropes miss the wheel**<br>
  ServiceLift (18.7, −15.4, 0.98) · SeatHoist (−26, 5, 35.9) · Cage (−1.6, 11, −1.3) · Lighthouse HomeHoist (−21.3, 6, 9.4)<br>
  The shared cog scales both face axes by abs(Weight.X) / 3.4. Two offsets along Z collapse the mesh to 0 × 0 × 0.4 m, leaving two bare rope ends. The cage and lighthouse wheels stay in the XY plane while their ropes have different Z coordinates.<br>
  **Fix and verify** — Size the pulley from horizontal XZ distance. Align a parent pivot with the ropes and spin the wheel locally. Add an axle and check rope contact at both travel limits, including an X-only lift such as TankLift.<br>
  [`scripts/World/Island/Hoist.cs` L68–73, 136–147](../scripts/World/Island/Hoist.cs#L68) · [`scripts/Beneath/BeneathTheLand.Shaft.cs` L394](../scripts/Beneath/BeneathTheLand.Shaft.cs#L394) · [`scripts/Beneath/BeneathTheLand.Palm.cs` L401](../scripts/Beneath/BeneathTheLand.Palm.cs#L401) · [`scripts/Beneath/BeneathTheLand.Rim.cs` L182](../scripts/Beneath/BeneathTheLand.Rim.cs#L182) · [`scripts/Lighthouse/Lighthouse.Chart.cs` L226](../scripts/Lighthouse/Lighthouse.Chart.cs#L226)<br>
  **Repaired** — Every wheel now stands in the plane of its two ropes and is as wide as they hang apart. It turns as fast as the rope runs and has an axle. Measured on all lifts with a visible wheel: both ropes meet the rim. The wheel of the RiggerLift became larger that way and hangs 1 m lower, clear of the roof beams.

- [x] **[BT03](geometry-audit.html#BT03) · Beneath the Land · The Palm refill barrel intersects a marked panel**<br>
  The Palm · (−27.55, −36, −11.63)<br>
  The back of the rack enters the upright board with the red ring. Physics reports a hit against WallsBody. The arrows overlap the target from the front.<br>
  **Fix and verify** — Move the rack along the room perimeter to a clear gap between panels. Verify the ring is unobstructed when aiming and the rack is usable from the floor.<br>
  [`scripts/Beneath/BeneathTheLand.Palm.cs` L303](../scripts/Beneath/BeneathTheLand.Palm.cs#L303)<br>
  **Repaired** — The rack moved 3.4 m along the wall, into the gap between the board and the next jug. The red ring is in full view.

- [x] **[OC03](geometry-audit.html#OC03) · Overgrown Crypt · The grilles hang beside all three crossing pits**<br>
  Paper Theatre near (−38, −15.8, 34.1) · Walk of Names near (−62.1, −15.8, 21.5) · Last Procession near (−37, −15.8, 10.9)<br>
  Each 9 m crossing has two 8.4 m grilles. That leaves a nominal 30 cm gap at each bank before the end trim. The feet start 1.3 m below the stage while the pit is 4 m deep, leaving 2.7 m beneath them.<br>
  **Fix and verify** — Attach both ends to the banks or add posts to the pit floor in the shared crossing helper. Inspect all six spans from below and keep the leaf routes and stair exits clear.<br>
  [`scripts/Crypt/OvergrownCrypt.Theatre.cs` L120, 179](../scripts/Crypt/OvergrownCrypt.Theatre.cs#L120)<br>
  **Repaired** — The shared helper lets both fins reach from bank to bank, between iron posts that stand on the ground of the pit. This holds for all three crossings.

- [x] **[FS02](geometry-audit.html#FS02) · Forge in the Snow · The entrance bed floats 30 cm above the tiles**<br>
  Banked Fire · floor below (48.4, 0, 4.9)<br>
  The oak base starts at Y 0.30 and the cushion starts at 0.54. There are no legs or plinth. The solid box already occupies the gap from the floor.<br>
  **Fix and verify** — Add four feet or a recessed base inside the current collision footprint. Keep the mattress height and inspect both long sides at floor level.<br>
  [`scripts/Forge/ForgeInTheSnow.Tunnel.cs` L77–79](../scripts/Forge/ForgeInTheSnow.Tunnel.cs#L77)<br>
  **Repaired** — The bed stands on four turned feet, inside its old footprint and at its old height.

- [x] **[FS03](geometry-audit.html#FS03) · Forge in the Snow · Three wool targets float under their chains**<br>
  Rings in Wool · Bag3 to Bag5 · X −18.6, −24.6 and −30.6, Y 2.9, Z 2.8<br>
  The lowest link stops about 26 cm above each bag. The chain starts at a fixed offset from the target radius, leaving daylight above the fabric.<br>
  **Fix and verify** — Add a short eye or strap between each bag and the last link on the moving pivot. Verify the joint throughout the swing and preserve the three aligned shot centres.<br>
  [`scripts/Forge/ForgeInTheSnow.Trial.cs` L102](../scripts/Forge/ForgeInTheSnow.Trial.cs#L102) · [`scripts/Forge/Rings.cs` L110–122](../scripts/Forge/Rings.cs#L110)<br>
  **Repaired** — A leather strap and an iron eye join each hanging bag to its last link. They belong to the bag and swing with it.

- [x] **[CM01](geometry-audit.html#CM01) · Cliff Monastery · Both laundry lines stop short of the washhouse walls**<br>
  Washhouse · endpoints at X −15.8 and −4 · (Y, Z) pairs (4.6, −15.6) and (5.1, −18.2)<br>
  Both loaded lines end without hooks. The walls are at X −16 and −1. That leaves about 20 cm at one end and a full 3 m at the other.<br>
  **Fix and verify** — Extend the ends to wall hooks or run short stays to the joists. Keep the current cloth positions and sag. Inspect from the tubs and the doorway.<br>
  [`scripts/Monastery/Monastery.Wings.cs` L202, 229–242](../scripts/Monastery/Monastery.Wings.cs#L202)<br>
  **Repaired** — Both lines run on to iron hooks in the two walls. Cloths and sag stay as they were.

- [x] **[LH02](geometry-audit.html#LH02) · Lighthouse · A jug intersects the prism workbench**<br>
  Prism Shop · (17, 0, 7)<br>
  The jug sits against the leg at (17.4, 0, 6.8) and inside the end of the full 3.4 × 0.94 × 1.1 m bench collider. The rim passes beneath the tabletop.<br>
  **Fix and verify** — Move it beyond the end of the bench with enough clearance for the widest band. Check that the player can reach and break it without hitting the bench.<br>
  [`scripts/Lighthouse/Lighthouse.Upper.cs` L297–301, 315](../scripts/Lighthouse/Lighthouse.Upper.cs#L297)<br>
  **Repaired** — The jug stands at (16.6, 0, 5.4), in front of the end of the bench and clear of it.

- [x] **[LH04](geometry-audit.html#LH04) · Lighthouse · The foghorn sails hang below their yard**<br>
  Foghorn · X 45, Y 9.1, Z ±1.5 to ±7.1<br>
  Both top edges stop about 19 cm below the underside of the beam at Y 9.4. The yard also ends at Z ±8.8, short of the side walls at ±9.<br>
  **Fix and verify** — Tie the cloth to the yard at intervals and seat the yard in brackets at both ends. Inspect along the seam and from the lower platform.<br>
  [`scripts/Lighthouse/Lighthouse.Upper.cs` L360–377](../scripts/Lighthouse/Lighthouse.Upper.cs#L360)<br>
  **Repaired** — Both sails are laced to the yard in ten places, and the yard sits in iron sockets in the side walls.

- [x] **[LH05](geometry-audit.html#LH05) · Lighthouse · Three nets have no hangers**<br>
  Net Loft · Y −19 · Z 33.8 at X 17–29 and 29.6–40.4 · Z 18 at X 24–38<br>
  The highest knots sit 70 cm below beam centre height. The net corners also stop inside the room perimeter. Looking above the windows shows open space across the top.<br>
  **Fix and verify** — Add a rope head line tied to the nearest beams with short drops to the corner knots. Preserve the net sag and hanging floats.<br>
  [`scripts/Lighthouse/Lighthouse.Stores.cs` L314, 340–351](../scripts/Lighthouse/Lighthouse.Stores.cs#L314)<br>
  **Repaired** — A rope runs along the ceiling above each row of nets, slung around every beam it passes, and each top knot hangs from it by a short end.

- [x] **[HB02](geometry-audit.html#HB02) · Hourless Belfry · A column intrudes into the cracked wall**<br>
  Casting floor · CrackedWall (−41, 0, −8.7) · Pier4 (−40, 0, −8.1)<br>
  The foot of the pier overlaps the right edge of the 2.4 m breakable panel. Physics confirms contact. The stonework obscures part of the low cell opening.<br>
  **Fix and verify** — Reposition the pier outside the panel and crawl opening in the generator. Break the wall, enter the cell and verify the exit from inside.<br>
  [`tools/gen_belfry.py` L269, 278–280, 288–289](../tools/gen_belfry.py#L269)<br>
  **Repaired** — The generator sets this pier at (−43.1, 0, −8.1), left of the cracked wall. Panel and opening are free, and the scene differs in that one line.

- [x] **[HB03](geometry-audit.html#HB03) · Hourless Belfry · Two pendulums pivot in open air**<br>
  Casting floor · BobA (−56, 7.6, 0) · BobB (−54, 7.6, 0)<br>
  Both rods turn about points 6.4 m below the ceiling at Y 14. Their upper ends have no frame or bearing. The missing connection is visible from the middle platform.<br>
  **Fix and verify** — Suspend a shared support from the ceiling and fit bearings at the current pivots. Preserve the length, phase and hit volumes. Watch a full swing in both directions.<br>
  [`tools/gen_belfry.py` L269, 276–277](../tools/gen_belfry.py#L269) · [`scripts/Belfry/Pendulum.cs` L29–32](../scripts/Belfry/Pendulum.cs#L29)<br>
  **Repaired** — Each pendulum has a frame of two beams that come down from the ceiling and hold its axle. Length, phase and blade are unchanged. The generator gives the height with Hang, and the scene differs in those two lines.

- [x] **[BV01](geometry-audit.html#BV01) · Breathless Vault · Two storeys share duplicate solid slabs**<br>
  West and east halls · (−25, 8.5, 0) and (25, 8.5, 0)<br>
  DriftCeiling coincides with WestHallFloor. LatticeCeiling coincides with EastHallFloor. Each pair contains two 20 × 1 × 20 m CSG boxes with collision enabled and different materials. This creates redundant surfaces and a risk of flicker. Flicker was not independently reproduced.<br>
  **Fix and verify** — Generate one structural slab per pair. Keep the correct floor and ceiling finishes on their respective faces. Regenerate and inspect both sides while moving. Verify collision at Y 9 and clearance beneath at Y 8.<br>
  [`tools/gen_vault.py` L145, 187, 206, 251](../tools/gen_vault.py#L145) · [`scenes/BreathlessVault.tscn` L1326, 1753, 1969, 2462](../scenes/BreathlessVault.tscn#L1326)<br>
  **Repaired** — Each pair shares the metre between the storeys now: 50 cm of ceiling below, 50 cm of floor above. The floors still lie at Y 9 and the ceilings at Y 8. The generator takes the thickness as a number.

- [x] **[MW02](geometry-audit.html#MW02) · Mill Water · The village well still has a bucket after lowering it**<br>
  Last Boat Across · drained well at (804, 7.80, 600)<br>
  The village mesh includes a wooden bucket and rope underneath the working trail bucket. Using LowerBucket moved the animated bucket from Y 9.20 to 8.03 in the captured frames. The plain bucket and straight rope remain overhead.<br>
  **Fix and verify** — Let the trail own the visible assembly when active. Hide or remove the static version in that state. Test all three depths, turn the head, haul the flour and reload the completed well.<br>
  [`scripts/World/Island/MillWater.Village.cs` L193–195](../scripts/World/Island/MillWater.Village.cs#L193) · [`scripts/World/Island/Trails/LastBoatAcross.cs` L312–320, 361–369](../scripts/World/Island/Trails/LastBoatAcross.cs#L312)<br>
  **Repaired** — The village well no longer has a bucket of its own. The one that the trail lowers and hauls is the only one.

- [x] **[MW03](geometry-audit.html#MW03) · Mill Water · Two chapel urns merge at the waist**<br>
  Drained chapel · (796.6, 7.86, 618.9) and (796.1, 7.86, 619.2)<br>
  The centres are 0.583 m apart. Two 0.36 m collider radii overlap by about 14 cm. The gold bands and bodies visibly run together.<br>
  **Fix and verify** — Spread the pair along the wall to clear both visible bands and colliders. Break each independently after draining the lake.<br>
  [`scripts/World/Island/MillWater.Village.cs` L179](../scripts/World/Island/MillWater.Village.cs#L179) · [`scripts/Dungeon/Urn.cs` L39](../scripts/Dungeon/Urn.cs#L39)<br>
  **Repaired** — The front urn moved 80 cm along the wall. The two stand 1.2 m apart.

- [x] **[HM01](geometry-audit.html#HM01) · Home Meadows · The wreck jetty has unsupported planks**<br>
  Wreck approach · XZ (634, 824) towards (622, 846) · zero-based plank indices 6–8, 11–14, 16, 19 and 21–24<br>
  Thirteen of the 23 built planks are isolated in the contact scan. The spacing is about 0.96 m for 0.82 m boards, with posts only every fifth station and no continuous bearers. From the sea, entire groups hang above the water.<br>
  **Fix and verify** — Add two runners under each surviving section and support the cut ends. Keep the intentional breaks at 9, 17 and 18 open. Inspect from water level and repeat the wreck jumps.<br>
  [`scripts/World/Island/HomeMeadows.cs` L489–504](../scripts/World/Island/HomeMeadows.cs#L489)<br>
  **Repaired** — Two poles run along under each stretch of planks, and new posts stand where the planks break off. The gaps at 9, 17 and 18 stay open.

- [x] **[HC01](geometry-audit.html#HC01) · High Cliffs · A Whistler Ring urn sinks into the hillside**<br>
  Whistler Ring · (294.02, 21.35, 472.03)<br>
  The urn inherits a group offset. The deepest sampled vertex is 27 cm below the uphill surface. Its collider also hits the terrain.<br>
  **Fix and verify** — Choose a level spot beside the ring and sample the ground under the full pot. Check from the downhill approach and keep the Whistler spawn area clear.<br>
  [`scripts/World/Island/HighCliffs.cs` L419–421](../scripts/World/Island/HighCliffs.cs#L419)<br>
  **Repaired** — The urn stands at (291.2, 21.5, 473) on level ground beside the ring, away from the places where the Whistlers appear.

- [x] **[HC02](geometry-audit.html#HC02) · High Cliffs · The ridge chest rolls into the bank**<br>
  RidgeCoffer · (200.9, 93.78, 603)<br>
  The shared chest helper aligns to the local slope. At this point the chest leans sharply and a corner enters the terrain by about 21 cm. The body also intersects the slope.<br>
  **Fix and verify** — Place this chest on a nearby shelf or a small stone pad. Limit its tilt locally. Check the downhill edge, lid and keyhole, then open it from the ridge path.<br>
  [`scripts/World/Island/Finds.cs` L51, 112–118](../scripts/World/Island/Finds.cs#L51)<br>
  **Repaired** — The chest lies at (198.8, 93.4, 601.8) on the shelf beside the path, tilted only as much as the ground there. It is far enough from the picture frame of the letter trail that both offer themselves. The hero opened it.

- [x] **[SK01](geometry-audit.html#SK01) · The Sink · An urn is half buried in the edge house**<br>
  By the edge fence and first shard · (630.85, 29.48, 448.24)<br>
  The offset from the house anchor leaves the pot about 51 cm below the terrain at its deepest sampled point. Only the upper body and lid rise clearly above the ground.<br>
  **Fix and verify** — Place the pot using the final XZ position and the actual floor surface. Check its base against both the interior floor and ground. Keep the shard accessible.<br>
  [`scripts/World/Island/TheSink.cs` L677–679](../scripts/World/Island/TheSink.cs#L677)<br>
  **Repaired** — The pot takes the height of the ground under it and stands whole in the corner of the edge house. The hero breaks it from the room.

- [x] **[SK02](geometry-audit.html#SK02) · The Sink · A ledge pot straddles a near-vertical face**<br>
  Upper descent near LedgeRest · (590.32, −12.57, 442.97)<br>
  The 1.7 m offset towards the wall puts the centre at a cliff break. Across a 0.36 m radius the height varies from 0.87 m below the origin to 1.38 m above. One side hangs out while the opposite side disappears.<br>
  **Fix and verify** — Move inward onto the walkable ledge and check a full circle around the foot before settling it. Leave passage past the pot and verify a strike from the path.<br>
  [`scripts/World/Island/TheSink.Depths.cs` L94–97](../scripts/World/Island/TheSink.Depths.cs#L94)<br>
  **Repaired** — The pot stands at (589.1, −13.4, 443.5), where the ledge is widest, and leaves a metre to walk past. The hero walked past it and broke it from the path.

- [x] **[SK03](geometry-audit.html#SK03) · The Sink · Fallen cart shafts pass through two jars**<br>
  Fallen Cart · (561.86, −45.71, 495.59) and (560.96, −45.38, 496.69)<br>
  The jars are placed from fixed offsets beside the wreck. A shaft visibly crosses the right jar and the other reaches into the left jar. The second also slightly clips the ground.<br>
  **Fix and verify** — Adjust both offsets around the final cart orientation, then settle on the slope again. Inspect the silhouettes from above and along the shafts.<br>
  [`scripts/World/Island/TheSink.Depths.cs` L465–471](../scripts/World/Island/TheSink.Depths.cs#L465)<br>
  **Repaired** — Both jars stand 1 to 1.5 m clear of the cart and its shafts, on the ground beside it.

- [x] **[SC01](geometry-audit.html#SC01) · Salt Coast · Both cliff sign ropes end above the ridge**<br>
  A Coast on Two Charts · rope ends (1127.8, 34, 520.9) and (1127.8, 34, 523.5)<br>
  The cliff hook boards are meant to hang. Their upper rope ends stop about 2.44 m and 1.00 m above the sampled terrain. Looking down from the cliff shows two bare ends pointing into the sky.<br>
  **Fix and verify** — Place two stakes on the actual crest and run the ropes to them. Keep the boards facing the sea and the hook symbol aligned with the pilot puzzle.<br>
  [`scripts/World/Island/Trails/CoastOnTwoCharts.Pilot.cs` L146–152](../scripts/World/Island/Trails/CoastOnTwoCharts.Pilot.cs#L146)<br>
  **Repaired** — Both ropes lead over the edge of the cliff to stakes on the crest. Where they touch the rock is worked out from the ground.

- [x] **[FP01](geometry-audit.html#FP01) · Forge Peaks · Two shutter posts stop metres above the snow**<br>
  Fire Under the Snow · east feet (718.15, 173.78, 115.2) and (718.15, 174.27, 111)<br>
  The seven-metre height clamp and 0.6 m downward extension leave the second and third east posts 2.59 m and 1.41 m above terrain at their centre lines. The shutter edges also lack guides.<br>
  **Fix and verify** — Extend the legs to rock or brace them into the cliff. Add side guides clear of the rings and moving boards. Operate all three shutters and verify the original spear line.<br>
  [`scripts/World/Island/Trails/FireUnderTheSnow.Water.cs` L183–199, 222–226](../scripts/World/Island/Trails/FireUnderTheSnow.Water.cs#L183)<br>
  **Repaired** — All legs reach the rock now, and struts lean the long ones against it. Every shutter slides between two pairs of rails, clear of the rings.

- [x] **[FP02](geometry-audit.html#FP02) · Forge Peaks · The shelter rack is half on the bank**<br>
  ShelterRest approach · (626, 63.67, 212.8)<br>
  The uphill side cuts about 22 cm into the slope while the downhill rim hangs above the edge. The rack collider hits the ground.<br>
  **Fix and verify** — Move the rack towards the flat shelter apron or add a level support. Inspect from the ravine and verify refill access beside the checkpoint.<br>
  [`scripts/World/Island/ForgePeaks.Heights.cs` L109–111](../scripts/World/Island/ForgePeaks.Heights.cs#L109)<br>
  **Repaired** — The rack stands on the flat apron at (625.1, 64, 212.4), beside the way into the shelter, and fills the quiver there.

- [x] **[RW01](geometry-audit.html#RW01) · Rootwood · Seven paving positions are occupied twice**<br>
  Crypt Court · XZ (989.2, 271.4), (991.6, 272.6), (991.6, 266.6), (986.8, 270.2), (990.4, 273.8), (991.6, 269.0), (989.2, 265.4)<br>
  The 70 placement attempts yielded 43 pavers on 36 distinct grid cells. Seven pairs have almost identical centres but different tilt and tint. Intersecting top faces and doubled edges are visible in front of the crypt.<br>
  **Fix and verify** — Track occupied grid coordinates and emit one slab per cell. Preserve surface variation and the random sequence used by the surrounding scenery. Recheck the seven cells from ground level.<br>
  [`scripts/World/Island/Rootwood.Crypt.cs` L285–296](../scripts/World/Island/Rootwood.Crypt.cs#L285)<br>
  **Repaired** — Where a slab lies already, the next one goes beside it. No place is paved twice, and the random sequence of the surroundings is unchanged.

- [x] **[RW03](geometry-audit.html#RW03) · Rootwood · Three silk strands overshoot the web canopy**<br>
  Hanging Wood · strand tips (901.81, 39.37, 241.84), (903.48, 39.37, 238.18) and (908.85, 39.37, 237.52)<br>
  All three suspended cocoons have straight threads ending 12.4 m above the clearing. The trees carrying the perimeter webs are only 6.6 to 7.6 m tall before the branch tips. From the side the threads continue far above the web into empty sky.<br>
  **Fix and verify** — Connect each thread to a web junction or stretch an overhead span between trees. Keep the cocoons at their current heights. Check the shared Cocoon helper in Weft Lair too, especially near (1025.71, 20.60, 118.01).<br>
  [`scripts/Foes/Strongholds.cs` L350–361, 390–420, 597–606, 619–620](../scripts/Foes/Strongholds.cs#L350)<br>
  **Repaired** — Each thread ends in a knot a little above its cocoon, and three strands hold the knot from the tops of three trees. The same helper hangs those in the Weft Lair.

- [x] **[BT07](geometry-audit.html#BT07) · Beneath the Land · Hanging platforms have no underside** · *second pass*<br>
  Gantry (−13, −10, −28.4) · loft (−48.8, 6.5, −6) · root step (48.6, 4.6, −26.9) · rim bridge (0, 0, 5.2) · lift ledge (16.6, −20, −0.1)<br>
  Mason.Ledge and Mason.Slab never draw a bottom face. Where a platform hangs in a room, it disappears from below. The beams hold nothing, and the arrow racks, jugs and door frames on top seem to float. The missing gantry shows from 979 sampled standing places, the loft from 261.<br>
  **Fix and verify** — Let Ledge draw side B when its bottom hangs above the floor, or pass it at these calls. Look up from the shaft floor, below the loft and from Two Ladles. Check the short ledge at the seat lift as well.<br>
  [`scripts/Monastery/Mason.cs` L212, 240–246](../scripts/Monastery/Mason.cs#L212) · [`scripts/Beneath/BeneathTheLand.Shaft.cs` L133, 391](../scripts/Beneath/BeneathTheLand.Shaft.cs#L133) · [`scripts/Beneath/BeneathTheLand.Water.cs` L94](../scripts/Beneath/BeneathTheLand.Water.cs#L94) · [`scripts/Beneath/BeneathTheLand.Heat.cs` L253](../scripts/Beneath/BeneathTheLand.Heat.cs#L253) · [`scripts/Beneath/BeneathTheLand.Rim.cs` L176](../scripts/Beneath/BeneathTheLand.Rim.cs#L176) · [`scripts/Beneath/BeneathTheLand.Palm.cs` L398](../scripts/Beneath/BeneathTheLand.Palm.cs#L398)<br>
  **Repaired** — Mason.Ledge always draws its underside, in every dungeon. The rim bridge is a ledge now and has sides as well.

- [x] **[BT08](geometry-audit.html#BT08) · Beneath the Land · The pier below the gantry is open at the back** · *second pass*<br>
  The Shaft · (−11.2, −17, −24.4)<br>
  The box is drawn on its north, south and east side only. From the strip along the west wall the 10 m pier turns into a thin plate, and one looks through it into the room.<br>
  **Fix and verify** — Add W to its sides. Walk around the pier on the shaft floor and look back from the west door.<br>
  [`scripts/Beneath/BeneathTheLand.Shaft.cs` L159](../scripts/Beneath/BeneathTheLand.Shaft.cs#L159)<br>
  **Repaired** — The pier has its west side.

- [x] **[BT09](geometry-audit.html#BT09) · Beneath the Land · Door thresholds are paved twice and flicker** · *second pass*<br>
  Hollow Trunk (−7.3, −21, −0.5) · The Palm (−40.3, −36, −20.3) and (−39.7, −36, 12.3) · Two Ladles (9.3, −20, 0.2) and (−0.3, −20, −9.3) · Lens Chamber (−22.7, −44, 55) · Smokestack (−48, 1.4, −20.7) · also in Lighthouse, Drowned Mill, Overgrown Crypt and Forge in the Snow<br>
  Neck lays a floor of its own, and so does the round room it leads to. Both tops have the same height and overlap in the doorway. The scan found 30 such patches in five dungeons, 96 m² together. In pictures taken 3 mm apart whole patches jump between two colours, in the Hollow Trunk between stone and grass.<br>
  **Fix and verify** — End the floor of the neck at the round wall or lower it by 1 cm in the shared helper. Walk through each doorway and watch the threshold. Check the box floor of the Old Quiver passage separately.<br>
  [`scripts/Dungeon/House.cs` L100, 137–147](../scripts/Dungeon/House.cs#L100) · [`scripts/Monastery/Mason.cs` L207](../scripts/Monastery/Mason.cs#L207) · [`scripts/Forge/ForgeInTheSnow.Trial.cs` L235](../scripts/Forge/ForgeInTheSnow.Trial.cs#L235)<br>
  **Repaired** — Under the floor of a round room the floor of the neck now lies 1 cm lower, but only to the eye. The same repair covers three faults found on the way: the ceiling of a neck was level with the round wall above the opening, rough stones came through floors above a sill, and the upper neck of the smokestack reached 1 m into the old flue.

- [x] **[OC05](geometry-audit.html#OC05) · Overgrown Crypt · The far bank of the last crossing is missing from behind** · *second pass*<br>
  Last Procession · back of the bank X −29.3, Z 8 to 22, Y −21.5 to −16<br>
  The crossing helper draws the far bank only on the side of the gap. In the first two rooms a wall hides the back. Here the floor behind the bank goes down to the last stair, and from there one looks through the stage into the pit. The body is in place.<br>
  **Fix and verify** — Draw the rear face for this crossing. Look back from both sides of the short stair and from the Burial Stair.<br>
  [`scripts/Crypt/OvergrownCrypt.Theatre.cs` L152–161, 319–321](../scripts/Crypt/OvergrownCrypt.Theatre.cs#L152)<br>
  **Repaired** — The helper draws the back of the far bank in every crossing. In the first two rooms it lies against the wall and is never seen.

- [x] **[LH07](geometry-audit.html#LH07) · Lighthouse · The cork wall vanishes from behind** · *second pass*<br>
  Cork Butts · (25.8, −20.3, −3.15)<br>
  The 3.5 m wide cork wall is drawn without its east side. Seen from the eastern half of the room it is gone and only the feather in front of it remains. From the side a loose strip stands there. It still stops the hero, at X 26.3 in the engine test. It is missing from 181 sampled places.<br>
  **Fix and verify** — Add E to its sides. Look at it from the feather, from the side and from the far butts.<br>
  [`scripts/Lighthouse/Lighthouse.Stores.cs` L113](../scripts/Lighthouse/Lighthouse.Stores.cs#L113)<br>
  **Repaired** — The cork wall is drawn on all sides.

- [x] **[LH08](geometry-audit.html#LH08) · Lighthouse · The horizon chest stands on an invisible block** · *second pass*<br>
  False Horizon, once the canvas is open · HorizonCoffer (−41, −42, −5.3) · front of the block Z −3.6<br>
  The 2 m high ledge is drawn only on its east side, where the stair covers it. Its 2.6 m wide front is missing. The chest seems to hang on the wall, and whoever walks towards it runs into nothing. The hero stopped at Z −3.0.<br>
  **Fix and verify** — Add S to the sides of the ledge. Open the canvas and look from the entrance and from the foot of the stair.<br>
  [`scripts/Lighthouse/Lighthouse.Chart.cs` L332–334](../scripts/Lighthouse/Lighthouse.Chart.cs#L332)<br>
  **Repaired** — The ledge has its front.

- [x] **[FS05](geometry-audit.html#FS05) · Forge in the Snow · The front wall of the Old Quiver cannot be seen from the passage** · *second pass*<br>
  Old Quiver · wall at Z −39 on both sides of the door (−48.8, 14, −39)<br>
  The room draws its walls only from the inside. The passage from the smokestack ends 2.4 m in front of this wall, so the door frame stands alone and one looks past it at the lamp and the chest. Narrow black slits show beside the round wall.<br>
  **Fix and verify** — Draw an outer face for the south wall or build the passage with Neck. Close the slits at the round wall. Look from the shelf and from inside the passage.<br>
  [`scripts/Forge/ForgeInTheSnow.Trial.cs` L231–236](../scripts/Forge/ForgeInTheSnow.Trial.cs#L231)<br>
  **Repaired** — The passage has two solid sides, a ceiling and the outer face of the wall. The sides reach behind the round wall and close the slits. The opening is as wide as its floor.

- [x] **[DM03](geometry-audit.html#DM03) · Drowned Mill · The wall between quay and lock is hollow at its end** · *second pass*<br>
  Wharf · X −44.4, Z −8.4 to −7.6 · below Y 2.6 and above Y 7.4<br>
  Both long wall pieces are drawn only on their north and south side. At the free east end an 80 cm wide gap shows the next room between two thin faces. The sill at Y 2.6 has no top either. The lower part shows from 159 sampled places, the upper one from 102.<br>
  **Fix and verify** — Add E to both boxes and T to the lower one. Look from the quay, from the lock at low water and up along the pillar.<br>
  [`scripts/Mill/DrownedMill.Races.cs` L308–310](../scripts/Mill/DrownedMill.Races.cs#L308)<br>
  **Repaired** — The lower wall has its end and its top, the upper wall its end.

- [x] **[DM04](geometry-audit.html#DM04) · Drowned Mill · Two resting lift decks flicker against the floor** · *second pass*<br>
  Eight Measures · TankLift (−8.7, 1.2, 47.1) · Rigger’s Blind · RiggerLift (−44.5, 1.2, 29.7)<br>
  At the lower stop the top of each deck is exactly level with the floor at Y 1.2. Planks and floor compete for 8.6 m². On TankLift most of the deck is lost in the tiles and brown splinters flash up as the camera moves.<br>
  **Fix and verify** — Let both decks rest 2 to 3 cm above the floor or cut a pit for them. Check that stepping on stays smooth and that the lift still notices the hero.<br>
  [`scripts/Mill/DrownedMill.Tanks.cs` L167](../scripts/Mill/DrownedMill.Tanks.cs#L167) · [`scripts/Mill/DrownedMill.Lines.cs` L164](../scripts/Mill/DrownedMill.Lines.cs#L164)<br>
  **Repaired** — Both decks rest 3 cm above the floor and still end level with the upper one. The upper call stone of the RiggerLift stood half over the edge of the gallery, seen on the way. It stands behind the rail now.

- [x] **[CM05](geometry-audit.html#CM05) · Cliff Monastery · The oven lane walls have no end faces** · *second pass*<br>
  Bread Ovens · X 1 at Z 19.05 to 19.65 and Z 22.35 to 22.95<br>
  Both walls of the lane are drawn without their east side. Once the oven door is open, one sees from the Last Place that the 60 cm walls are hollow. A slit beside the door frame shows the room behind.<br>
  **Fix and verify** — Add E to both walls. Open the oven and look through the door from both corners of the Last Place.<br>
  [`scripts/Monastery/Monastery.Wings.cs` L47](../scripts/Monastery/Monastery.Wings.cs#L47)<br>
  **Repaired** — Both walls of the lane have their end faces, and the slit beside the door frame is closed with them.

- [x] **[CM06](geometry-audit.html#CM06) · Cliff Monastery · Door lintels flicker in all six dungeons** · *second pass*<br>
  85 doorways, for example Refectory (−9, 4, −11.1) · also in Lighthouse, Drowned Mill, Overgrown Crypt, Forge in the Snow and Beneath the Land<br>
  The lintel stones of Frame begin exactly at the height of the opening. The boarded underside of the wall lies at the same height, so both cover about 1 m² in every doorway. Pale stone and dark boards flash above the head while the hero walks through.<br>
  **Fix and verify** — Raise the lintel stones by 1 cm in Mason.Frame. One change repairs every doorway. Walk through one door in each dungeon and look up.<br>
  [`scripts/Monastery/Mason.cs` L164, 346–354](../scripts/Monastery/Mason.cs#L164)<br>
  **Repaired** — The lintel stones of Mason.Frame begin 1 cm higher. The two passages of the Monastery court have their own code and got the same repair.

- [x] **[GM03](geometry-audit.html#GM03) · Grey Moor · The hero walks through the faces of the peat cut** · *second pass*<br>
  Peat cut · Z 331.6 to 357 · faces near X 302.8, 305.8 and 308.8<br>
  The dark steps look like walls 2 m high, but their blocks have no body. The ground behind them is a slope. In the engine test the hero walked into the second face at Z 349.3 and came out on the terrace above, 2 m higher. On the way only the head shows above the peat.<br>
  **Fix and verify** — Give the faces a body and leave a ramp or a ladder where the terraces should be reached. Check the cut stacks, the cart and the way to the hut afterwards.<br>
  [`scripts/World/Island/GreyMoor.cs` L198–217](../scripts/World/Island/GreyMoor.cs#L198)<br>
  **Repaired** — All faces of the cut are solid now, and the hero can climb them: each step takes about 2 seconds, and nothing passes through the peat any more. At both ends of the cut the slope still leads up beside the steps. The bank at the bog is easier to get out on than before. Drying stacks that stood half inside a face moved clear of it.

- [x] **[MW05](geometry-audit.html#MW05) · Mill Water · The lake ends in straight edges on the grass** · *second pass*<br>
  East bank (991, 12, 556) and (980, 12, 530) · northern river mouth (851, 12, 506)<br>
  The water is laid in squares of 4 m. Where the ground behind the shore is lower than Y 12, the last squares end in the open. On the east bank a straight edge crosses the meadow, up to 0.5 m above the grass. At the mouth of the river it stands up to 1.05 m above the ground.<br>
  **Fix and verify** — Raise the ground behind the shore above Y 12 or end the sheet at the shoreline in steps of 1 m, as it already does beside the rivers. Walk around the full lake once.<br>
  [`scripts/World/Island/Waters.cs` L162–190](../scripts/World/Island/Waters.cs#L162)<br>
  **Repaired** — On the east bank the edge of the lake goes in steps of 1 m and dips into the ground, and no edge is left in the open. The northern river ends at the sill of the lake, so nothing hangs in the air there after the lake has gone. At the dam and the mill the sheet still ends inside the walls.

- [x] **[HM03](geometry-audit.html#HM03) · Home Meadows · At low tide the river mouth keeps its high water** · *second pass*<br>
  Southern river · X 819 to 839, Z 915 to 936 · surface Y 0.03, sea at Y −2.6<br>
  Once the sea wall is broken the sea falls by 2.6 m. The outfall over the sand appears, but the last 20 m of the river stay where they were. The sheet ends in a straight edge high above the sea.<br>
  **Fix and verify** — Let the last points of the river follow the tide, or hide them and start the outfall further up. Look from both banks at 6:45 and at noon.<br>
  [`scripts/World/Island/Waters.cs` L58–68, 93–106](../scripts/World/Island/Waters.cs#L58)<br>
  **Repaired** — The last stretch of the river rises and falls with the sea. When the sea is out the river fills its pool, runs over the bar and down the beach as a film 12 cm deep. The hero can swim in the pool and wade over the bar, and gets out of the pool in 2 to 4 seconds.

- [x] **[AR01](geometry-audit.html#AR01) · Fight Arena · The sand floor of the arena has holes** · *second pass*<br>
  Around the middle at 8, 12 and 16 m, then ever narrower out to 48 m<br>
  The floor is built from rings with 8, 16, 24 and more corners. The outer edge of each ring cuts the corners of the next one. The gaps are up to 59 cm wide at 8 m and about 13 cm at 12 m, and the sky shows through them. The body below is one flat box, so nobody falls.<br>
  **Fix and verify** — Give both sides of a seam the same corners or lay a plain disc 1 cm below the rings. Look from the middle and from the gong.<br>
  [`scripts/Foes/Arena.cs` L309–321](../scripts/Foes/Arena.cs#L309)<br>
  **Repaired** — A plain floor of sand now lies 1 cm below the rings and fills every crack. The rings no longer overlap by 2 cm at their corners. From above, from the middle and from the gong the floor is closed.

## P3 · Local polish

Small gaps, trim clashes and uneven contact. Check the result from a low angle.

- [x] **[BT04](geometry-audit.html#BT04) · Beneath the Land · Two glimmers occupy the last banner gap**<br>
  Lid Gallery · (10.8, 3.6, −27)<br>
  The fourth and fifth iterations of the banner loop both place a glimmer at X 10.8. Their differently tinted meshes present as one light. The duplicate is identifiable from the coordinates.<br>
  **Fix and verify** — Place one glimmer in each of the four gaps. Keep the five banners and check the final tint and brightness beside the hot door.<br>
  [`scripts/Beneath/BeneathTheLand.Rim.cs` L267–271](../scripts/Beneath/BeneathTheLand.Rim.cs#L267)<br>
  **Repaired** — Four gaps, four lights. The doubled one is gone, so the last gap is as bright as the others.

- [x] **[BT05](geometry-audit.html#BT05) · Beneath the Land · Four ladle stays end in the shaft**<br>
  Two Ladles · X ±1.55, Y −5, Z −5.5 and −5.1<br>
  Each iron pair runs from a ladle axle towards the overhead grate and stops in open space. The gap is easiest to see looking up the rods.<br>
  **Fix and verify** — Run the stays to a supported crossbar or extend them to a solid part of the grate. Check both ladles through a pour.<br>
  [`scripts/Beneath/BeneathTheLand.Shaft.cs` L55, 73–82](../scripts/Beneath/BeneathTheLand.Shaft.cs#L55)<br>
  **Repaired** — A bar runs across the shaft from wall to wall, and all four stays end at it.

- [x] **[BT06](geometry-audit.html#BT06) · Beneath the Land · Black rubble cuts through a jug**<br>
  Hot Spout · (42, −3, −22.4)<br>
  The jug stands 0.28 m from the centre of the rubble patch at (41.8, −3, −22.6). Dark facets protrude through the lower pottery and gold band.<br>
  **Fix and verify** — Move the jug just beyond the rubble footprint or clear the stones beneath it. Check the outline from the doorway and verify that the jug breaks cleanly.<br>
  [`scripts/Beneath/BeneathTheLand.Heat.cs` L355–358](../scripts/Beneath/BeneathTheLand.Heat.cs#L355)<br>
  **Repaired** — The jug stands at (39.8, −3, −21.9), 2 m from the rubble.

- [x] **[FS04](geometry-audit.html#FS04) · Forge in the Snow · The copper pipe ends in midair below the rafters**<br>
  Coke Ovens · (3, 7.6, 33) via (20, 7.6, 33) to (20, 7.6, 28)<br>
  The long elbow is isolated from the walls and overhead beams. Both capped ends stop in the room and there is no hanger along the run.<br>
  **Fix and verify** — Add straps to the rafters and connect the ends to the wall or oven fittings. Check the silhouette from the oven floor.<br>
  [`scripts/Forge/ForgeInTheSnow.Hearth.cs` L88–89](../scripts/Forge/ForgeInTheSnow.Hearth.cs#L88)<br>
  **Repaired** — The pipe comes out of the west wall and leaves through the ceiling. Five iron straps hold it in between.

- [x] **[CM02](geometry-audit.html#CM02) · Cliff Monastery · Six bread shelves stand away from the walls**<br>
  Proofing Room · X −26.5 at Z 19 and X −17.4 at Z 20.2 · Y 0.9, 1.9 and 2.9<br>
  The boards leave 10 cm and 5 cm gaps behind their back edges. No brackets connect the boards to the walls. The bread makes the unsupported edges particularly visible.<br>
  **Fix and verify** — Add a pair of shelf uprights or rear brackets per stack. Keep the shelf faces and bread aligned with the existing solid volumes. Check along both back edges.<br>
  [`scripts/Monastery/Monastery.Wings.cs` L157, 182–191](../scripts/Monastery/Monastery.Wings.cs#L157)<br>
  **Repaired** — Three uprights stand against the wall behind each stack, with an arm under every board.

- [x] **[CM03](geometry-audit.html#CM03) · Cliff Monastery · Banner rails have no wall fittings**<br>
  Entrance hall · examples (−4.4, 18.6, ±10.95) and (12.95, 18.6, ±7.2)<br>
  The cloth meets its rod but the rod itself stands off the wall. The reusable Banner helper adds a 10 cm forward offset to the placed point. A gap is visible looking along the wall. Second pass: Pennant in the Lighthouse and the Drowned Mill copies this offset, and the hanging cloths in the Crypt, the Forge and Beneath the Land also stand 10 to 20 cm off their walls.<br>
  **Fix and verify** — Add two short wall pins to the helper or fit them at each mount. Check both banner widths and the rotated side walls for contact.<br>
  [`scripts/Monastery/Mason.cs` L399–405](../scripts/Monastery/Mason.cs#L399) · [`scripts/Monastery/Monastery.Entrance.cs` L274–275](../scripts/Monastery/Monastery.Entrance.cs#L274)<br>
  **Repaired** — All six helpers for banners and hanging cloths got two iron pins from the rod into the wall, in the Monastery, the Lighthouse, the Drowned Mill, the Crypt, the Forge and Beneath the Land.

- [x] **[LH03](geometry-audit.html#LH03) · Lighthouse · The rope coil cuts into a return room jug**<br>
  Return Beam · jug (−29.2, −44, 12) · coil (−28.4, −44, 11.6)<br>
  The 0.7 m coil and jug are about 0.89 m apart. The back turn passes into the visible lower part of the jug.<br>
  **Fix and verify** — Slide the coil away from the pot and keep the walking lane clear. Inspect from beside the coil and from the corner.<br>
  [`scripts/Lighthouse/Lighthouse.Chart.cs` L282–285](../scripts/Lighthouse/Lighthouse.Chart.cs#L282)<br>
  **Repaired** — The coil moved 1 m along the wall and is clear of the jug.

- [x] **[DM02](geometry-audit.html#DM02) · Drowned Mill · Two chain drums lack a continuous axle**<br>
  Winding House · (±9.6, 3.1, 23.6)<br>
  Nine 25 cm sections are spaced 29 cm apart on each drum, leaving 4 cm intervals. The outer sections stop short of the wooden cheeks. A single solid box fills the assembly.<br>
  **Fix and verify** — Run a dark core and axle through each drum to the side supports. Check along the shaft from either end and retain the current collision envelope.<br>
  [`scripts/Mill/DrownedMill.Tanks.cs` L51–58](../scripts/Mill/DrownedMill.Tanks.cs#L51)<br>
  **Repaired** — Each drum has a dark core below its chain and an axle from one support to the other. The solid box is unchanged.

- [x] **[BV02](geometry-audit.html#BV02) · Breathless Vault · Ten chime cords stop 10 cm below the ceiling**<br>
  Vault Well (±7.5, 23.9, 5.5) and (±9.5, 23.9, −3.5) · Vault east wing Y 18.9 · Hourless Belfry east wing Y 31.9<br>
  The four Well sets, three in Exhale and three in the Belfry all end 10 cm below their respective ceilings at Y 24, 19 and 32. The top of the cord is visibly detached when viewed edge-on.<br>
  **Fix and verify** — Add a short fixing at the top of the shared chime or place the cord endpoints on the ceilings. Validate one instance at each of the three heights after regeneration.<br>
  [`tools/gen_vault.py` L123–124, 247](../tools/gen_vault.py#L123) · [`tools/gen_belfry.py` L413](../tools/gen_belfry.py#L413)<br>
  **Repaired** — All ten chimes hang from the ceiling itself. Both generators set them there, at Y 24, 19 and 32.

- [x] **[MW04](geometry-audit.html#MW04) · Mill Water · The chapel bell chain has no overhead fixing**<br>
  ChapelBell · (794, 15.6, 609)<br>
  The top link ends near Y 16.64 in the open tower. The nearest masonry is roughly a metre away. Looking up beside the bell reveals the empty space above it.<br>
  **Fix and verify** — Bridge the tower with a timber and attach the chain at the pivot. Leave clearance for the bell swing and keep the strike point in place.<br>
  [`scripts/World/Island/MillWater.Village.cs` L121–139, 176](../scripts/World/Island/MillWater.Village.cs#L121) · [`scripts/World/Island/Chime.cs` L29–33](../scripts/World/Island/Chime.cs#L29)<br>
  **Repaired** — A timber runs from wall to wall below the roof, and the chain hangs from it. Bell and strike point stay where they were.

- [x] **[HM02](geometry-audit.html#HM02) · Home Meadows · Barrow pottery clips the carved wall bases**<br>
  Barrow · (476.3, 13.98, 708) · also inspect (471.6, 13.98, 703.7) and (476.4, 13.98, 703.8)<br>
  At the first position a square plinth intersects the pot near the band. The other two pots sit tightly against the stepped trim and nearby decoration.<br>
  **Fix and verify** — Bring the pots inward just far enough to clear the widest stonework. Check around their bases with the seal open and leave the central approach clear.<br>
  [`scripts/World/Island/HomeMeadows.cs` L184, 208–216](../scripts/World/Island/HomeMeadows.cs#L184)<br>
  **Repaired** — All three pots moved inwards. They clear plinths, candles and the painting by 7 cm or more, and the way to the middle stays free.

- [x] **[HC03](geometry-audit.html#HC03) · High Cliffs · The mask puzzle rack balances on a slope**<br>
  Letters on the Wind · (285.4, 30.21, 561.7)<br>
  The upright rack clips the uphill surface by about 8 cm and shows daylight beneath the downhill rim. Foliage hides the mismatch from the opposite direction.<br>
  **Fix and verify** — Move the rack a short distance onto flat ground or add a small footing. Check from the low side and retain access from the shooting position.<br>
  [`scripts/World/Island/Trails/LettersOnTheWind.cs` L379–380](../scripts/World/Island/Trails/LettersOnTheWind.cs#L379)<br>
  **Repaired** — The barrel stands level on a round stone in the slope and fills the quiver from there.

- [x] **[SK04](geometry-audit.html#SK04) · The Sink · The chest crowds the window puzzle lamp**<br>
  Both Halves of a House · SinkCoffer (588.4, −45.64, 466.4) · lamp foot (588.36, −45.52, 467.08)<br>
  The independent chest and window placements meet at the right edge of the chest. The lamp stick and bed trim intersect its outer profile.<br>
  **Fix and verify** — Move the chest away from the lamp and sill, preserving the window alignment. Open the lid and operate the sash at both limits.<br>
  [`scripts/World/Island/Finds.cs` L52](../scripts/World/Island/Finds.cs#L52) · [`scripts/World/Island/Trails/BothHalvesOfAHouse.cs` L434–441, 462–465](../scripts/World/Island/Trails/BothHalvesOfAHouse.cs#L434)<br>
  **Repaired** — The chest lies on level ground at (586.4, −45.9, 466.8), 2 m from the lamp and out of the way of the slats. The hero opened it.

- [x] **[SC02](geometry-audit.html#SC02) · Salt Coast · The salt shed chest sits below the grass bank**<br>
  SaltCoffer · (912.74, 10.28, 798.32)<br>
  The chest uses the shed origin height after a 2 m lateral offset. A bottom corner enters the ground by about 20 cm and the collider intersects terrain.<br>
  **Fix and verify** — Resample at the chest footprint or put it on a short level board inside the shed. Check both bottom rails and the open lid beside the tools.<br>
  [`scripts/World/Island/SaltCoast.cs` L294–307](../scripts/World/Island/SaltCoast.cs#L294)<br>
  **Repaired** — The chest takes height and tilt from the ground below it. Its four corners are within 1 cm of the grass. The hero opened it.

- [x] **[SC03](geometry-audit.html#SC03) · Salt Coast · The salt shed roof sits above its posts**<br>
  SaltShed · by (912.74, 10.28, 798.32) · local Z ±1.5<br>
  The front and rear post tops are 2.30 and 2.90 m high. At those stations the sloping roof centre is about 2.45 and 3.05 m high. Even allowing for board thickness there is a visible gap.<br>
  **Fix and verify** — Add longitudinal beams under the roof or cut the six posts to the actual underside. Inspect at a shallow angle along both eaves.<br>
  [`scripts/World/Island/SaltCoast.cs` L297–299](../scripts/World/Island/SaltCoast.cs#L297)<br>
  **Repaired** — A pole lies on either row of posts and carries the boards of the roof.

- [x] **[FP03](geometry-audit.html#FP03) · Forge Peaks · The polished plate floats over the pipes**<br>
  Fire Under the Snow · pipe stand (607.4, 18.76, 254.4) · plate top near Y 20.81<br>
  The tilted plate hangs between the posts with air on either side and above it. The stand crossbar is higher than the plate and no straps join the two.<br>
  **Fix and verify** — Fit two short hangers to the crossbar or hinge the plate from the posts. Preserve its angle and check the pipe markings from the operating position.<br>
  [`scripts/World/Island/Trails/FireUnderTheSnow.cs` L68–75, 90–94](../scripts/World/Island/Trails/FireUnderTheSnow.cs#L68)<br>
  **Repaired** — Two iron hangers join the plate to the beam above it. Its angle is unchanged.

- [x] **[GM01](geometry-audit.html#GM01) · Grey Moor · The fourth log road windlass cuts into the bank**<br>
  Road4 · Windlass (280.94, 12.39, 309.46)<br>
  A base vertex sits about 24 cm below the slope and the handle collider touches terrain. The buried side is visible along the log road approach.<br>
  **Fix and verify** — Use a short level pad or move the windlass along the bank. Keep the rope endpoints and lamp aligned with the new foot. Raise and lower the road.<br>
  [`scripts/World/Island/GreyMoor.cs` L79–95](../scripts/World/Island/GreyMoor.cs#L79)<br>
  **Repaired** — The windlass stands on a round stone at the height of the upper bank, and ropes and lamp follow it. It can be reached from all eight sides that were tried.

- [x] **[GM02](geometry-audit.html#GM02) · Grey Moor · An Open Graves urn overlaps a stone**<br>
  Open Graves · (309.3, 24.24, 266.69)<br>
  The lower edge of the jar cuts into the corner of the grave stone. The urn collider intersects OpenGravesBody.<br>
  **Fix and verify** — Move the urn off the stone onto the adjacent grass. Verify clearance around the base and the approach to the spoils.<br>
  [`scripts/Foes/Strongholds.cs` L309–311](../scripts/Foes/Strongholds.cs#L309)<br>
  **Repaired** — The urn stands on the grass at (308.5, 24.2, 266.9) and touches nothing.

- [x] **[CM04](geometry-audit.html#CM04) · Cliff Monastery · Gold bands intersect on two closely spaced pairs of pots**<br>
  Bread Ovens · (−15.3, 0, 13) and (−14.6, 0, 12.7) · Lighthouse Split Lid · (4.1, 7, −51.8) and (3.4, 7, −52.2)<br>
  The centres are 0.762 m apart in the ovens and 0.806 m apart in Split Lid. The 0.36 m collision radii clear each other, but the visible gold studs and belts intersect. The triangle check found contact around Y 0.44 and 7.44.<br>
  **Fix and verify** — Spread the two pairs a little further apart. Allow for the studs when rotating pots. Check the widest band from the side and from the entrance.<br>
  [`scripts/Monastery/Monastery.Wings.cs` L73](../scripts/Monastery/Monastery.Wings.cs#L73) · [`scripts/Lighthouse/Lighthouse.Upper.cs` L54–55](../scripts/Lighthouse/Lighthouse.Upper.cs#L54) · [`scripts/Dungeon/Urn.cs` L39](../scripts/Dungeon/Urn.cs#L39)<br>
  **Repaired** — Both pairs stand 1.2 m apart now.

- [x] **[BT10](geometry-audit.html#BT10) · Beneath the Land · Counterweights of lifts have no body** · *second pass*<br>
  Cage (−3.2, −19, −2.6) · Lighthouse HomeHoist (−22.5, −31.2, 9.9) · Ropeway (593.6, 19, 268.1) · also in Lighthouse and Forge Peaks<br>
  Hoist draws a stone, but only the deck has a body. The hero walked through all three in the engine. The other lifts built with Hoist share the code.<br>
  **Fix and verify** — Give the weight a simple moving body that waits for the hero just like the deck. Ride each lift and stand below the weight while it comes down.<br>
  [`scripts/World/Island/Hoist.cs` L58–59, 135](../scripts/World/Island/Hoist.cs#L58)<br>
  **Repaired** — The weight of every lift has a body in the shape of its stone. It waits about 4 m above whoever stands below it, just like the deck, and goes on once they step aside. On the ropeway the tub also waits for somebody beside its way. While the hero rides, the weight lets them pass. Eight lifts were called with the hero below the weight, and seven were ridden.

- [x] **[CM07](geometry-audit.html#CM07) · Cliff Monastery · Five large props let the hero walk through** · *second pass*<br>
  Founder’s clay mould (51.5, 29, −12.4) · foghorn mouth (59.7, −6, −5.4) · DoorWheel (5.2, 0.5, −29.8) and DrainWheel (−5.1, 1.6, −50) · GraveProp (26.4, −6, 17.7) · snow engine ring (43.4, 8.8, −28) · also in Lighthouse, Drowned Mill, Overgrown Crypt and Forge in the Snow<br>
  The clay mould is 3.4 m wide and 0.5 m thick. The foghorn has a body only for its narrow end. The two mill wheels, the stone under the grave slab and the ring of the snow engine have none. The hero entered each of them in the engine test.<br>
  **Fix and verify** — Add one box or cylinder to each. Keep the crawl space of the grave and the water below the wheels free. Test the prop before and after the greatsword has been taken.<br>
  [`scripts/Monastery/Monastery.Freight.cs` L233](../scripts/Monastery/Monastery.Freight.cs#L233) · [`scripts/Lighthouse/Lighthouse.Upper.cs` L380–385](../scripts/Lighthouse/Lighthouse.Upper.cs#L380) · [`scripts/Mill/DrownedMill.Races.cs` L56, 81](../scripts/Mill/DrownedMill.Races.cs#L56) · [`scripts/Crypt/OvergrownCrypt.Graves.cs` L103–104](../scripts/Crypt/OvergrownCrypt.Graves.cs#L103) · [`scripts/Forge/ForgeInTheSnow.Intake.cs` L128–131](../scripts/Forge/ForgeInTheSnow.Intake.cs#L128)<br>
  **Repaired** — All of them stop the hero now: the clay mould, the mouth of the horn, both mill wheels, the stone of the grave slab, which keeps its body when it slides in, and the ring of the snow engine.

- [x] **[CM08](geometry-audit.html#CM08) · Cliff Monastery · Sail rods and the bell rail touch no wall** · *second pass*<br>
  Sail Loft · X −31.5, −27.5 and −23.5, Y 10.6, Z −4.9 to 1.6 · Founder · X 41.4 to 51.8, Y 33.4, Z −9.6<br>
  Three rods with unfinished sails end 8 cm from the north wall and 3.4 m from the south wall, without ropes. The rail with six small bells stops 38 and 18 cm short of its walls.<br>
  **Fix and verify** — Hang the rods from the ceiling with two ropes each and run the bell rail into both walls. Look up from the loft and from the clay mould.<br>
  [`scripts/Monastery/Monastery.Flight.cs` L60–66](../scripts/Monastery/Monastery.Flight.cs#L60) · [`scripts/Monastery/Monastery.Freight.cs` L245–246](../scripts/Monastery/Monastery.Freight.cs#L245)<br>
  **Repaired** — Two ropes from the ceiling hold each of the three rods, and the bell rail sits in both walls with iron sockets.

- [x] **[OC06](geometry-audit.html#OC06) · Overgrown Crypt · Bodies stand higher than the things they belong to** · *second pass*<br>
  Nest Aisle, eight benches · Five Empty Seats, tops at Y −34.9 · ship frame in Last Ferry (−79.2, 7.2, 90.3) · rubble such as Vault Well (−10.8, 0.7, −11.8) · also in Beneath the Land, Drowned Mill, Breathless Vault and Hourless Belfry<br>
  One plain box or cylinder covers each prop. The hero stands 38 cm above the benches, 50 cm above the seats, 45 cm above the rubble and up to 1 m above the open ship frame.<br>
  **Fix and verify** — Lower the bodies to the seat or the stones and add a second one for backs and high ends. Climb onto each kind once.<br>
  [`scripts/Crypt/OvergrownCrypt.Cloister.cs` L196](../scripts/Crypt/OvergrownCrypt.Cloister.cs#L196) · [`scripts/Beneath/BeneathTheLand.Palm.cs` L339](../scripts/Beneath/BeneathTheLand.Palm.cs#L339) · [`scripts/Mill/DrownedMill.Court.cs` L205](../scripts/Mill/DrownedMill.Court.cs#L205) · [`scripts/Dungeon/VaultProp.cs` L63](../scripts/Dungeon/VaultProp.cs#L63)<br>
  **Repaired** — Benches and seats have a low body for the seat and a thin one for the back. The boat frame and the rubble carry the shape one sees. The hero stands on each kind with the feet on the wood or stone, at most 7 cm above it.

- [x] **[OC07](geometry-audit.html#OC07) · Overgrown Crypt · Black slits beside the road door** · *second pass*<br>
  The Other Side · (−75, −8.7, −34) and (−75, −8.6, −30)<br>
  Between the round wall and the frame of the upper door a gap opens on both sides. It shows the empty space outside the house.<br>
  **Fix and verify** — Put a pier on each side, as Neck does at the lower door. Look from the landing with the carving open and shut.<br>
  [`scripts/Crypt/OvergrownCrypt.Burial.cs` L361–364, 455](../scripts/Crypt/OvergrownCrypt.Burial.cs#L361)<br>
  **Repaired** — Two solid sides reach behind the round wall, a ceiling closes the top, and the wall of the way out can be seen from the landing.

- [x] **[FS06](geometry-audit.html#FS06) · Forge in the Snow · Icicles start below the ceiling** · *second pass*<br>
  Ice Quarry Y 13.3 · Snow Engine Y 14.9 · Blue Room Y 19.3<br>
  The flat tops of 110 icicles hang 19, 9 and 19 cm below the ceilings. From below one sees the gap along the whole row.<br>
  **Fix and verify** — Start each row at the ceiling or let the icicles begin 5 cm inside it. Check the shorter rows in the tunnel and the court as well.<br>
  [`scripts/Forge/ForgeInTheSnow.Intake.cs` L65–66, 145, 186](../scripts/Forge/ForgeInTheSnow.Intake.cs#L65) · [`scripts/Forge/ForgeInTheSnow.cs` L171–180](../scripts/Forge/ForgeInTheSnow.cs#L171)<br>
  **Repaired** — All four long rows begin 4 cm inside the ceiling. In the court the icicles now hang from the lintel instead of floating in front of it. The two rows in the tunnel already touched the chute and the pipe they hang from.

- [x] **[HM04](geometry-audit.html#HM04) · Home Meadows · The field fence has no body** · *second pass*<br>
  Western path · from (523, 775) to (435, 743)<br>
  Posts and rails run beside the path for almost 100 m. The hero walks through them without slowing down, while the dry stone walls nearby are solid.<br>
  **Fix and verify** — Give the posts and rails a body and leave the gaps where rails are missing. Check that animals and the bread cart still find their way.<br>
  [`scripts/World/Island/HomeMeadows.cs` L588–603](../scripts/World/Island/HomeMeadows.cs#L588)<br>
  **Repaired** — Posts and rails are solid. Where both rails are missing one walks through, and a jump goes over everywhere.

- [x] **[SK05](geometry-audit.html#SK05) · The Sink · Rocks at the pool of the Sink have no body** · *second pass*<br>
  Around the pool, for example (547, −46.2, 457.5) · fallen window (590.9, −46.1, 468.6)<br>
  Up to 22 dark boulders with a width of up to 2.8 m stand around the pool. The hero walked through one and came out behind it. The shutter and roof pieces of the fallen window can be entered as well.<br>
  **Fix and verify** — Paint both groups as firm. Check the way to the great seal, the drain and the window puzzle.<br>
  [`scripts/World/Island/TheSink.Depths.cs` L153–162, 434–448](../scripts/World/Island/TheSink.Depths.cs#L153)<br>
  **Repaired** — The rocks at the pool and the fallen window are solid and can be climbed. The hero walked at four of the rocks from three sides and never got inside.

- [x] **[SK06](geometry-audit.html#SK06) · The Sink · The cold water pipe ends in the air** · *second pass*<br>
  Long Way Home · wire bench north-west of the Sink (456.4, 23.9, 367.5)<br>
  The short blue pipe should bring water from the river. It touches neither the bench nor the ground. Its lower end stops 50 cm above the grass, its upper end 66 cm.<br>
  **Fix and verify** — Run the lower end into the ground or towards the river and join the upper end to the trough. Look from the river side.<br>
  [`scripts/World/Island/Trails/LongWayHome.Wire.cs` L67](../scripts/World/Island/Trails/LongWayHome.Wire.cs#L67)<br>
  **Repaired** — The upper end of the pipe joins the bed of the bench, and the lower end goes into the ground.

- [x] **[RW04](geometry-audit.html#RW04) · Rootwood · Planks of the tree platforms overlap** · *second pass*<br>
  Great trees (958.1, 52.4, 263.1), (930.7, 47.4, 281.2) and (906.1, 42.9, 299.9) · Elder Root deck (987.3, 56.9, 250)<br>
  Every plank is as wide at the trunk as at the rim. Towards the trunk they cover each other at the same height, 69 m² on four decks. The colours are close, so the wedges shimmer rather than flash.<br>
  **Fix and verify** — Narrow the planks towards the trunk or lift every second one by 5 mm. Turn the camera slowly on one deck.<br>
  [`scripts/World/Island/Rootwood.cs` L169–180](../scripts/World/Island/Rootwood.cs#L169)<br>
  **Repaired** — The planks grow narrower towards the trunk and meet their neighbours exactly at the edge, on every deck.

- [x] **[RW05](geometry-audit.html#RW05) · Rootwood · A bush grows through the end of the log slide** · *second pass*<br>
  Clearing · (849.7, 21.5, 332.3)<br>
  The generated bush stands exactly at the lower end of the slide. Leaves come through the boards.<br>
  **Fix and verify** — Keep plants away from both ends of the slide in the generator. Regenerate and check that no other plant has moved.<br>
  [`scripts/World/Island/Rootwood.Trails.cs` L201–214](../scripts/World/Island/Rootwood.Trails.cs#L201) · [`tools/gen_world.py` L295](../tools/gen_world.py#L295)<br>
  **Repaired** — The plan keeps the lower end of the slide clear. The generator ran again: exactly this one bush has gone, and no other number of the island has changed.

- [x] **[FP04](geometry-audit.html#FP04) · Forge Peaks · The frozen fall ends above its brook** · *second pass*<br>
  East fall · foot (699.4, 54.6, 190)<br>
  The lower rim of the fall hangs about 26 cm above the ground. A dark gap separates it from the brook that begins below.<br>
  **Fix and verify** — Pull the rim into the ground or let a few blocks of ice cover it. Look from below, along the brook.<br>
  [`scripts/World/Island/ForgePeaks.Heights.cs` L376](../scripts/World/Island/ForgePeaks.Heights.cs#L376)<br>
  **Repaired** — The last row of every frozen fall goes 15 cm into the ground, so the ice meets the brook.

- [x] **[SC05](geometry-audit.html#SC05) · Salt Coast · Chimes under the whale jaw hang from nothing** · *second pass*<br>
  Jaw Gate · (1004.2, 6.4, 744.7)<br>
  The 1.5 m bar with five shells ends about 75 cm short of the bone on both sides. No cord leads up.<br>
  **Fix and verify** — Tie the bar to both jaws with two short ropes. Look from both sides of the gate.<br>
  [`scripts/World/Island/SaltCoast.cs` L63–64](../scripts/World/Island/SaltCoast.cs#L63)<br>
  **Repaired** — Two short ropes tie the bar to the bone on both sides.

- [x] **[SC06](geometry-audit.html#SC06) · Salt Coast · Weed floats beside the ship’s bow** · *second pass*<br>
  Ship bow · (1095.1, 7.9, 761.2)<br>
  Seven strands of weed start at local Y 5.2 in front of the planks, where nothing holds them. Against the sky they look like loose sticks.<br>
  **Fix and verify** — Hang them from the edge of the planks or from a rope. Look up from the ladder.<br>
  [`scripts/World/Island/SaltCoast.cs` L254](../scripts/World/Island/SaltCoast.cs#L254)<br>
  **Repaired** — The weed hangs from the edge of the deck beside the ladder.

- [x] **[AR02](geometry-audit.html#AR02) · Fight Arena · The hero steps into the arena gates** · *second pass*<br>
  All four gates at 80 m<br>
  The wall stops the hero at 80 m, but the bars and pillars of the gates stand in front of it. The hero ends at 79.8 m between the bars. The pillars have no body either.<br>
  **Fix and verify** — Put a flat box in front of each gate or move the gates back by half a metre. Walk along the wall past a pillar.<br>
  [`scripts/Foes/Arena.cs` L385–394](../scripts/Foes/Arena.cs#L385)<br>
  **Repaired** — A flat body stands in front of the bars of each gate, and the pillars are solid.

## Review · Check intent

Confirm during play or with the art direction before changing these placements.

- [x] **[LH06](geometry-audit.html#LH06) · Lighthouse · Check the intended mounting of the horn mirror**<br>
  Foghorn · HornMirror (58, −5.2, 0)<br>
  The pedestal ends 0.9 m below the optical centre. From the crank there is visible air between stone and glass. Other magical optics may use a similar hovering treatment.<br>
  **Fix and verify** — Confirm the visual convention. If the rotating mirror is mechanical, fit a side fork and pivot without moving the optical centre. Check both beam directions.<br>
  [`scripts/Lighthouse/Lighthouse.Upper.cs` L339–345](../scripts/Lighthouse/Lighthouse.Upper.cs#L339)<br>
  **Repaired** — An iron fork on the base holds the two pins on which the mirror turns, one on either side of the light. The optical centre has not moved. The ray was checked in both positions. Seven more mirrors in the Lighthouse and two in Beneath the Land floated in the same way and have holders now: the horizon, pilot and choir mirrors, the elbow above the horn, the three of the keeper’s walk, the sun mirror and the leaf mirror.

- [x] **[SC04](geometry-audit.html#SC04) · Salt Coast · Check the sand line at the stranded boats**<br>
  Stranded Boats · boatsSpoils (1052.83, 0.65, 711.65)<br>
  A corner of the reward chest is about 11 cm below the sand. The terrain probe registers contact. A partly buried chest could be intentional in this setting.<br>
  **Fix and verify** — Decide whether the sand should cover the lower trim. If the chest should stand free, shift onto flatter sand. Confirm the lock and reward remain accessible.<br>
  [`scripts/Foes/Strongholds.cs` L82, 448](../scripts/Foes/Strongholds.cs#L82)<br>
  **Stays as it is** — Decided on 25 December 2026. A chest that lies a little in the sand suits the stranded boats.

- [x] **[RW02](geometry-audit.html#RW02) · Rootwood · Check the chest clearance inside the hollow giant**<br>
  Hollow Giant · GiantCoffer (1012.63, 37.11, 292.37)<br>
  The curved log and chest surfaces meet in the mesh scan. The inset physics probe found no deep overlap. From the tunnel the chest appears to sit naturally against the wood.<br>
  **Fix and verify** — Open the lid from both approaches and inspect its rear corners during the swing. Leave the chest in place if the wood only touches the bottom trim.<br>
  [`scripts/World/Island/Rootwood.Trails.cs` L291–293](../scripts/World/Island/Rootwood.Trails.cs#L291)<br>
  **Stays as it is** — Decided on 25 December 2026. The chest sits naturally against the wood.

- [x] **[RW06](geometry-audit.html#RW06) · Rootwood · Check the loose leaf clumps in the great trees** · *second pass*<br>
  Great trees and Elder Root, for example (925.8, 55, 287.5)<br>
  About 20 leaf clumps of the great crowns touch neither a branch nor another clump. From the platforms some of them stand alone against the sky. This may be part of the style.<br>
  **Fix and verify** — Decide by eye from the platforms. If they disturb, move them 30 cm towards the crown.<br>
  [`scripts/World/Island/Rootwood.cs` L246–257](../scripts/World/Island/Rootwood.cs#L246)<br>
  **Stays as it is** — Decided on 25 December 2026. The loose clumps belong to the style of the great trees.

## Acceptance checks

- Call each lift from the empty landing at both ends, ride it and repeat after reload. Approach cranks from both sides. Break pots before and after using nearby racks. Open chests through the full lid sweep.
- Run repaired machinery from stop to stop. Inspect the connection between the moving and fixed parts. Keep the shooting lines, timings, puzzle gaps and existing player clearance intact.
- Walk the island from the low side of each slope. Check the entire prop footprint. Revisit the lake at both water levels and inspect the well at rest, at each depth and after hauling.
- Regenerate the Vault and Belfry from their Python builders when changing generated placements. Compare the same camera views and repeat the relevant test slices below.

## Coverage and limitations of the first pass

| Area | Scene | Meshes | Triangles | Probes | Frames |
| --- | --- | --- | --- | --- | --- |
| Island | World | 1,603 | 1,135,301 | 140 | 227 |
| Cliff Monastery | CliffMonastery | 423 | 232,290 | 98 | 49 |
| Lighthouse | Lighthouse | 497 | 214,008 | 66 | 48 |
| Drowned Mill | DrownedMill | 411 | 178,903 | 63 | 49 |
| Overgrown Crypt | OvergrownCrypt | 699 | 420,298 | 106 | 61 |
| Forge in the Snow | ForgeInTheSnow | 737 | 333,608 | 90 | 44 |
| Beneath the Land | BeneathTheLand | 765 | 271,051 | 88 | 57 |
| Breathless Vault | BreathlessVault | 524 | 140,460 | 39 | 9 |
| Hourless Belfry | HourlessBelfry | 1,587 | 361,248 | 113 | 13 |
| Total | 9 scenes | 7,246 | 3,287,167 | 803 | 557 |

- Geometry was sampled after 12 physics ticks on fresh scene instances. The scan used visible mesh triangles, including baked CSG in the Vault and Belfry. A roughly 2.5 cm contact tolerance helped locate isolated pieces. Surface intersections and repeated planes were checked separately. Island height samples followed the terrain triangle split in Land.HeightAt.
- After 24 ticks, Jolt queries checked selected scripted layer 1 bodies against surrounding solids. Each test box, sphere or cylinder was inset 7 cm per side or radius to reduce incidental contacts. A hit can identify a shared wall body. Source geometry and side views locate the specific obstruction.
- The 557 captured views include 139 island presets, 239 campaign presets and 179 additional views. These include close-ups, alternative angles, the two standalone scenes, lowered water and the working well. Some cameras were obstructed. The report includes 81 selected frames. In the HTML report, enlarge a view to see its camera and aim coordinates.
- The island used the full kit, daylight and inactive threats for the camera pass. The scan excludes player, wildlife, threats, foliage and water meshes. Terrain was evaluated separately. Some animation, combat, save-state and puzzle combinations remain unchecked. The arena and test rooms were outside this pass.
- Purposeful suspension, embedded foundations, puzzle effects and intentionally broken spans were screened out. Some scripted Godot exits logged object cleanup warnings after the checks completed.

## Second pass

- The second pass covered the same nine scenes plus the Fight Arena and the test meadow, and also the finished state of all six dungeons, the lowered lake and low tide.
- It compared what can be seen with what can be touched, from more than 700,000 places where the hero can stand, every 0.5 m in the houses and around everything built on the island. Further scans looked for faces that are missing from one side, floors that share one height, things that touch nothing, plants inside buildings and water edges in the air. 321 views were taken. Flicker was confirmed with pictures taken 3 mm apart, missing bodies by letting the hero walk into the object, and all 165 resting places by bringing the hero back to them.
- Without using the list, these scans came across 15 entries of the first pass again: BT02, BT05, CM01, CM03, FS03, FS04, HC01, LH04, LH05, OC01, OC03, RW03, SC01, SC02 and SK01. The remaining first-pass entries were not tested again.
- Checked and dismissed: the forge chimneys, the basalt rings around both skerries, the casting mould in First Casting, the boat slope, the great bells, hanging lanterns, round tables and the hills around the meadow.
- Not covered: animations, fights, animals and enemies on the move, and puzzle states between start and finish. Places were sampled, so small faults between the points can remain.

## Targeted gameplay tests of the first pass

All 11 selections passed, with 254 checks and zero failed assertions. The cage test exercises automatic travel in both directions. It does not try to recall the cage from the upper landing.

| Script | --only selection | Checks |
| --- | --- | --- |
| tools/test_belfry.gd | ropewalk,casting | 14 |
| tools/test_beneath.gd | cage,seats | 32 |
| tools/test_crypt.gd | leaf2,leaf3 | 23 |
| tools/test_drowned_mill.gd | tanks | 25 |
| tools/test_forge.gd | banked,wool,bed | 34 |
| tools/test_lighthouse.gd | shop,boat | 15 |
| tools/test_mill.gd | lane | 9 |
| tools/test_monastery.gd | wash,proofing | 22 |
| tools/test_trails.gd | well,shutters,window_ | 52 |
| tools/test_vault.gd | west,east | 14 |
| tools/test_world.gd | wreck,barrow | 14 |

To repeat a selection, use the project’s Godot .NET executable from the repository root. Substitute the script and selection from the table as needed.

```powershell
godot --headless --path . --audio-driver Dummy --fixed-fps 60 --script tools/test_beneath.gd -- --only=cage,seats
```
