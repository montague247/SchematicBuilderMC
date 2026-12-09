namespace SchematicBuilderMC.Enums;

/// <summary>
/// Harvesting mode used for the beetroot quadrant in <see cref="Schematics.Farms.CropFarmSchematicCreator"/>.
/// </summary>
public enum BeetrootHarvestMode
{
    /// <summary>
    /// Uses the hungry villager mechanic for the beetroot quadrant; the farmer harvests beetroots and shares
    /// excess <c>minecraft:beetroot</c> toward the hungry villager, though separate <c>minecraft:beetroot_seeds</c>
    /// drops can fill farmer inventory slots over time.
    /// </summary>
    HungryVillagerBeetroot,

    /// <summary>
    /// Uses a <c>minecraft:hopper_minecart</c> rail grid beneath the beetroot farmland and fills the beetroot
    /// farmer's inventory with <c>minecraft:beetroot_seeds</c> so harvested beetroots are reliably collected
    /// without seed-slot lockup.
    /// </summary>
    HopperMinecartBeetroot
}
