# Changelog

## Unreleased — 0.1.0 development

### Added

- Geode worktable prototype with adjustable jaws and a horizontal turntable for small and large geodes.
- Dedicated first-/third-person hammer and chisel strike animations, with the chisel held in the offhand.
- Material-dependent splitting resistance (one to four strikes per position); four positions for small geodes and six for large ones.
- Persistent processing progress, rotation, impact sound and one durability point per tool per valid survival strike.
- Progressively growing, irregular cracks following the geode's surface.
- Material-colored rock chips and fine dust at the impact point of each validated strike.
- Separate dry and resonant fracture sounds, selected from the geode's persistent solid or hollow interior. Initial hollow probability: 5% for small geodes and 50% for large geodes.
- Worked geode variants retaining their material, mineral and progress when removed, carried, placed or picked up again.
- German and English worktable and geode interface text.

### Compatibility

- Vintage Story target: 1.22.8.
- Support for Geodes and Gemstones and its community fork, with the required compatibility patches for the original mod.
- The original geode assets and their recipes are unchanged.

### Development status

This is a tested work-in-progress, not a public release. The final split and randomized output, survival worktable recipe and smooth rotation animation are still planned.

The current strike, crack, worked-geode state, impact particles and both fracture sounds have been tested in-game. Isolated server tests verified variant conversion and the persistence of progress with both supported baseline mods.
