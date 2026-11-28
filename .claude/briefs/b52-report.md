# B52 report (hysteresis for far LOD)

Branch `B52-far-hysteresis`, head `59c11ace` (commit `996af7c7`, then feature/lod-lifecycle merged). Agent: Sonnet 5.5, medium. Files:
`FarTileSelector.cs`, `FarView.cs` (`Reselect`, 8 lines), `NearFirstGate.cs`; tests `FarTileSelectorTests`, `FarViewFlightTests` (oracle),
`FarViewLifecycleTests`, `NearFirstGateTests`.

Built: `FarTileSelector.MergeFactor = 1.15` and an optional `previous` leaves argument: a tile splits at `SplitDistance`; a tile split in the
previous selection stays split until the nearest point is 1.15 times it; the leaves still partition the ground. `FarView.Reselect` passes
the previous leaves unless there is no history, the eye moved more than `AheadBlocks` (160, a jump) or the voxel radius, reach or inner flag
changed (`Reconfigure` and `SetNearReady` already reset); the look-ahead stays stateless. `NearFirstGate.RearmBlocks` = 64 and a `Kept`
counter: once the gate has opened because the eye left, an `Arm` within 64 blocks of where it opened is ignored.

Failing first: 919 centres swinging 2 blocks each way inside the band: 68,992 splits and merges on the old rule, 0 now. Tile builds on
`FarViewLifecycleTests`' flight out and back (600 frames, 0 uncovered both): 114 to 91; a swing after the flight 94 / 116 to 93 / 99.

Bug in a test: `FarViewFlightTests` "AFastEyeAndTheGateArming" (3 cases) recomputed the leaves statelessly as its oracle and reported sky
under leaves the view no longer chose; the oracle now chains `previous` from a first choice at the start, as the view does (it still
asserts no sky under every chosen leaf).

Tests: first full run before the oracle fix: Game.Tests 3 failed (those cases), Game.Core.Tests 1 failed (`HeightModelTests` coast fade,
passed alone 18 of 18, 59 s at load 16; Game.Core untouched). After the fix the touched classes pass; the full run was not repeated (the
gate covers it). Build 0 warnings, format clean, validate.

Known, not fixed: a few more small tiles on the trailing side inside the band (the intended cost); the swing test reports builds without
asserting them.

Architecture text: "Tile selection has hysteresis (B52): a tile splits at its SplitDistance and, once split, merges only beyond 1.15 times
it (`FarTileSelector.MergeFactor`), using the previous selection's leaves. A jump of the eye (over 160 blocks), or a change of the voxel
radius, reach, inner flag or settings, resets it. The near-first gate, once opened by the eye leaving, ignores a re-arm within
`RearmBlocks` (64 blocks) of where it opened."
