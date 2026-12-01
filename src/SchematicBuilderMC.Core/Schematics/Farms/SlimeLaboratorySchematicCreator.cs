using Charon;
using fNbt;
using SchematicBuilderMC.Builder;
using SchematicBuilderMC.Enums;
using SchematicBuilderMC.Extensions;
using SchematicBuilderMC.Models;
using SchematicBuilderMC.Registries;
using SchematicBuilderMC.Schematics.Contraptions;

namespace SchematicBuilderMC.Schematics.Farms;

/// <summary>
/// Builds a silverfish-and-oozing slime laboratory farm with either a TNT duper or magma killing floor
/// and configurable Splash Potion of Oozing supply for the chamber dispenser.
/// </summary>
public sealed class SlimeLaboratorySchematicCreator : SchematicCreator
{
    private const int Radius = 7;
    private const int BaseWidth = 2;
    private const int Width = (BaseWidth + Radius) * 2 + 1;
    private const int Length = Width;
    private const int CenterX = BaseWidth + Radius;
    private const int CenterZ = CenterX;
    private const int DispenserSlotCount = 9;
    private const int PotionBrewerStartX = 1;
    private const int PotionBrewerOutputHopperX = PotionBrewerStartX + 5;

    private static readonly (int Dx, int Dz)[] ChamberWallOffsets = [(1, 0), (-1, 0), (0, -1), (0, 1)];

    /// <summary>
    /// Killing mechanism used for spawned slimes (default <see cref="SlimeLaboratoryType.Tnt"/>).
    /// </summary>
    public SlimeLaboratoryType LaboratoryType { get; set; } = SlimeLaboratoryType.Tnt;

    /// <summary>
    /// Height of the glass slime-spawning cylinder in blocks (default <c>16</c>, minimum <c>4</c>).
    /// </summary>
    public int CylinderHeight { get; set; } = 16;

    /// <summary>
    /// Controls whether the killing-chamber dispenser starts empty, pre-filled with Splash Potions of Oozing,
    /// or connected to an automatic <see cref="PotionBrewerSchematicCreator"/> (default <see cref="SlimeLaboratoryPotionMode.Empty"/>).
    /// </summary>
    public SlimeLaboratoryPotionMode PotionMode { get; set; } = SlimeLaboratoryPotionMode.PotionBrewer;

    /// <summary>
    /// Configures <see cref="PotionMode"/> and returns this creator instance.
    /// </summary>
    public SlimeLaboratorySchematicCreator WithPotionMode(SlimeLaboratoryPotionMode potionMode)
    {
        PotionMode = potionMode;
        return this;
    }

    public override SchematicBuilder Create()
    {
        ValidateConfiguration();

        int height = CylinderHeight + 9;
        int topLayerY = CylinderHeight + 1;
        int chamberBottomY = topLayerY + 1;
        int chamberTopY = chamberBottomY + 2;

        var builder = SchematicBuilder.Create(Width, height, Length, Rotation)
            .WithOffset(0, 0, 0)
            .WithName($"Slime Laboratory with {LaboratoryType.Value()}")
            .WithAuthor("Dirk Helbig")
            .WithDescription("A slime laboratory schematic to produce slimes");

        PlaceBaseAndCylinder(builder, topLayerY);
        PlaceKillingChamber(builder, topLayerY, chamberBottomY, chamberTopY);
        PlaceDispenserAndPotionSupply(builder, chamberBottomY);

        if (LaboratoryType == SlimeLaboratoryType.Tnt)
        {
            PlaceTntMechanism(builder, chamberTopY);
        }

        // Center hopper must be set after any magma floor circle so collection remains unobstructed.
        builder.SetBlock(CenterX, 0, CenterZ, Minecraft.Blocks.Hopper.FacingDown());

        return builder;
    }

    private void PlaceBaseAndCylinder(SchematicBuilder builder, int topLayerY)
    {
        builder.SetCircle(CenterX, 0, CenterZ, BaseWidth + Radius, Minecraft.Blocks.QuartzBlock);

        var gradient = new BlockGradient(
            [Minecraft.Blocks.LimeStainedGlass, Minecraft.Blocks.GreenStainedGlass],
            GradientTransition.Fuzzy,
            [35],
            true,
            42);

        builder.SetCylinder(CenterX, 1, CenterZ, Radius, CylinderHeight, gradient, filled: false);
        builder.SetCylinderWater(CenterX, 1, CenterZ, Radius);
        builder.SetCylinderBase(CenterX, 1, CenterZ, Radius, 2, 2, Minecraft.Blocks.DeepslateBricks);
        builder.SetCylinderTop(CenterX, 1 + CylinderHeight - 2, CenterZ, Radius, 2, 2, Minecraft.Blocks.DeepslateBricks);

        if (LaboratoryType == SlimeLaboratoryType.Magma)
        {
            builder.SetCircle(CenterX, 0, CenterZ, Radius, Minecraft.Blocks.MagmaBlock);
        }

        builder.SetCircle(CenterX, topLayerY, CenterZ, BaseWidth + Radius, Minecraft.Blocks.QuartzBlock);
    }

    private static void PlaceKillingChamber(SchematicBuilder builder, int topLayerY, int chamberBottomY, int chamberTopY)
    {
        builder.Fill(CenterX, topLayerY, CenterZ, CenterX, chamberTopY, CenterZ, Minecraft.Blocks.Cobweb);

        foreach (var (dx, dz) in ChamberWallOffsets)
        {
            builder.Fill(
                CenterX + dx,
                chamberBottomY,
                CenterZ + dz,
                CenterX + dx,
                chamberTopY,
                CenterZ + dz,
                Minecraft.Blocks.Glass);
        }
    }

    private void PlaceDispenserAndPotionSupply(SchematicBuilder builder, int chamberBottomY)
    {
        int dispenserZ = CenterZ + 1;
        builder.SetBlock(CenterX, chamberBottomY, dispenserZ, Minecraft.Blocks.Dispenser.FacingNorth());

        switch (PotionMode)
        {
            case SlimeLaboratoryPotionMode.Empty:
                break;

            case SlimeLaboratoryPotionMode.Filled:
                ItemStack[] potions = CreateSplashPotionOfOozing().ToItemStacks(DispenserSlotCount, count: 1);
                builder.SetContainer(Minecraft.Blocks.Dispenser, Minecraft.BlockEntities.Dispenser, CenterX, chamberBottomY, dispenserZ, potions);
                break;

            case SlimeLaboratoryPotionMode.PotionBrewer:
                var potionBrewer = new PotionBrewerSchematicCreator
                {
                    Facing = Direction.East,
                    Recipe = "oozing",
                    PotionItemId = Minecraft.Items.SplashPotion
                };
                builder.Create(potionBrewer, PotionBrewerStartX, chamberBottomY, dispenserZ);

                BlockState eastHopper = Minecraft.Blocks.Hopper.WithProperty("enabled", "true").FacingEast();
                for (int x = PotionBrewerOutputHopperX + 1; x < CenterX; x++)
                {
                    builder.SetBlock(x, chamberBottomY, dispenserZ, eastHopper);
                    builder.SetContainer(Minecraft.Blocks.Hopper, Minecraft.BlockEntities.Hopper, x, chamberBottomY, dispenserZ);
                }
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(PotionMode), PotionMode, null);
        }
    }

    private static void PlaceTntMechanism(SchematicBuilder builder, int chamberTopY)
    {
        int tntDropX = CenterX + 1;
        int tntDropZ = CenterZ;

        builder.SetBlock(tntDropX, chamberTopY, tntDropZ, Minecraft.Blocks.Air);
        builder.SetBlock(tntDropX, chamberTopY, tntDropZ + 1, Minecraft.Blocks.DioriteWall);
        builder.SetBlock(tntDropX, chamberTopY, tntDropZ - 1, Minecraft.Blocks.DioriteWall);
        builder.SetBlock(tntDropX + 1, chamberTopY, tntDropZ, Minecraft.Blocks.DioriteWall);

        builder.CreateAtDropPosition(
            new TntDuperSchematicCreator { IncludeTriggerButton = true },
            tntDropX,
            chamberTopY + 1,
            tntDropZ);
    }

    private void ValidateConfiguration()
    {
        if (!Enum.IsDefined(LaboratoryType))
        {
            throw new ArgumentOutOfRangeException(nameof(LaboratoryType), LaboratoryType, "Unsupported slime laboratory type.");
        }

        if (!Enum.IsDefined(PotionMode))
        {
            throw new ArgumentOutOfRangeException(nameof(PotionMode), PotionMode, "Unsupported potion supply mode.");
        }

        if (CylinderHeight < 4)
        {
            throw new ArgumentOutOfRangeException(nameof(CylinderHeight), CylinderHeight, "Cylinder height must be at least 4.");
        }
    }

    private static ItemStack CreateSplashPotionOfOozing() =>
        new(
            Minecraft.Items.SplashPotion,
            count: 1,
            slot: 0,
            customData: new NbtCompound("tag")
            {
                new NbtString("Potion", "minecraft:oozing")
            });
}
