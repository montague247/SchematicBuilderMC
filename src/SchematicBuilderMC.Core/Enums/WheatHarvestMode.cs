namespace SchematicBuilderMC.Enums;

/// <summary>
/// Harvesting mode used for the wheat quadrant in <see cref="Schematics.Farms.CropFarmSchematicCreator"/>.
/// </summary>
public enum WheatHarvestMode
{
    /// <summary>
    /// Uses the hungry villager mechanic for the wheat quadrant too; the farmer crafts harvested wheat into
    /// <c>minecraft:bread</c> and throws bread toward the hungry villager for collection.
    /// </summary>
    HungryVillagerBread,

    /// <summary>
    /// Uses a <c>minecraft:hopper_minecart</c> rail grid beneath the wheat farmland and fills the wheat farmer's
    /// inventory with <c>minecraft:wheat_seeds</c> so raw <c>minecraft:wheat</c> is collected instead of bread.
    /// </summary>
    HopperMinecartWheat
}
