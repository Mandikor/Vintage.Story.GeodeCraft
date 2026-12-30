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

## Building the worktable in Survival

Craft three components and assemble them in the world:

1. **Wooden base:** eight boards of the same wood type around four nails and strips in a 3x3 grid. Place it in the world; its front follows your viewing direction.
2. **Brass turntable:** one brass plate, one wooden axle and four brass nails and strips, vertically in a 1x3 grid. Right-click the wooden base with the component to install it.
3. **Brass clamp assembly:** two brass ingots, two pieces of normal leather and four brass nails and strips in a 3x2 grid. Arrange the top row as ingot / two leather / ingot, and the bottom row as one nail-and-strip item / two / one. Right-click the mounted turntable to finish the worktable.

The four-way orientation and wood variant are preserved during assembly. Breaking the intermediate table returns its base and turntable separately; breaking the completed table returns the entire worktable. Replacing the complete table allows a new orientation.

The completed table is ready for geodes: insert a small or large closed geode, strike with hammer and offhand chisel, then put the hammer away and pry open the scored geode with the right-hand chisel. Collect the results with an empty hand.

## Original geode products

An intact, large **hollow** Geode Craft half can be exchanged for the corresponding original open geode. Hold the half and sneak-right-click an empty, fully assembled worktable. The conversion consumes exactly one half and preserves its rock and mineral type. The original open geode is a 10-litre liquid container and can be used in the original table, chair and display recipes, even with original processing disabled. Small and solid halves cannot be converted.

With the original open geode selected, open the survival handbook to see its matching furniture recipes. Display recipes cycle through compatible woods, and furniture pages include rotating rock-variant previews with matching ingredients and outputs. All original geode detail pages are available without filling the search list with duplicate furniture entries.

## Creative inventory

Two dedicated tabs are added alongside the existing creative categories: **Geodes and Gemstones** (either supported base mod) and **Geode Craft**. They include all collectible families and material variants, with a single canonical orientation for directional blocks. New block and item definitions in these domains are added automatically. Previously hidden processing states remain hidden from the survival handbook.

## Source layout

The C# source in `geodecraft/src/` is organized by responsibility, following the [Vanilla Survival](https://github.com/anegostudios/vssurvivalmod) and [Vanilla Essentials](https://github.com/anegostudios/vsessentialsmod) source layout:

- `GeodeCraftCore.cs`: mod entry point, class registration and compatibility initialization.
- `Block/`: worktable assembly blocks, worked geodes and geode halves.
- `BlockEntity/`: persistent worktable and geode state; the worktable's pry and rotation partial classes stay together here.
- `Item/`: loose mineral finds.
- `Config/`: versioned server configuration.
- `Gui/`: client-side handbook recipe presentation.
- `Systems/Animation/`: player strike and pry animations.
- `Systems/GeodeWorking/`: processing state, damage, interior, crack geometry, opening layout and yield calculations.
- `Systems/Compatibility/`: original processing, handbook and world-generation compatibility.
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

The newly implemented splitting process opens fully scored geodes to reveal halves, crystal specimens and fragments. Further plans include cleaning, grinding and polishing, an upgradeable workstation, and optional integration with other mineral-related mods.

**Development status:** Geode Craft 0.1.0 is a work in progress. The current worktable, strike mechanics, visual effects and sound effects have been tested in-game. The author has tested geode opening and the corrected mineral textures in-game. Isolated server tests also verified the randomized output and persistence after reload with both supported base mods. The author also confirmed the three survival assembly stages, placement orientation, completed-table recovery, constrained opening direction and smooth small-jaw release in-game. Both settings of the original-processing switch and restored geode generation with the original base mod have also been confirmed in-game. The author verified the original half conversion, liquid storage, furniture crafting with andesite, granite, limestone, bauxite and sandstone, handbook previews, the creative tabs, upright mineral-find icons and the repaired rotten display-stand texture. Isolated registry checks covered 120 convertible half types, 1,920 original furniture recipes, 2,787 base-mod creative entries and 794 Geode Craft creative entries per supported base mod.

See [TODO.md](TODO.md) and [CHANGELOG.md](CHANGELOG.md) for the development progress.

[Vintage Story ModDB](https://mods.vintagestory.at/geodecraft)

Developed by Mandikor with AI assistance and hands-on gameplay testing.
