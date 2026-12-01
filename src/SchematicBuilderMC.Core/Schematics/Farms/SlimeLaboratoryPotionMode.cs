namespace SchematicBuilderMC.Schematics.Farms;

/// <summary>
/// Controls how the Splash Potion of Oozing dispenser in <see cref="SlimeLaboratorySchematicCreator"/> is supplied.
/// </summary>
public enum SlimeLaboratoryPotionMode
{
    /// <summary>
    /// Leaves the dispenser empty without connecting a potion brewer.
    /// </summary>
    Empty,

    /// <summary>
    /// Pre-fills all 9 dispenser slots with Splash Potions of Oozing.
    /// </summary>
    Filled,

    /// <summary>
    /// Connects a <see cref="Contraptions.PotionBrewerSchematicCreator"/> configured for Splash Potions of Oozing
    /// via hoppers feeding into the dispenser.
    /// </summary>
    PotionBrewer
}
