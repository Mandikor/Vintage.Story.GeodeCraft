# Geode Craft

**An immersive geode-working add-on for Vintage Story.**

Geode Craft expands the experience of discovering and processing geodes. Its goal is to make mineral preparation a hands-on craft performed in the world, rather than a simple crafting-grid recipe.

## Current development features

- A modular, survival-craftable worktable in 14 wood variants, with a brass rotating platform and leather-padded adjustable clamps for small and large geodes.
- Controlled strikes with a hammer in the right hand and a chisel in the left hand, supported by first- and third-person animations.
- Material-dependent splitting resistance: harder host rocks require more strikes, with smaller smooth turntable increments after each strike.
- Visible cracks that begin at the first strike location and grow around the shell as the geode is worked.
- Careless repeated strikes can damage one or both halves: hold the interaction button to risk an additional fracture, or use individual clicks for controlled work. Damaged halves yield more loose mineral finds instead of intact specimens.
- Stone chips and dust matching the host rock, accompanied by distinct fracture sounds for solid and hollow interiors.
- Persistent processing progress, including the hidden interior type. Partially worked geodes retain their cracks when carried, placed, or returned to the worktable.
- Normal tool durability consumption during survival gameplay.
- A dedicated chisel-only pry-open action that reveals the geode interior and yields persistent randomized halves, crystals, specimens and fragments. The halves open along the clear front/rear axis of the table, and the small-geode jaws release during opening.
- A separate two-block finishing station, with replaceable abrasive pads, animated pressure arm, 10-litre water reservoir, manual tap and a rotary platter with manual or native mechanical drive. The station supports three sequential wet grinding passes, final polishing, persistent specimen progress, material-dependent pad wear and dynamic color-coded feedback.
- Direct luxury-trader purchases of fully polished halves and three craftable exhibition pedestal styles with 14 wood variants, 16 placement directions and seven adjustable cradle angles.

## Building the worktable in Survival

Craft three components and assemble them in the world:

1. **Wooden base:** eight boards of the same wood type around four nails and strips in a 3x3 grid. Place it in the world; its front follows your viewing direction.
2. **Brass turntable:** one brass plate, one wooden axle and four brass nails and strips, vertically in a 1x3 grid. Right-click the wooden base with the component to install it.
3. **Brass clamp assembly:** two brass ingots, two pieces of normal leather and four brass nails and strips in a 3x2 grid. Arrange the top row as ingot / two leather / ingot, and the bottom row as one nail-and-strip item / two / one. Right-click the mounted turntable to finish the worktable.

The four-way orientation and wood variant are preserved during assembly. Breaking the intermediate table returns its base and turntable separately; breaking the completed table returns the entire worktable. Replacing the complete table allows a new orientation.

The completed table is ready for geodes: insert a small or large closed geode, strike with hammer and offhand chisel, then put the hammer away and pry open the scored geode with the right-hand chisel. Collect the results with an empty hand.

## Building and operating the finishing station

The finishing station is separate from the splitting worktable, so both can remain installed in the same workshop.

1. Place a wooden worktable base and install a brass turntable. Place another base of the same wood and orientation immediately to its right, with both blocks clear above.
2. Craft a finishing assembly using four wooden boards, one brass ingot, one leather, two wooden axles, four brass nails and strips, one wooden bucket and one straight copper chute. Install it by right-clicking the mounted turntable. The native multiblock station occupies two adjacent blocks and their upper space.
3. Craft sandpaper from sand (coarse), crushed quartz (medium) or powdered flint (fine), one parchment and 0.5 litres of hot pitch glue in a bucket, fired bowl or jug. Each recipe produces four sheets. Arrange four sheets of the same grade in a 2x2 grid to produce one grinding pad. Unused pads stack up to eight. Craft a polishing pad from one iron-oxide powder and one piece of normal leather in a vertical grid. Quartz-family mineral fragments can also be crushed into crushed quartz.
4. Right-click the platter with a grinding pad and then with a small or large geode half. Right-click the swivel arm with an empty hand to swing it into place and lower its leather-padded pressure head. Right-click again to release; remove the geode before removing the pad.
5. Right-click the reservoir with a water-filled liquid container. Fresh water, salt water and hot water are treated equally and can be mixed; capacity is 10 litres. Right-click the tap with an empty hand to open or close it. Water consumption is 0.025 litres per second (1.5 litres per minute) while the tap is open in a loaded station, even if the platter is stationary. The water level, tap position and discharge are visible.
6. With no mechanical rotation, hold the right mouse button on the front crank with an empty hand. The crank and platter accelerate smoothly, with 2:1 gearing, and coast briefly on release. Alternatively, connect the rear axle to a powered native mechanical network as described below. The clamped specimen stays stationary while the abrasive turns underneath. The drive can turn without water, but processing and wet-abrasion effects require a usable matching pad, clamped specimen and flowing water. Interlocks prevent mounting, unclamping or removing components while the drive is moving.
7. Process each half in order: coarse sand, medium quartz, fine flint, then leather polishing. Larger, solid and harder specimens take longer. Each completed pass unlocks the next; interrupted work resumes at its saved progress, even after removing, placing or reinserting the half. The same specimen block IDs are retained.
8. The abrasive wears only during productive wet contact; harder host rocks consume more pad life. Remove the half before changing the pad. Partly used pads preserve their remaining durability and cannot be merged; fresh pads still stack to eight. Completely exhausted pads stay mounted until removed, then disintegrate with a tearing sound rather than becoming waste items. Breaking the table does not drop exhausted pads.
9. Coarse pads produce larger rock-colored particles, medium pads smaller particles, fine pads predominantly fine wet spray, and polishing produces fine slurry without rock chips. Native positional sound layers reproduce the wooden crank, water and abrasive contact; the blend varies with grit and speed and fades as the drive stops. The tooltip shows remaining pad condition and current pass progress on a smooth red-yellow-green scale (0%, 50%, 100%). A completed pass remains visibly at 100% while its pad is mounted.

The station and its mounting recipe, all four pad grades, clamp motion for both specimen sizes, water handling, crank animation, particles and sounds have been tested in-game. Water and mounted components persist with the station; a held crank interaction does not resume automatically after reloading. The author also confirmed the sequential grinding and polishing passes, retained specimen progress, pad wear and exhausted-pad removal, and the colored tooltip in-game. The existing static preview blocks are development aids, not functional stations.

### Mechanical power

The rear connector, centered on the right-hand base block at half-block height, matches the cross-section of a vanilla wooden axle. Connect a wooden axle, angled gear, transmission (with a clutch for switching), or creative motor to that rear face. The station is a native mechanical consumer with resistance 0.1, the same base resistance as the vanilla quern. It needs sufficient torque to turn, and its platter and processing rate follow the actual geared speed of the network. The front hand crank stays stationary and cannot be used while mechanical power is turning the input; hand operation becomes available again when it stops.

Stop or disengage the drive before mounting or removing a pad or specimen, or releasing the pressure arm. Grinding still requires a clamped specimen, the appropriate usable pad and flowing water. The manual tap and its existing consumption rate are unchanged. Mechanical operation does not require another crafted component; previously placed finishing stations upgrade their matching native drive-side proxy when loaded, preserving the station and its contents.

### Visible surface finish

Each geode half now has five visible surface states:

- **Untreated:** a freshly fractured surface with small three-dimensional rock and mineral tips, visible immediately after opening.
- **Coarse-ground:** fewer, smaller tips and distinct but translucent coarse grinding marks.
- **Medium-ground:** progressively smoother relief with finer grinding marks.
- **Fine-ground:** only a few tiny remaining surface tips and faint marks.
- **Polished:** a smooth, reflective cut surface, with occasional brief stationary glints on placed specimens.

All four size/interior combinations retain their natural material colors and geometry. Hollow specimens are worked only along their cut rim; solid specimens are worked across the entire cut face. Natural crystals inside hollow halves are unaffected. The cut-face meshes follow each specimen's saved stage in the inventory, in hand, when placed, on compatible displays and in the finishing station. Glints occur only on polished surfaces with sufficient surrounding light, including carried torches or lanterns, and do not emit actual world light.

The manual and mechanical processing workflows are now implemented and tested in-game.

With Toolsmith installed, its standard sandpaper replaces the duplicate coarse-sheet recipe and can be used to craft coarse pads. Geode Craft's quartz and flint sheets remain craftable and all three Geode Craft sheets can be converted to Toolsmith paper. This optional compatibility was verified using an isolated recipe fixture; real-mod gameplay validation remains pending.

## Trading polished specimens

Luxury traders now buy fully polished Geode Craft halves directly, without wrapping. They recognize all supported host rocks; the value depends on size, mineral and whether the specimen is solid or hollow.

| Mineral | Small solid | Small hollow | Large solid | Large hollow |
| --- | ---: | ---: | ---: | ---: |
| Quartz | 5 | 6 | 16 | 18 |
| Smoky quartz | 6 | 7 | 18 | 20 |
| Rose quartz | 6 | 7 | 18 | 20 |
| Amethyst | 7 | 8 | 21 | 23 |
| Olivine | 8 | 9 | 22 | 24 |

Prices are in rusty gears. Each trader selects from the normal randomized demand list; existing funds, stock and refresh rules still apply. The original packed-geode trade is unchanged, and unfinished specimens do not qualify for these offers.

## Exhibition pedestals

Three designs are available in 14 wood variants: a fluted **column pedestal**, a four-legged **exhibition stand**, and a paneled **museum plinth**. Each uses the same leather-padded brass cradle and accepts a small or large Geode Craft half, solid or hollow, at any finishing stage.

All three recipes use the same materials: one debarked log, four boards of the matching wood, four brass nails and strips, one brass ingot and one piece of normal leather. The top row is always nails and strips (4), ingot (1), leather (1). The remaining two rows distinguish the wooden structures:

| Design | Middle row | Bottom row |
| --- | --- | --- |
| Column pedestal | empty / log / empty | board / 2 boards / board |
| Exhibition stand | board / log / board | board / empty / board |
| Museum plinth | empty / 4 boards / empty | empty / log / empty |

Both aged and very aged debarked logs and boards are supported; decayed variants without matching boards are excluded. All 42 recipes are available in the survival handbook.

- Place the pedestal facing your viewing direction in 22.5-degree steps (16 horizontal orientations), with room above for a large specimen.
- Right-click with a geode half to mount it; right-click with an empty hand to retrieve the exact specimen, including its finishing state.
- Right-click with the vanilla wrench in the main hand to cycle through seven cradle inclinations (0, 15, 30, 45, 60, 75 and 90 degrees). New and older pedestals default to 45 degrees. The selected angle persists in the placed block across reloads. The brass arms and the mounted specimen move together around the hinge; polished glints follow the displayed surface.
- Dismantling a loaded pedestal in Survival returns the pedestal and its specimen separately. Placing the recovered pedestal starts again at 45 degrees.

The author confirmed the recipes, placement, inclination, both geode sizes and loaded-pedestal recovery in-game. Ordinary furniture remains part of the original mod's workflow.

## Original geode products

An intact, untreated, large **hollow** Geode Craft half can be exchanged for the corresponding original open geode. Once any grinding or polishing work has begun, conversion is blocked to protect the specimen's progress. Hold the half and sneak-right-click an empty, fully assembled worktable. The conversion consumes exactly one half and preserves its rock and mineral type. The original open geode is a 10-litre liquid container and can be used in the original table, chair and display recipes, even with original processing disabled. Small and solid halves cannot be converted.

With the original open geode selected, open the survival handbook to see its matching furniture recipes. Display recipes cycle through compatible woods, and furniture pages include rotating rock-variant previews with matching ingredients and outputs. All original geode detail pages are available without filling the search list with duplicate furniture entries.

## Creative inventory

Two dedicated tabs are added alongside the existing creative categories: **Geodes and Gemstones** (either supported base mod) and **Geode Craft**. They include all collectible families and material variants, with a single canonical orientation for directional blocks. New collectible block and item definitions in these domains are added automatically; the internal mechanical multiblock proxies are deliberately excluded. Previously hidden processing states remain hidden from the survival handbook.

## Source layout

The C# source in `geodecraft/src/` is organized by responsibility, following the [Vanilla Survival](https://github.com/anegostudios/vssurvivalmod) and [Vanilla Essentials](https://github.com/anegostudios/vsessentialsmod) source layout:

- `GeodeCraftCore.cs`: mod entry point, class registration and compatibility initialization.
- `Block/`: worktable assembly blocks, worked geodes and geode halves.
- `BlockEntity/`: persistent worktable and geode state, including partial classes for finishing-station clamping, water, manual and mechanical drive, rendering and audio.
- `Item/`: loose mineral finds and abrasive-pad durability.
- `Config/`: versioned server configuration.
- `Gui/`: client-side handbook recipe presentation.
- `Systems/Animation/`: player strike and pry animations.
- `Systems/GeodeWorking/`: processing state, damage, interior, crack geometry, opening layout and yield calculations, display-cradle motion and wrench interaction.
- `Systems/Compatibility/`: original processing, handbook, world-generation and optional Toolsmith abrasive compatibility.
- `Systems/Finishing/`: two-block station layout, pressure-arm and drive motion, native mechanical consumer, specimen progress, pad wear, tooltip colors, stage-specific meshes, three-dimensional cut-face roughness and illumination-dependent glints.
- `Systems/Trading/`: polished-specimen demand, prices and native tradable-stack matching.
- `Systems/GeodeCreativeInventory.cs`: creative inventory categorization.

Namespaces, registered class names, asset codes and save data are unchanged by this layout.

## Model editing

The models are under geodecraft/assets/geodecraft/shapes/:

- block/geodeworktablebase.json: wooden base.
- block/geodeworktablemounted.json: base with brass turntable.
- block/geodeworktableassembled.json: complete survival worktable.
- item/geodeworktableturntable.json and item/geodeworktableclamps.json: inventory models for the two components.
- block/geodeworktable.json: original prototype, retained for existing saves.

Keep common geometry and texture keys consistent across the relevant model files. The code depends on the named turntable, jaw-left and jaw-right elements; the guide rails and jaws must remain children of the turntable, and each leather pad must remain a child of its jaw. The platter pivot is (8, 13, 8), the geode support height is 14.05 model units, small jaws move inward by 4 units and large jaws lift by 2.5 units. Changes to these functional dimensions require corresponding code and collision-box adjustments. Cosmetic changes are safe when these constraints are preserved.

The finishing station uses `block/geodefinishingtable.json`, with three static `geodefinishingpreview-*.json` shapes for development previews and separate mounted-pad, small-insert and reservoir-water shapes. The rotary platter and its pad carrier must remain under `turntable` (pivot 8, 13, 8). The abrasive surface is at 15.9 model units; the crank rotates around (24, 8, 16.1), and the swivel arm around (18.8, 24.6, 8). Keep the `crank`, `crank-shaft`, `drive-rear-axle-*`, `swivel-arm`, `pressure-*` and `water-tap-lever` names and hierarchy synchronized with their renderers. The rear axle pivot is (24, 8, 0), with a 4-by-2 and 2-by-4 model-unit cross-section matching the native wooden axle. The front crank and rear shaft have separate animated meshes; the mechanical connector remains in the drive-side base cell. Position or size changes may also require interaction hitbox adjustments.

The exhibition pedestals use `block/geodedisplaystand-column.json`, `block/geodedisplaystand-table.json` and `block/geodedisplaystand-plinth.json`, with shared `block/geodedisplaystand-cradle-small.json` and `block/geodedisplaystand-cradle-large.json` holder models. The wooden top is at 10.55 model units. Elements named `mount-*` and `hinge-*` remain fixed; all other cradle elements follow the hinge rotation. The reference pose is 45 degrees. The small pivot is (8, 13.3, 7.8), and the large pivot is (8, 16.4, 6.7). Maintain these pivots, specimen alignment and the angle-specific bounds in `GeodeDisplayMotion` when editing the cradle geometry.

## Configuration

On the first server or single-player world start, Geode Craft creates `ModConfig/GeodeCraft.json` in the active Vintage Story data directory:

```json
{
  "ConfigVersion": 1,
  "EnableOriginalProcessing": false
}
```

- `false` (default): disables the original small-geode scoring and opening grid recipes, the large-geode crystal extraction grid recipes, and direct splitting of large geodes with a chisel in the world. Large geodes can still be collected intact using a pickaxe, shovel, or hammer and chisel. Use the Geode Craft worktable to open them.
- `true`: restores the original processing routes alongside the Geode Craft worktable.

Packing, trading, and unrelated crafting recipes remain available in either mode. Previously cracked small geodes can be inserted into the worktable and continued from half of their required strike progress. The server owns the configuration; restart the game or dedicated server after changing it. The schema is versioned independently of the mod version.

## Compatibility

Geode Craft currently targets Vintage Story **1.22.8**. It is an add-on for either the original [Geodes and Gemstones](https://mods.vintagestory.at/geodesandgemstones) mod or its community fork. Install one of these base mods, not both. The add-on includes compatibility fixes for the original 1.2.1 release, including trader patches and all 60 world-generation rules (20 for large geodes). Spawn rates are unchanged; the community fork already uses the modern world-generation layout. Geodes generate in newly explored chunks, not retroactively in existing terrain. Both base mods also receive the missing rotten display-stand wood texture correction. Neither base mod archive is modified.

## Roadmap

The manual splitting, manual and mechanically driven grinding and polishing workflow, five visible surface states, polished-specimen trade and the three dedicated exhibition pedestals are complete. A later model milestone will introduce more naturally shaped geodes, diverse three-dimensional interior crystals and additional visual variants, preserving existing specimen, finish and trade data. Ordinary furniture remains covered by the original mod. Optional automatic water supply, survival balancing, further mineral uses and optional mod integrations remain planned.

**Development status:** Geode Craft 0.1.0 is a work in progress. The current worktable, strike mechanics, visual effects and sound effects have been tested in-game. The author has tested geode opening and the corrected mineral textures in-game. Isolated server tests also verified the randomized output and persistence after reload with both supported base mods. The author also confirmed the three survival assembly stages, placement orientation, completed-table recovery, constrained opening direction and smooth small-jaw release in-game. Both settings of the original-processing switch and restored geode generation with the original base mod have also been confirmed in-game. The author verified the original half conversion, liquid storage, furniture crafting with andesite, granite, limestone, bauxite and sandstone, handbook previews, the creative tabs, upright mineral-find icons and the repaired rotten display-stand texture. Isolated registry checks covered 120 convertible half types, 1,920 original furniture recipes, 2,787 base-mod creative entries and 794 Geode Craft creative entries per supported base mod.

The finishing-station prototype has also passed manual client tests; isolated 1.22.8 server checks covered 56 wood/orientation variants, native assembly and recovery in four directions, pad and specimen persistence, clamp interlocks, three water types, capacity, flow, crank motion and wet-abrasion conditions. The author verified the final audiovisual behavior, all four finishing stages, saved progress, wear and pad disposal, and the colored tooltip in-game. Native server probes covered all 480 specimen variants, the four sequential passes, wet-contact accounting, placed-half persistence, wear and replacement for all four grades. The color endpoints and interpolated values were checked against the compiled code. The author also confirmed the five visible surface stages, balanced relief distribution, translucent grinding marks, polished shine, fresh fracture relief during opening, and stationary glints in daylight and with carried lights in darkness. Build and geometry tests passed, including 25 shape-stage checks, 2,160 texture-size checks against both supported base mods, and 5,000 sampled glint positions; the client log showed no finishing-overlay size warnings. The untreated conversion route is protected against loss of processing progress. Multiplayer, survival balancing, and the actual Toolsmith integration remain to be tested.

The author also confirmed the luxury-trader purchases of polished specimens and the three exhibition pedestals, including the 22.5-degree placement increments, seven wrench-adjusted inclinations, crafting recipes and survival recovery of the pedestal and geode. Native trade tests covered all 480 specimen variants in each supported base mod. The final isolated pedestal probe passed 12,689 checks on 1.22.8, including 672 block variants, 42 registered recipes and their native crafting outputs, angular positioning, preservation of mounted specimens and saved inclination, and matching mesh/glint transforms. The test server startup reported no recipe resolution errors.

The rear mechanical drive was verified in an isolated Vintage Story 1.22.8 server using Geodes and Gemstones: 370 checks passed, covering 16 native power circuits (direct creative motor, wooden axle, angled gears, and transmission with clutch in all four station orientations), actual network resistance, wet-only progress and pad wear, water consumption, disconnection and multiblock removal. The author confirmed the mechanical and manual drive handover, stationary crank during powered operation, speed and torque behavior, and the placement, clamping, grinding and removal interlocks in-game.

[Vintage Story ModDB](https://mods.vintagestory.at/geodecraft)

Developed by Mandikor with AI assistance and hands-on gameplay testing.
