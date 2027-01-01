# Changelog

## Unreleased — 0.1.0 development

### Added

- Connect the finishing station to the vanilla mechanical power network through its rear axle, using a native consumer with the quern's base resistance of 0.1. Support direct creative motors, wooden axles, angled gears and transmissions with clutches in all four station orientations.
- Automatic mechanical operation follows the network's geared speed and available torque; processing speed and abrasive wear scale with rotation. The front hand crank does not rotate during motor operation and is available again when no mechanical rotation is present. Existing manual water flow and safe mounting/removal interlocks remain in effect.
- Separate rear-shaft and front-crank rendering, with the rear shaft following native network rotation. Upgrade the matching drive-side multiblock proxy on existing stations while preserving the controller and mounted contents; keep the technical proxy hidden from the creative inventory.

- Luxury traders directly purchase unwrapped, fully polished halves in 20 demand categories by size, mineral and solid/hollow interior. Accept any matching host rock, with prices of 5-9 rusty gears for small specimens and 16-24 for large specimens. Keep native trader funds, stock, refresh and original packed-geode offers.
- Three survival-craftable exhibition pedestal designs (fluted column, four-legged stand and paneled museum plinth) in 14 woods. Fitted brass-and-leather cradles support both specimen sizes and fillings while preserving all finishing attributes.
- Three distinct 3x3 shaped recipes per wood with identical ingredients: one matching debarked log, four boards, four brass nails and strips, one brass ingot and one normal leather. All 42 recipes use a consistent top row for the holder materials.
- Facing-aware pedestal placement in 22.5-degree steps (16 orientations), with matching selection and collision bounds.
- Right-click with the vanilla wrench to select seven cradle inclinations, from 0 to 90 degrees in 15-degree steps. Default 45 degrees, persistent angle while placed, tooltip feedback and moving holder geometry with matching specimen and polished glints.
- Retrieve the mounted specimen unchanged with an empty hand. Survival dismantling returns the pedestal and exact specimen separately; a newly placed pedestal defaults to 45 degrees.

- Five visible, cached surface finishes on the existing specimen variants. Fresh cut faces have tiny three-dimensional rock and mineral tips; each grinding pass reduces their size and number, while translucent abrasion textures show the respective grit and the final polish is reflective.
- Solid halves retain a widely distributed relief across the entire fracture face; hollow halves are refined only on their rim, preserving all natural interior crystal geometry. Fresh fracture relief is visible when the geode opens, and the saved surface stage is reflected in world, held, inventory, contained and finishing-station meshes.
- Brief stationary glints on placed polished halves. Light-dependent, distance-limited client particles respond to placed and carried light sources; the particle positions are sampled from the polished cut surfaces, never from the hollow cavity.
- Protect started and completed finishing work from the one-for-one conversion to original geode products. Untreated large hollow specimens remain convertible.

- Persistent five-stage finishing state on existing geode half variants, with a saved fractional progress value and block entity preserving the specimen on placement, pickup and block drops. Existing halves default to untreated.
- Three sequential grinding passes and a final polishing pass using a leather/iron-oxide pad. Productive wet contact requires the appropriate pad, water, clamping and a running drive. Work duration depends on size, solid/hollow interior and host-rock resistance.
- Server-authoritative pad wear proportional to productive work time and rock hardness. Remaining durability is stored per pad; fresh pads stack to eight, worn pads cannot merge. Progress and wear stop precisely at completion, exhaustion or loss of water.
- Exhausted pads disintegrate on removal with a native tearing sound, and are not dropped when the station is dismantled. Usable pads retain their wear on removal.
- Dynamic VTML tooltip percentage colors (red at 0%, yellow at 50%, green at 100%) for remaining pad condition and pass progress. A completed mounted pass displays 100% while the next step is identified.

- Separate modular two-block finishing station with 14 wood variants, four-way native multiblock placement, existing worktable and brass platter as components, and a craftable drive/pressure-arm assembly.
- Vanilla-inspired bucket, raised water reservoir, segmented copper chute, swivel axle, hand crank and rear mechanical axle; evenly rounded turntable model shared across both stations and the standalone component.
- Three abrasive-sheet recipes (sand/coarse, crushed quartz/medium and powdered flint/fine) using parchment and hot pitch glue; four matching sheets create one interchangeable pad, stackable up to eight. Quartz-family fragments can be crushed into crushed quartz.
- Optional Toolsmith integration: use its existing coarse paper recipe, craft Geode Craft coarse pads with Toolsmith paper, and convert Geode Craft sheets to Toolsmith paper without a duplicated basic recipe.
- Mount and remove grinding pads and both specimen sizes in the world. Animated swiveling pressure arm and rotating screw lower the leather pad to the correct specimen height; small halves receive a fitted insert. Persist mounted pads, halves and clamp state.
- A 10-litre reservoir accepts fresh, salt and hot water from native liquid containers. A manually operated tap consumes 0.025 litres per second while open, with changing water level, lever position and flowing droplets.
- Hold right-click with an empty hand on the crank to operate the platter. Smooth acceleration and coast, 2:1 gearing, rotating abrasive and fixed specimen; interlocks prevent manipulations while moving.
- Host-rock-colored wet abrasion particles and fine spray differentiated by grit. Positional native sound layers for crank, abrasive contact and water, mixed by grit and speed with smooth transitions. All four mono sound layers verified as playing in the client.
- English and German instructional text and tooltips for finishing-station interactions.

- Sneak-right-click an empty assembled worktable with a large intact hollow half to convert one specimen into the corresponding original 10-litre liquid container, preserving its rock and mineral. Original furniture recipes remain usable even when legacy processing is disabled.
- Full original geode handbook access, including non-andesite detail pages, matching furniture recipes and rotating rock/wood previews. Redundant furniture search entries are suppressed while direct detail links remain available.
- Dedicated automatically populated Geodes and Gemstones and Geode Craft creative tabs, preserving all existing categories and one canonical orientation per directional block.

- Versioned server-side configuration in ModConfig/GeodeCraft.json (ConfigVersion: 1), with EnableOriginalProcessing disabled by default. Both modes tested in-game.
- Original processing can be re-enabled with one switch, restoring the 38 grid recipes and direct large-geode chisel splitting. When disabled, collection returns the closed large geode; packing, trading and unrelated recipes are preserved.
- Previously cracked small geodes can be processed on the worktable starting at half their required strikes.

- Geode worktable prototype with adjustable jaws and a horizontal turntable for small and large geodes.
- Modular survival construction: 14 wooden base variants, brass turntable with a wooden axle, and leather-padded brass clamp assembly. Craft the components in the grid and install the turntable and clamps in the world.
- Native four-way placement, preserving the wood and orientation through both assembly stages; retain the original prototype and earlier base codes for existing saves.
- Breaking the intermediate table returns its base and turntable separately. Breaking the complete table returns the assembled worktable in the same wood variant.
- The initial strike location is saved as the crack starting point.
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

- Match the rear axle's cross-section to the vanilla shaft and enlarge the brass bearing accordingly; keep the connector centered at half-block height on the right-hand station block in all four directions. Update all static finishing previews to match.

- Restrict exhibition recipes to matching plank and debarked-log wood variants, excluding decayed logs without matching boards, preventing invalid recipe-output errors during startup and crafting.

- Match the original cut-edge mineral area and slim rock rim, including rock-colored corner caps, on custom half models.
- Match texture overlay resolutions to 16-pixel small mineral textures or 32-pixel rock and large mineral textures; eliminate ignored composites and resolution warnings.
- Honor both integer and long attributes when reading saved surface stages, including the native command JSON format; reject invalid stages without changing normal saved attributes.
- Refresh the mounted specimen mesh when its finishing stage changes, independently of water-level thresholds.

- Flush-mounted abrasive surfaces without the previous floating appearance; elongated outward-facing crank grip and matching interaction hitbox.

- Correct the GUI-only rotation of fragment, crystal and cluster finds for all five minerals, matching the native item convention; ground and worktable rendering stay unchanged.
- Correct the original and fork display-stand texture path for very aged and rotten wood from `debarked/veryagedrotten` to the existing `debarked/veryrotten` texture, preserving all other wood and mineral textures.

- Restore all 60 original Geodes and Gemstones 1.2.1 generation rules in the worldgen/blockpatches/ asset layout required by Vintage Story 1.22.8. The original and fork definitions match exactly; no spawn-rate changes or duplicated fork rules.

- Improved third-person strike animation with a more natural arm position and aligned hammer-to-chisel contact.
- Eliminated the visible flicker at the start of turntable rotation by keeping the mounted geode, jaws and cracks in a continuous renderer.
- Small-geode interior and mineral-finding UV coordinates now sample the colored center of the original textures instead of the black corners.
- Loose finds on the worktable use the block texture atlas instead of the item atlas, preventing repeated terrain rendering errors and stuttering.
- Opening halves and loose finds align to the table's clear front/rear axis rather than rotating into its clamps at diagonal or side approaches.
- Small-geode clamps move outward during opening, allowing the halves and loose finds to clear the jaws; cancellation restores the clamped state.

### Compatibility

- Vintage Story target: 1.22.8.
- Support for Geodes and Gemstones and its community fork, with the required compatibility patches for the original mod.
- The original mod archives remain unmodified. At runtime, original processing recipes and large-geode chisel loot are disabled by default and can be restored using the versioned server configuration.

### Development status

This is a tested work-in-progress, not a public release. Final splitting and randomized output are implemented. The author successfully tested opening geodes in-game and confirmed the corrected small-geode mineral textures. The author confirmed the smooth, resistance-dependent per-strike rotation in-game. The author also confirmed the revised third-person strike animation, flicker-free rotation, cancellation without rewards or chisel wear, and excess rewards dropping to the ground when the inventory is full. The author also confirmed the one- and two-sided damage outcomes, the separated arrangement of surviving halves and loose finds, and the absence of the rendering stutter. Automated checks covered 2,400 crack geometry cases and 100 persistent damage/yield trials. The author successfully tested modular survival crafting and assembly, facing-aware placement, completed-table recovery, opening direction and smooth release of the small-geode clamps. Automated checks also covered 1,800 opening direction cases and 14 jaw travel states for the old and new worktable models.

The current strike, crack, worked-geode state, impact particles and both fracture sounds have been tested in-game. Isolated server tests verified variant conversion, the persistence of progress, 480 geode/filling combinations per supported baseline mod and exact reward persistence after restart.

The configuration was checked against both base mod archives: 38 processing definitions disabled, 18 unrelated recipes preserved, and all six direct chisel drop groups replaced with an intact geode. The author verified the disabled and enabled modes in-game. An isolated new 1.22.8 server world with the original mod produced 42 small and three large naturally generated geodes across 49 spawn chunk columns; the author independently confirmed restored generation in-game.

The author confirmed the one-for-one original half conversion, the 10-litre liquid container and furniture crafting with andesite, granite, limestone, bauxite and sandstone. Non-andesite handbook details and rotating recipe previews are confirmed in the client. Registry checks against each supported base mod verified 120 original half pages, 1,920 furniture recipe variants, 2,787 base-mod creative entries and 794 Geode Craft creative entries with no duplicate tab memberships. The author confirmed both creative tabs, corrected mineral-find inventory orientation and the repaired rotten-wood display stands in-game.

The author successfully assembled and operated the separate finishing station, crafted all three abrasive grades, verified flush pad mounting, both clamp sizes, the multiple reservoir container types, the tap and visible water flow, the hand crank, the wet-abrasion effects and final audio balance. The main project builds without warnings or errors. Isolated native server tests verified 56 station variants and four-direction assembly/removal, pad state and attribute persistence, 16 clamp/specimen tests, the three water types, 10-litre capacity and exact simulated drain timing, continuous crank phase, coast, clamp interlocks and wet abrasion gates. Optional Toolsmith recipes were checked with an isolated fixture, not the actual mod. The author subsequently confirmed all three grinding passes, the final polishing pass, persistence through removal and placement, pad wear and exhausted-pad disposal, and dynamic percentage colors in-game. Isolated native tests covered 480 specimen variants, sequential stage transitions, exact wet-contact accounting, placed-half persistence, all four pad grades, durability and disposal in four orientations. The build remains warning- and error-free. Visible surface changes are now complete. The author confirmed the final rough-to-polished appearance for solid and hollow halves, visible fracture relief during opening, and stationary glints in daylight and in carried light. Model validation covered 25 shape-stage roughness combinations, 248 remapped cut faces, 2,160 texture-size matches across both supported base mods and 5,000 sampled glint positions; the corrected client log contained no finishing-overlay size warnings. Dynamic lighting tests checked torch and lantern falloff and excluded dim or distant emitters. Conversion protection was tested in-game. Polished-specimen trade and the three exhibition pedestal designs are complete. Mechanical power is now complete. Future natural geode shapes, survival balance, actual Toolsmith gameplay, optional automatic water supply, and multiplayer regression testing remain open.

The author also confirmed the luxury-trader purchases of polished specimens and the three exhibition pedestals, including the 22.5-degree placement increments, seven wrench-adjusted inclinations, crafting recipes and survival recovery of the pedestal and geode. Native trade tests covered all 480 specimen variants in each supported base mod. The final isolated pedestal probe passed 12,689 checks on 1.22.8, including 672 block variants, 42 registered recipes and their native crafting outputs, angular positioning, preservation of mounted specimens and saved inclination, and matching mesh/glint transforms. The test server startup reported no recipe resolution errors.


The rear mechanical drive was verified in an isolated Vintage Story 1.22.8 server using Geodes and Gemstones: 370 checks passed, covering 16 native power circuits (direct creative motor, wooden axle, angled gears, and transmission with clutch in all four station orientations), actual network resistance, wet-only progress and pad wear, water consumption, disconnection and multiblock removal. The author confirmed the mechanical and manual drive handover, stationary crank during powered operation, speed and torque behavior, and the placement, clamping, grinding and removal interlocks in-game.
