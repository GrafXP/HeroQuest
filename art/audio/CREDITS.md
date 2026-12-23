# Audio sources

The recordings below are available under [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/). The game ships the mixes in `assets/audio`. Rebuilding uses the local recordings under `art/audio`.

## Instruments

The acoustic samples are from [Versilian Studios Chamber Orchestra 2 Community Edition](https://github.com/sgossner/VSCO-2-CE/tree/440300901dfe9275fd84e0b7763af1f8443ae62e). They were trimmed, tuned, filtered and levelled for the SoundCraft sampler. Sustained notes crossfade back to the loop point at 35% of the sample. The large drum has an added synthesised bass hit.

| FLAC prefix in `samples/` | Source |
|---|---|
| `piano`, `harp` | Upright Nr1, played pianissimo, and KSHarp |
| `whistle`, `horn`, `brass` | Flute with vibrato, F horn, tuba and tenor trombone |
| `strings`, `spiccato` | Cello, viola and violin sections |
| `crystal` | Medium glockenspiel strikes, also used for pickups, charged attacks and the archery target |
| `taiko`, `frame`, `tek`, `tomlow`, `shaker`, `crash` | VSCO 1 percussion from the same library, including giant drum with mallet and hand, high conga, low tenor drum, shaker and clash cymbals |

`instruments.py` maps the recorded files to MIDI notes. It regenerates only the synthesised instruments. Keep the acoustic files with the sessions.

## Foley and field recordings

| Files in `foley/` | Recording |
|---|---|
| `footstep_*`, `impact*` | [Impact Sounds](https://kenney.nl/assets/impact-sounds) by Kenney |
| `footstep0*`, clothing, belts, creaks, chop, knives and latches | [RPG Audio](https://kenney.nl/assets/rpg-audio) by Kenney |
| `breeze.ogg` | [Forest ambience constant breeze](https://freesound.org/people/kyles/sounds/637559/) by kyles, 32–70 seconds |
| `wheat.ogg` | [Wheat in the Wind](https://freesound.org/people/bdvictor/sounds/240914/) by bdvictor, 16–54 seconds |
| `song0.flac` through `song6.flac` | Seven short calls from [Forest ambience with singing birds](https://freesound.org/people/priesjensen/sounds/488328/) by priesjensen |
| `boots_*.ogg` | Fission9's hiking boots on [grass](https://freesound.org/people/Fission9/sounds/521587/), [gravel](https://freesound.org/people/Fission9/sounds/521588/), [wooden planks](https://freesound.org/people/Fission9/sounds/521589/) and [stone](https://freesound.org/people/Fission9/sounds/521590/) |
| `sand*.flac` | All six sand contacts from [Fantozzi's Footsteps](https://opengameart.org/content/fantozzis-footsteps-grasssand-stone) by Fantozzi |
| `snow*.flac` | [42 Snow and Gravel Footsteps](https://opengameart.org/content/42-snow-and-gravel-footsteps) by Corsica_S, snow-covered gravel takes 5, 6, 8, 9, 10 and 16 |
| `loose_gravel.ogg` | Gravel from [Different Steps](https://opengameart.org/content/different-steps-on-wood-stone-leaves-gravel-and-mud) by TinyWorlds |
| `leaves*.flac` | [20 Rustles, Dry Leaves](https://opengameart.org/content/20-rustles-dry-leaves) by qubodup, takes 9, 10, 15 and 16 |
| `cloth_move*.flac` | Four excerpts from [Fabric Rustling](https://opengameart.org/content/fabric-rustling) by Iochi Glaucus |
| `sole*.flac`, `leather*.flac`, `steel*.flac` | [Fantasy Weapons and Apparel](https://opengameart.org/content/fantasy-weapons-and-apparel-sfx-library) by Vehicle, leather boot steps 1–4, quiver squeezes 5, 7 and 11, sword and knife clashes 1, 2, 4, 5, 12 and 15 |
| `sabre*.flac`, `axe*.flac`, `unsheathe*.flac`, `sheathe*.flac`, `draw*.flac`, `loose1–3.flac`, `flight*.flac` | [Medieval Sound Effects, Weapon Textures](https://opengameart.org/content/medieval-sound-effects-weapon-textures) by Ben Jaszczak and Brian Nelson of Still North Media. Sabre swings, fast draws and sheathing, axe swings, English longbow draws and shots, Scythian recurve arrow passes |
| `swish*.flac` | [Swishes Sound Pack](https://opengameart.org/content/swishes-sound-pack) by artisticdude, takes 1, 3, 4 and 7 |
| `strike*.flac` | [37 Hits/Punches](https://opengameart.org/content/37-hitspunches) by Independent.nu, takes 12, 15, 21, 24, 26 and 36 |
| `wade*.flac`, `water*.flac` | [Splashing Footsteps Shallow Water](https://freesound.org/people/ChristopherJngs/sounds/861369/) by ChristopherJngs and [Wading in Shallow Water](https://freesound.org/people/ryansitz/sounds/342932/) by ryansitz |
| `slosh*.flac`, `splash*.flac`, `crash1.flac` | [Water, Splash and Slime](https://opengameart.org/content/40-cc0-water-splash-slime-sfx) by rubberduck, splashes 2, 5, 11–14. [Six Short Water Splashes](https://opengameart.org/content/6-short-water-splashes) by ezwa, takes 1, 3, 4 and 6. [Ocean Splash](https://opengameart.org/content/ocean-splash) by Thimras |
| `trot*.flac` | Five individual contacts from [Horse Trotting](https://opengameart.org/content/horse-trotting) by EZduzziteh |
| `page*.flac` | [10 Book Page Flips](https://opengameart.org/content/10-book-page-flips) by StarNinjas, takes 1, 2 and 6 |

The field excerpts use the high-quality Freesound previews. The wind recordings retain their stereo image. The bird calls were filtered and folded to mono so the game can place them in the world.

The short FLAC effects are trimmed mono excerpts with low-frequency rumble removed and levels matched. The weapon textures were downsampled from 192 to 48 kHz. `build_sfx.py` cuts the boot recordings at the individual contacts, adjusts speed and tone, and layers the effects into the final game sounds.
