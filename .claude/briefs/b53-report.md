# B53 report (far test and allocation clean-up)

Branch `B53-far-cleanup`, head `0ece7f0b` (feature/lod-lifecycle merged before the full run). Agent: Haiku 5.5. Commits `5998d603`
(finding 5), `a15047d8` (finding 12), `3a0ea623` (finding 13a), `eefb1103` (finding 13b).

Built: `FarCoarseLevelsTests` "Level 3" compares every column the level-3 footprint reads with `FarTerrainSampler.At` without a scope
(failing first: halving fx in the blend fails it); `FarScope`'s corner table sized on its need (samples / 4, or samples when coarse; a
call past it computes the surplus unshared): 1,024 samples at L2/L3 787 KB to 543 KB, L4 coarse 787 KB to 578 KB (`FarScopeAllocationTests`);
`ColumnGroup.CopyWindowTo` throws `ArgumentOutOfRangeException` for a window outside the group (`ColumnGroupWindowTests`, 2 of 3 failed
without it); the coast's far digest place is the centre of the nearest level-7 section holding land and water (coast far equalled sea far):
two digests re-recorded, one per world (free2026 and free42 coast far); the other ten unchanged.

Tests: full 14,421 passed, 0 failed, 9 skipped; timing 23; build 0 warnings; format clean; validate.

Known, not fixed: `FarScope`'s column tables still six slots a sample; the corner table's 1,024-slot floor; coarse levels assume
`latticeBlocks` = 4; finding 12's draw calls, `Assemble` allocations and `ColumnBandCache` not in scope.

Architecture text: "The far coast's stacks are made at a shore (the nearest level-7 section holding land and water), since the coast's own
chunk is open sea at that scale."
