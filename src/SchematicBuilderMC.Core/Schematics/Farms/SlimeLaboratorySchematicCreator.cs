using SchematicBuilderMC.Builder;
using SchematicBuilderMC.Enums;
using SchematicBuilderMC.Extensions;
using SchematicBuilderMC.Models;
using SchematicBuilderMC.Registries;
using SchematicBuilderMC.Schematics.Contraptions;
using Charon;

namespace SchematicBuilderMC.Schematics.Farms;

public sealed class SlimeLaboratorySchematicCreator : SchematicCreator
{
    const int Radius = 7;
    const int BaseWidth = 2;
    const int Width = (BaseWidth + Radius) * 2 + 1;
    const int Length = Width;
    const int CenterX = BaseWidth + Radius;
    const int CenterZ = CenterX;

    public SlimeLaboratoryType LaboratoryType { get; set; } = SlimeLaboratoryType.Tnt;

    public int CylinderHeight { get; set; } = 16;

    public override SchematicBuilder Create()
    {
        int Height = CylinderHeight + 9;

        var builder = SchematicBuilder.Create(Width, Height, Length, Rotation)
                .WithOffset(0, 0, 0)
                .WithName($"Slime Laboratory with {LaboratoryType.Value()}")
                .WithAuthor("Dirk Helbig")
                .WithDescription("A slime laboratory schematic to produce slimes");

        var levelY = 0;

        // set base layer
        builder.SetCircle(CenterX, levelY, CenterZ, BaseWidth + Radius, Minecraft.Blocks.QuartzBlock);

        levelY++;

        // gradient for the cylinder (from bottom to top)
        var gradient = new BlockGradient(
            [Minecraft.Blocks.LimeStainedGlass, Minecraft.Blocks.GreenStainedGlass],
            GradientTransition.Fuzzy, [35], true, 42);

        // cylinder for slimes to spawn in
        builder.SetCylinder(CenterX, levelY, CenterZ, Radius, CylinderHeight, gradient, filled: false);
        builder.SetCylinderWater(CenterX, levelY, CenterZ, Radius);
        builder.SetCylinderBase(CenterX, levelY, CenterZ, Radius, 2, 2, Minecraft.Blocks.DeepslateBricks);
        builder.SetCylinderTop(CenterX, levelY + CylinderHeight - 2, CenterZ, Radius, 2, 2, Minecraft.Blocks.DeepslateBricks);

        levelY += CylinderHeight;

        // set top layer
        builder.SetCircle(CenterX, levelY, CenterZ, BaseWidth + Radius, Minecraft.Blocks.QuartzBlock);
        // set hole for silverfish to drop into the killing chamber
        builder.SetBlock(CenterX, levelY, CenterZ, Minecraft.Blocks.Cobweb);

        levelY++;

        // set cobweb and surrounding glass blocks
        builder.SetBlock(CenterX, levelY, CenterZ, Minecraft.Blocks.Cobweb);
        builder.SetBlock(CenterX + 1, levelY, CenterZ, Minecraft.Blocks.Glass);
        builder.SetBlock(CenterX - 1, levelY, CenterZ, Minecraft.Blocks.Glass);
        builder.SetBlock(CenterX, levelY, CenterZ - 1, Minecraft.Blocks.Glass);
        // set dispenser to apply oozing potion to silverfish
        builder.SetBlock(CenterX, levelY, CenterZ + 1, Minecraft.Blocks.Dispenser.FacingNorth());

        levelY++;

        // set cobweb and surrounding glass blocks
        builder.SetBlock(CenterX, levelY, CenterZ, Minecraft.Blocks.Cobweb);
        builder.SetBlock(CenterX + 1, levelY, CenterZ, Minecraft.Blocks.Glass);
        builder.SetBlock(CenterX - 1, levelY, CenterZ, Minecraft.Blocks.Glass);
        builder.SetBlock(CenterX, levelY, CenterZ - 1, Minecraft.Blocks.Glass);
        builder.SetBlock(CenterX, levelY, CenterZ + 1, Minecraft.Blocks.Glass);

        levelY++;

        // set cobweb and surrounding glass blocks
        builder.SetBlock(CenterX, levelY, CenterZ, Minecraft.Blocks.Cobweb);
        builder.SetBlock(CenterX + 1, levelY, CenterZ, Minecraft.Blocks.Glass);
        builder.SetBlock(CenterX - 1, levelY, CenterZ, Minecraft.Blocks.Glass);
        builder.SetBlock(CenterX, levelY, CenterZ - 1, Minecraft.Blocks.Glass);
        builder.SetBlock(CenterX, levelY, CenterZ + 1, Minecraft.Blocks.Glass);

        switch (LaboratoryType)
        {
            case SlimeLaboratoryType.Tnt:
                // Handle TNT laboratory specific logic
                CreateTntLaboratory(builder, levelY);
                break;
            case SlimeLaboratoryType.Magma:
                // Handle Magma laboratory specific logic
                CreateMagmaLaboratory(builder, 0);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(LaboratoryType), LaboratoryType, null);
        }

        levelY = 0;

        // set hopper for slime collection
        builder.SetBlock(CenterX, levelY, CenterZ, Minecraft.Blocks.Hopper.FacingDown());

        return builder;
    }

    private static void CreateTntLaboratory(SchematicBuilder builder, int levelY)
    {
        var tntDropX = CenterX + 1;
        var tntDropZ = CenterZ;

        // set hole for tnt duper to drop tnt into the killing chamber
        builder.SetBlock(tntDropX, levelY, tntDropZ, Minecraft.Blocks.Air);
        // set additionals blocks for tnt duper to drop tnt into the killing chamber
        builder.SetBlock(tntDropX, levelY, tntDropZ + 1, Minecraft.Blocks.DioriteWall);
        builder.SetBlock(tntDropX, levelY, tntDropZ - 1, Minecraft.Blocks.DioriteWall);
        builder.SetBlock(tntDropX + 1, levelY, tntDropZ, Minecraft.Blocks.DioriteWall);

        // place tnt duper
        builder.CreateAtDropPosition(new TntDuperSchematicCreator()
        {
            IncludeTriggerButton = true
        }, tntDropX, levelY + 1, tntDropZ);
    }

    private static void CreateMagmaLaboratory(SchematicBuilder builder, int levelY)
    {
        builder.SetCircle(CenterX, levelY, CenterZ, Radius, Minecraft.Blocks.MagmaBlock);
    }
}
