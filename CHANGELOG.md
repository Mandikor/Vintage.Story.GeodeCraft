# Changelog

## Unreleased — 0.1.0 development

### Added

- Geode worktable prototype with adjustable jaws and a horizontal turntable for small and large geodes.
- Dedicated first-/third-person hammer and chisel strike animations, with the chisel held in the offhand.
- Material-dependent splitting resistance (4–16 strikes for small geodes, 6–24 for large ones), with one angular position per strike.
- Persistent processing progress, rotation, impact sound and one durability point per tool per valid survival strike.
- Progressively growing, irregular cracks following the geode's surface.
- Smooth turntable rotation after every valid strike, with the mounted geode, jaws and surface cracks moving together; each step is 360 degrees divided by the required strike count.
- Material-colored rock chips and fine dust at the impact point of each validated strike.
- Separate dry and resonant fracture sounds, selected from the geode's persistent solid or hollow interior. Initial hollow probability: 5% for small geodes and 50% for large geodes.
- Worked geode variants retaining their material, mineral and progress when removed, carried, placed or picked up again.
- Dedicated two-second pry-open animations in both perspectives, temporary suppression of conflicting chisel-ready poses, and an opening interaction requiring a fully scored geode and a right-hand chisel.
- Visible opening halves, persistent natural yield and collectible geode halves, mineral fragments, raw crystals and crystal specimens.
- Dedicated final splitting sounds for solid and hollow geodes, with longer brittle fracture and falling-chip tails.
- Stored rewards remain unchanged through world reload; the closed original cannot be recovered or opened twice.
- Careless follow-up strikes when holding the interaction button create persistent branching fractures in one or both halves, with distinct audible feedback. Controlled single strikes remain unchanged.
- Damaged geodes yield fewer intact halves and additional loose mineral finds; doubly damaged geodes collapse into fragments without opening an intact lid.
- Visible loose fragments and crystals on the worktable, separated from any surviving half.
- German and English worktable and geode interface text.

### Fixed

- Improved third-person strike animation with a more natural arm position and aligned hammer-to-chisel contact.
- Eliminated the visible flicker at the start of turntable rotation by keeping the mounted geode, jaws and cracks in a continuous renderer.
- Small-geode interior and mineral-finding UV coordinates now sample the colored center of the original textures instead of the black corners.
- Loose finds on the worktable use the block texture atlas instead of the item atlas, preventing repeated terrain rendering errors and stuttering.

### Compatibility

- Vintage Story target: 1.22.8.
- Support for Geodes and Gemstones and its community fork, with the required compatibility patches for the original mod.
- The original geode assets and their recipes are unchanged.

### Development status

This is a tested work-in-progress, not a public release. Final splitting and randomized output are implemented. The author successfully tested opening geodes in-game and confirmed the corrected small-geode mineral textures. The author confirmed the smooth, resistance-dependent per-strike rotation in-game. The author also confirmed the revised third-person strike animation, flicker-free rotation, cancellation without rewards or chisel wear, and excess rewards dropping to the ground when the inventory is full. The author also confirmed the one- and two-sided damage outcomes, the separated arrangement of surviving halves and loose finds, and the absence of the rendering stutter. Automated checks covered 2,400 crack geometry cases and 100 persistent damage/yield trials. The survival worktable recipe is still planned.

The current strike, crack, worked-geode state, impact particles and both fracture sounds have been tested in-game. Isolated server tests verified variant conversion, the persistence of progress, 480 geode/filling combinations per supported baseline mod and exact reward persistence after restart.
