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

The field excerpts use the high-quality Freesound previews. The wind recordings retain their stereo image. The bird calls were filtered and folded to mono so the game can place them in the world.
