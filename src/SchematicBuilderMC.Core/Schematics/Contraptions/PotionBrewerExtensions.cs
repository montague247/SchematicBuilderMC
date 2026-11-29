using SchematicBuilderMC.Builder;

namespace SchematicBuilderMC.Schematics.Contraptions;

/// <summary>
/// Fluent <see cref="SchematicBuilder"/> extensions for placing <see cref="PotionBrewerSchematicCreator"/> contraptions.
/// </summary>
public static class PotionBrewerExtensions
{
    /// <summary>
    /// Places a <see cref="PotionBrewerSchematicCreator"/> into the schematic starting at (startX, startY, startZ).
    /// </summary>
    public static SchematicBuilder Create(this SchematicBuilder builder, PotionBrewerSchematicCreator potionBrewer, int startX = 0, int startY = 0, int startZ = 0)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(potionBrewer);
        return potionBrewer.Place(builder, startX, startY, startZ);
    }
}
