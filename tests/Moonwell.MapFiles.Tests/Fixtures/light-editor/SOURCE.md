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
