# Crop Farm (`CropFarmSchematicCreator`)

`CropFarmSchematicCreator` generates a stackable, automatic 4-crop farm (`Beetroots`, `Potatoes`, `Carrots`, and `Wheat` / `Bread`) with two front seed barrels (`beetroot_seeds`, `wheat_seeds`), impulseSV seed filters, overflow composting from full seed barrels and full crop chests into a `bone_meal` chest, and item frames across all barrels and chests.

## Usage Example

```csharp
using SchematicBuilderMC.Enums;
using SchematicBuilderMC.IO;
using SchematicBuilderMC.Schematics.Farms;

var cropFarm = new CropFarmSchematicCreator
{
    StackCount = 3, // default: 3 stacks (23x29x22 blocks)
    Facing = Direction.North,
    InitialCropAge = 7 // optional: start with mature crops (beetroots clamp to max age 3)
}.Build();

SchematicFile.Write(cropFarm, "crop_farm.schem", SchematicFormat.SpongeV2);
```

## Farmer Prerequisites for Maximum Effectiveness

For the farmers inside the generated schematic to harvest, replant, share crops, and run at peak throughput in Minecraft Java Edition, ensure the following conditions are satisfied:

### 1. Paste With Entities Included
- When pasting with WorldEdit / FAWE, always include entities (`//paste -e`).
- Without `-e`, all `farmer` villagers, central `nitwit` hungry villagers, under-farmland `hopper_minecart` collectors, and front chest/barrel `item_frame`s are omitted.

### 2. Enable `mobGriefing`
- Set `/gamerule mobGriefing true` (the single most common reason villager crop farms stay idle).
- Villagers cannot harvest mature crops, replant seeds, pick up dropped produce, or throw food to hungry villagers when `mobGriefing` is `false`.

### 3. Correct Villager Professions, Levels, and Inventories
- **Central Handover Villagers (`minecraft:nitwit`)**: Must remain `nitwit`s with **empty** 8-slot inventories so carrot and potato farmers always perceive them as needing food and continue throwing harvested crops toward the handover windows. Do not drop food near them or place breedable villagers/beds directly beside the central spine.
- **Beetroot & Wheat Farmers (`HopperMinecart` modes, default)**:
  - Each farmer must be `minecraft:farmer` (`level: 2` so the profession stays locked) with **all 8 inventory slots filled with `64` matching seeds** (`minecraft:beetroot_seeds` or `minecraft:wheat_seeds`).
  - Keeping all 8 slots full of seeds lets farmers replant continuously while preventing them from picking up harvested `wheat`/`beetroot` or crafting wheat into bread, leaving the raw crops on the farmland for the `HopperMinecart`s below.
- **Carrot & Potato Farmers (`HungryVillager` mode)**:
  - Start with **empty** 8-slot inventories so they pick up and replant harvested carrots/potatoes and share surplus stacks once their internal willingness threshold is met (farmers begin throwing surplus after accumulating at least `12` carrots or potatoes, so the very first harvest cycle warms up the farmer's inventory before chest output starts).
  - Pre-setting `InitialCropAge = 7` eliminates initial crop growth waiting time so carrot and potato farmers reach sharing threshold on the first work cycle.

### 4. Active Daytime Schedule & Unobstructed Workstations
- Farmers primarily harvest, replant, and work at their `Composter` during villager daytime **work hours** (`02000–09000` ticks) and share food mostly during daytime active ticks. Keeping chunks loaded during daytime (or keeping `doDaylightCycle true`) ensures steady output.
- Each 9×9 plot provides a single `Composter` directly above its center water source (`Glowstone` overhead maintains light `>= 9` so crops grow and farmers work continuously).
- Do not place unclaimed composters, bells, or accessible villagers right outside the farm walls, as nearby targets can distract farmer pathfinding away from their plots or handover windows.
- **Keep villagers enclosed**: Do not break the perimeter enclosure walls, soil-level border blocks, or the open/closed `BambooTrapdoor` handover pairs (`< 1.95` blocks clearance prevents farmers and nitwits from stepping onto the collection hoppers while preserving throwing line-of-sight).

### 5. Loaded Simulation Chunks & Lightning Safety
- Crop growth (`randomTickSpeed`), villager AI, and `HopperMinecart` movement only tick within active **player simulation distance** (or an active chunk loader).
- Keep `IncludeLightningRod = true` (default) so the centered spire above the roof diverts lightning strikes away from all villagers and prevents them from converting into witches.
- Do not modify the `41` seeds + `4` named `"Filter"` sticks inside the basement filter hoppers (`u = 3` and `u = 4`), and ensure redstone components in the `y = 0..7` sorting basement remain intact.
