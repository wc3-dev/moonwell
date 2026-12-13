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
