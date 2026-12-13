# World Editor 3.0 Light Editor files: war3map.w3l

Copied unchanged on 2026-12-13 from the fixtures of inwc3/wc3libs pull request 102 (merged 2026-09-15, commit `a7cc4b4`),
licensed Apache-2.0. They are World Editor 3.0's own output.

| File                   | Bytes | Holds                                                                                              |
| ---------------------- | ----- | -------------------------------------------------------------------------------------------------- |
| `war3map.w3l`          | 102   | version 3; first path `05a5f320-9ab4-47d3-85c4-142625f983e1.mdl`, terrain path `1067db77-5b50-4a5c-8b62-8008c4529a51.mdl`, numbers 0, 1, 0 |
| `war3map.empty.w3l`    | 22    | version 3; both paths empty, numbers 0, 0, 0 (the file every map the editor saves has with no custom light) |

## Saved by mdlsvensson

`war3map.both.w3l` and `war3map.separate.w3l` were saved by World Editor 3.0.1.24371 on 2026-12-13 from one map, with a custom
terrain light and a custom unit light. The first is the folder save with the Light Editor's dropdown on "Both", the second
the same map saved again with the dropdown moved off "Both". Both are 102 bytes.

| File                  | Unit model                                      | Terrain model                                   | Numbers |
| --------------------- | ----------------------------------------------- | ----------------------------------------------- | ------- |
| `war3map.both.w3l`    | `a8ba8c8a-8e72-46c3-b518-e76aeaa3de38.mdl`      | `56542caa-a3d6-4683-a48a-b7424da79cc5.mdl`      | 1, 1, 1 |
| `war3map.separate.w3l`| `a8ba8c8a-8e72-46c3-b518-e76aeaa3de38.mdl`      | `56542caa-a3d6-4683-a48a-b7424da79cc5.mdl`      | 1, 1, 0 |

The editor's script for both saves calls `SetDayNightModels( "56542caa-….mdl", "a8ba8c8a-….mdl" )`.

# Light Editor models: MDL text and MDX presets

World Editor 3.0's Light Editor saves a custom day and night light as a model. These are the files, unchanged.

| File | Form | Origin |
| ---- | ---- | ------ |
| `56542caa-a3d6-4683-a48a-b7424da79cc5.mdl` | MDL, CRLF line ends | The terrain light's model of a map saved by World Editor 3.0.1.24371's Light Editor on 2026-12-13, with both custom lights on, in the map's folder. |
| `a8ba8c8a-8e72-46c3-b518-e76aeaa3de38.mdl` | MDL, CRLF line ends | The unit light's model of the same map. Byte for byte the same as the terrain one. |
| `1067db77-5b50-4a5c-8b62-8008c4529a51.mdl` | MDL, LF line ends | A model from the fixtures of inwc3/wc3libs pull request 102 (commit `a7cc4b4`, Apache-2.0), saved by an earlier build of the same editor. It came through git, so the editor's own line ends are not known from it; it is here as the LF input. With the CRs taken out it differs from the files above in the two comment lines at the top and one key time (15193 here, 15333 there). |
| `Terrain/lordaeron-copy.mdx` | MDX | The preset World Editor 3.0.1.24371's Light Editor saved as a copy of the Lordaeron terrain light (`Documents\Warcraft III\EnvLights\Terrain`). Byte for byte the game's own `Environment\DNC\DNCLordaeron\DNCLordaeronTerrain\DNCLordaeronTerrain.mdx`. |
| `Unit/lordaeron-unit-copy.mdx` | MDX | The same for the Lordaeron unit light (`EnvLights\Unit`); byte for byte the game's `DNCLordaeronUnit.mdx`. |

The MDX files are kept as the editor wrote them, as test input.

## Edited light

`edited/a8ba8c8a-8e72-46c3-b518-e76aeaa3de38.mdl` (2828 bytes, CRLF line ends) is the unit light's model of a third map saved
by World Editor 3.0.1.24371 on 2026-12-13 (15:35), after the light's values were changed in the Light Editor. Against the
unedited file of the same name above it has `Intensity 1.65`, `AmbIntensity 2.15`, `ShadowIntensity 4.3`, six moved Color key
times, `AmbColor 10` with a new key `39494: { 0, 0, 0 }` (tangents all zero) and moved times, the Rotation key at time 32032
instead of 333, and a later export time in the second comment line.

# Post Processing window: war3mapPostProcessing.txt

`post-processing/war3mapPostProcessing.txt` (81 bytes, LF line ends, no byte order mark) was saved by World Editor 3.0.1.24371 on
2026-12-13 (21:40) by mdlsvensson, in a map's folder save, from the window's changes only: Enable Bloom, Enable Tonemap and
Override Ambient Occlusion Settings ticked, Base Intensity 0.80 and Exposure 1.50 changed, every other field left at the value
the game's own `PostProcessingConfig.txt` has. It holds `[Bloom]` `BaseIntensity=0.800000` `Enabled=1`, a blank line,
`[Tonemap]` `Enabled=1` `Exposure=1.500000`, a blank line. The ticked ambient occlusion override wrote nothing, so the editor
was seen to write only the values that differ from the game's file, in this one sample.

The same map's `war3map.doo` (354 bytes, version 13, sub-version 11) is in the build tests' fixtures
(`tests/Moonwell.Build.Tests/Fixtures/DoodadLights`, with a copy of this file): three doodads, an edited torch (`LOth`: Casts
Shadows on, Intensity 2, Shadow Start 6, Shadow End 7, Quadratic Falloff 0.8, Linear Falloff 0.9, Damping 1, pure green), a
Glowing Brazier (`LObz`) and an untouched torch, each with one light.
