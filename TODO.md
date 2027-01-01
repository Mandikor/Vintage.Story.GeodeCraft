# Geode Craft — TODO

## Next steps

- [ ] Design and implement higher-value luxury-trader purchases for polished specimens, respecting saved finish state and size/mineral/interior differences.
- [ ] Add special exhibition pieces for polished halves while preserving their finish; ordinary furniture remains the original mod's role.
- [ ] Review grinding duration, abrasive lifetime and polishing costs during survival balance testing.
- [ ] Integrate actual Vanilla mechanical drive at the rear axle, with optional automatic water feed in a later upgrade.
- [ ] Validate the actual Toolsmith integration in-game; extend cleaning, mineral uses and optional mod integrations.
- [ ] Remove development-only finishing preview blocks when their save compatibility and release handling are decided.

- [ ] Recheck rotation wrap-around and renderer transitions after removal, reinsertion and chunk reload.
- [ ] Verify immediate retry after cancelling a pry and check reward collection for loss or duplication before release.
- [ ] Regression-test damage persistence, both geode sizes, survival tool wear and multiplayer interactions.
- [ ] Balance the material-dependent splitting resistance, survival material costs, and yields.
- [ ] Validate multiplayer behavior, survival balance, translations and save compatibility before the first public release.

## Completed

- [x] Five visible surface states with cached meshes, material-matched 16/32-pixel overlays, progressively diminishing three-dimensional relief and reflective polish for small/large, solid/hollow specimens. Keep natural interior crystals and original block IDs unchanged.
- [x] Show fresh fracture roughness during opening and retain the correct stage in held, inventory, placed, contained and finishing-station meshes; refresh the station mesh when a pass completes.
- [x] Short stationary glints on illuminated, placed polished halves, with distance-aware dynamic light from held sources. Confirmed in-game with natural and carried light.
- [x] Protect any started or completed finishing work from conversion to original geode products; keep untouched large hollow halves convertible.
- [x] Verify five command-issued surface stages, legacy integer attributes, 25 relief shape-stage cases, 2,160 matching texture resolutions and 5,000 glint positions. Final surface appearance approved in-game; no overlay size warnings in the client log.

- [x] Persistent per-specimen finishing state and progress: untreated, coarse-ground, medium-ground, fine-ground and polished, using the existing 480 specimen block variants. State survives removal, placement, pickup and reinsertion.
- [x] Sequential wet-contact processing with coarse sand, medium quartz, fine flint and leather/iron-oxide polishing pads. All four grades and progress retention confirmed in-game.
- [x] Material-dependent pad wear; precise accounting stops at pass completion, pad exhaustion or dry running. Fresh pads stack to eight; partly used pads preserve durability and cannot merge.
- [x] Destroy exhausted pads on deliberate removal (with a tearing sound), or when dismantling the station; return usable pads unchanged. Wear and disposal confirmed in-game.
- [x] Dynamic red-yellow-green percentage colors for pad condition and pass progress, including completed-pass 100% feedback; client-confirmed.
- [x] Native server checks for 480 specimen variants, four sequential passes, partial wet time, placement/pickup, all four pad grades, wear and exhausted-pad removal.

- [x] Separate two-block finishing station with fourteen wood variants, four-way orientation, modular survival assembly and native multiblock removal.
- [x] Round, balanced platter geometry shared by the splitting station, standalone turntable and finishing station; client-confirmed.
- [x] Craftable sand, crushed-quartz and powdered-flint abrasives, four sheets per pad, pad stack size eight; optional Toolsmith recipe integration tested with an isolated fixture.
- [x] Direct mounting and removal of abrasive pads and small/large specimens; stationary geode with animated, size-adjusted swivel pressure arm, screw and leather pad.
- [x] 10-litre reservoir with ordinary, salt and hot water, native containers, visible fill level, manual tap and continuous 0.025 L/s flow; client-confirmed.
- [x] Hand-cranked platter and matching crank rotation (2:1), smooth acceleration and coast, outward-facing grip, interlocks and continuous rendering.
- [x] Rock-colored wet grinding effects with distinct particle sizes and fine spray for each abrasive grade; speed-/grade-dependent native positional audio, water flow sound and adjusted mix, confirmed in-game.
- [x] Isolated server regression checks in all four orientations for assembly/recovery, pad placement and state, pressure arm, water, crank motion and wet-abrasion gating.

- [x] One-for-one conversion of intact large hollow halves into matching original 10-litre containers at the empty worktable; liquid storage and original furniture crafting confirmed in-game.
- [x] Restore original handbook details for all rock variants; show matching furniture recipes and cycling rock/wood previews without duplicate furniture search entries. Non-andesite recipes tested in-game.
- [x] Dedicated automatically populated creative tabs for both supported base mods and Geode Craft; preserve existing tabs, avoid duplicate orientations and keep hidden processing states out of the survival handbook.
- [x] Correct upside-down mineral-find inventory previews and the missing very aged and rotten display-stand texture in both base mods. Visual corrections confirmed in-game.

- [x] Versioned server-owned configuration: disable or re-enable 38 original processing grid recipes and direct large-geode chisel splitting together; preserve other recipes and intact pickup. Both settings confirmed in-game.
- [x] Accept previously cracked small geodes at the worktable with half-completed strike progress.
- [x] Restore all 60 original world-generation rules in the modern asset layout while keeping spawn rates unchanged; matches the fork and confirmed natural small and large geode generation in a new world.

- [x] Three-stage survival worktable construction: wood-specific base, brass turntable with wooden axle, and leather-padded brass clamps; assembly in the world, four-way placement and wood/orientation preservation confirmed in-game.
- [x] Recover the complete worktable when broken; return separate components from the intermediate stage.
- [x] Align opening halves and loose finds to the clear front/rear axis; release small-geode jaws smoothly during prying and restore clamping on cancellation.
- [x] Document the survival recipes and the model-editing constraints.

- [x] Persistent upper/lower damage from careless held strikes, branching cracks, audible feedback, reduced intact-half yield and extra loose finds.
- [x] Opening one- and two-sided damaged geodes, separating loose finds from surviving halves, and eliminating item-atlas rendering stutter, confirmed in-game.

- [x] Improved third-person strike posture and hammer-to-chisel contact, confirmed in-game.
- [x] Fixed rotation-start flicker; third-person prying and collection observed in-game.
- [x] Cancelled prying returns the geode to its closed state without rewards or chisel wear.
- [x] Excess rewards drop to the ground with a full inventory.
- [x] Smooth turntable animation tested in-game.

- [x] In-world geode opening, persistent randomized output, and corrected small-geode mineral textures tested in-game.
- [x] In-game testing of material-colored impact particles and solid/hollow fracture sounds.
- [x] Support both original Geodes and Gemstones and its community fork on Vintage Story 1.22.8.
- [x] Small/large geode placement, fitted jaws, hammer/chisel animations and controlled strikes.
- [x] Material-dependent strike progress, turntable positions, tool durability and growing surface cracks.
- [x] Persistent worked-geode state, visible in the inventory, in hand and when placed in the world.
- [x] Server and client testing of the current prototype.
