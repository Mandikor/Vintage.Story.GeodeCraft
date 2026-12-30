# Geode Craft — TODO

## Next steps

- [ ] Design and implement cleaning, grinding and polishing as in-world workstation upgrades; extend mineral uses and optional mod integrations.

- [ ] Recheck rotation wrap-around and renderer transitions after removal, reinsertion and chunk reload.
- [ ] Verify immediate retry after cancelling a pry and check reward collection for loss or duplication before release.
- [ ] Regression-test damage persistence, both geode sizes, survival tool wear and multiplayer interactions.
- [ ] Balance the material-dependent splitting resistance, survival material costs, and yields.
- [ ] Validate multiplayer behavior, survival balance, translations and save compatibility before the first public release.

## Completed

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
