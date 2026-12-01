using SchematicBuilderMC.Enums;
using SchematicBuilderMC.IO;
using SchematicBuilderMC.Models;
using SchematicBuilderMC.Registries;
using SchematicBuilderMC.Schematics.Farms;

namespace SchematicBuilderMC.Core.Tests.Schematics.Farms;

public sealed class SlimeLaboratorySchematicCreatorTests
{
    [Fact]
    public void Build_ShouldCreateSchematicWithCorrectDimensions()
    {
        // Arrange
        var farm = new SlimeLaboratorySchematicCreator();

        // Act
        var schematic = farm.Build();

        // Assert
        Assert.Equal(19, schematic.Width);
        Assert.Equal(31, schematic.Height);
        Assert.Equal(19, schematic.Length);
        Assert.Equal(SlimeLaboratoryPotionMode.PotionBrewer, farm.PotionMode);
        Assert.Equal(Minecraft.Blocks.Dispenser, schematic[9, 18, 10].Identifier);
        Assert.Equal("north", schematic[9, 18, 10].Properties["facing"]);
        Assert.Empty(schematic.GetItems(9, 18, 10));
        Assert.Equal(Minecraft.Blocks.Hopper, schematic[9, 0, 9].Identifier);
        Assert.Equal("down", schematic[9, 0, 9].Properties["facing"]);

        // 7x7 quartz layer raised to y = 25 in PotionBrewer mode (1 block above PotionBrewer), surrounded by Quartz wall at x/z = 5..13, y = 25..26
        Assert.Equal(Minecraft.Blocks.QuartzBlock, schematic[6, 25, 6].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, schematic[12, 25, 12].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, schematic[9, 25, 11].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, schematic[5, 25, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, schematic[5, 26, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, schematic[13, 25, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, schematic[13, 26, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, schematic[9, 26, 5].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, schematic[9, 26, 13].Identifier);
        Assert.Equal(Minecraft.Blocks.Air, schematic[10, 25, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.Air, schematic[4, 25, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.Air, schematic[14, 25, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.Air, schematic[9, 26, 11].Identifier);
        Assert.Equal(Minecraft.Blocks.Air, schematic[6, 24, 10].Identifier);
        Assert.Equal(Minecraft.Blocks.Air, schematic[6, 24, 11].Identifier);
        Assert.Equal(Minecraft.Blocks.Glass, schematic[8, 24, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.Glass, schematic[9, 24, 10].Identifier);
        Assert.Equal(Minecraft.Blocks.Cobweb, schematic[9, 24, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.RedstoneWire, schematic[9, 24, 11].Identifier);
        Assert.Equal(Minecraft.Blocks.RedstoneWire, schematic[12, 24, 11].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzSlab, schematic[9, 23, 11].Identifier);
        Assert.Equal(Minecraft.Blocks.RedstoneWire, schematic[13, 23, 11].Identifier);

        // Silverfish tripwire + observer above extended cobweb column, 15s hopper clock (19 items), and dispenser trigger repeater
        Assert.Equal(Minecraft.Blocks.Tripwire, schematic[9, 25, 9].Identifier);
        Assert.Equal("false", schematic[9, 25, 9].Properties["powered"]);
        Assert.Equal(Minecraft.Blocks.Observer, schematic[9, 25, 10].Identifier);
        Assert.Equal("north", schematic[9, 25, 10].Properties["facing"]);
        Assert.Equal(Minecraft.Blocks.Repeater, schematic[9, 18, 11].Identifier);
        Assert.Equal("south", schematic[9, 18, 11].Properties["facing"]);
        Assert.Equal(Minecraft.Blocks.Hopper, schematic[13, 18, 13].Identifier);
        Assert.Empty(schematic.GetItems(13, 18, 13));
        ItemStack timerStack = Assert.Single(schematic.GetItems(14, 18, 13));
        Assert.Equal(Minecraft.Items.Cobblestone, timerStack.Id);
        Assert.Equal(19, timerStack.Count);
        Assert.Equal(Minecraft.Blocks.RedstoneBlock, schematic[13, 18, 14].Identifier);

        // Write to file
        string spongePath = Path.Combine(SchematicCreatorTests.TestOutputDirectory, $"{schematic.Metadata.Name}.schem");
        SchematicFile.Write(schematic, spongePath, SchematicFormat.SpongeV2);

        farm.LaboratoryType = SlimeLaboratoryType.Magma;
        schematic = farm.Build();
        Assert.Equal(Minecraft.Blocks.Hopper, schematic[9, 0, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.MagmaBlock, schematic[9, 0, 10].Identifier);

        // Write to file
        spongePath = Path.Combine(SchematicCreatorTests.TestOutputDirectory, $"{schematic.Metadata.Name}.schem");
        SchematicFile.Write(schematic, spongePath, SchematicFormat.SpongeV2);
    }

    [Fact]
    public void Build_WithFilledPotionMode_FillsDispenserWithSplashPotionOfOozing()
    {
        var farm = new SlimeLaboratorySchematicCreator()
            .WithPotionMode(SlimeLaboratoryPotionMode.Filled);

        var schematic = farm.Build();

        Assert.Equal(19, schematic.Width);
        Assert.Equal(27, schematic.Height);
        Assert.Equal(19, schematic.Length);
        Assert.Equal(Minecraft.Blocks.Air, schematic[7, 18, 10].Identifier);

        IReadOnlyList<ItemStack> items = schematic.GetItems(9, 18, 10);
        Assert.Equal(9, items.Count);
        for (int slot = 0; slot < 9; slot++)
        {
            ItemStack item = items.Single(i => i.Slot == slot);
            Assert.Equal(Minecraft.Items.SplashPotion, item.Id);
            Assert.Equal(1, item.Count);
            Assert.NotNull(item.CustomData);
            Assert.Equal("minecraft:oozing", item.CustomData["Potion"]?.StringValue);
        }

        byte[] bytes = SchematicFile.WriteToBytes(schematic, SchematicFormat.SpongeV2);
        var loaded = SchematicFile.Read(bytes, SchematicFormat.SpongeV2);
        IReadOnlyList<ItemStack> roundTripped = loaded.GetItems(9, 18, 10);
        Assert.Equal(9, roundTripped.Count);
        Assert.All(roundTripped, item =>
        {
            Assert.Equal(Minecraft.Items.SplashPotion, item.Id);
            Assert.Equal(1, item.Count);
            Assert.Equal("minecraft:oozing", item.CustomData?["Potion"]?.StringValue);
        });
    }

    [Theory]
    [InlineData(SlimeLaboratoryType.Tnt)]
    [InlineData(SlimeLaboratoryType.Magma)]
    public void Build_WithPotionBrewerMode_ConnectsOozingPotionBrewerToDispenser(SlimeLaboratoryType laboratoryType)
    {
        var farm = new SlimeLaboratorySchematicCreator
        {
            LaboratoryType = laboratoryType,
            PotionMode = SlimeLaboratoryPotionMode.PotionBrewer
        };

        var schematic = farm.Build();

        Assert.Equal(19, schematic.Width);
        Assert.Equal(31, schematic.Height);
        Assert.Equal(19, schematic.Length);

        // Chamber dispenser and connecting hopper line from PotionBrewer output
        Assert.Equal(Minecraft.Blocks.Dispenser, schematic[9, 18, 10].Identifier);
        Assert.Equal("north", schematic[9, 18, 10].Properties["facing"]);
        Assert.Empty(schematic.GetItems(9, 18, 10));

        for (int x = 6; x <= 8; x++)
        {
            Assert.Equal(Minecraft.Blocks.Hopper, schematic[x, 18, 10].Identifier);
            Assert.Equal("east", schematic[x, 18, 10].Properties["facing"]);
        }

        // PotionBrewer barrel, brewing stand (seeded Nether Wart), chest clearance, and rotated oozing droppers
        Assert.Equal(Minecraft.Blocks.Barrel, schematic[6, 19, 10].Identifier);
        Assert.Equal("east", schematic[6, 19, 10].Properties["facing"]);
        Assert.Equal(Minecraft.Blocks.Chest, schematic[6, 23, 10].Identifier);
        Assert.Equal(Minecraft.Blocks.Chest, schematic[6, 23, 11].Identifier);
        Assert.Equal(Minecraft.Blocks.Air, schematic[6, 24, 10].Identifier);
        Assert.Equal(Minecraft.Blocks.Air, schematic[6, 24, 11].Identifier);

        Assert.Equal(Minecraft.Blocks.BrewingStand, schematic[6, 21, 11].Identifier);
        ItemStack standIngredient = Assert.Single(schematic.GetItems(6, 21, 11));
        Assert.Equal(Minecraft.Items.NetherWart, standIngredient.Id);
        Assert.Equal((byte)3, standIngredient.Slot);

        Assert.All(schematic.GetItems(5, 23, 11), item => Assert.Equal(Minecraft.Items.SlimeBlock, item.Id));
        Assert.All(schematic.GetItems(4, 23, 11), item => Assert.Equal(Minecraft.Items.Gunpowder, item.Id));
        Assert.All(schematic.GetItems(3, 23, 11), item => Assert.Equal(Minecraft.Items.NetherWart, item.Id));
        Assert.Equal(3, schematic.Entities.Count);

        if (laboratoryType == SlimeLaboratoryType.Tnt)
        {
            Assert.Equal(Minecraft.Blocks.Air, schematic[10, 24, 9].Identifier);
            Assert.Equal(Minecraft.Blocks.Air, schematic[10, 25, 9].Identifier);
            Assert.Equal(Minecraft.Blocks.DioriteWall, schematic[10, 24, 10].Identifier);
            Assert.Equal(Minecraft.Blocks.Tnt, schematic[10, 29, 8].Identifier);
        }
        else
        {
            Assert.Equal(Minecraft.Blocks.MagmaBlock, schematic[9, 0, 10].Identifier);
            Assert.Equal(Minecraft.Blocks.QuartzBlock, schematic[10, 25, 9].Identifier);
        }
    }

    [Fact]
    public void Build_InvalidArguments_ThrowsExpectedExceptions()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new SlimeLaboratorySchematicCreator { CylinderHeight = 3 }.Build());
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new SlimeLaboratorySchematicCreator { LaboratoryType = (SlimeLaboratoryType)99 }.Build());
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new SlimeLaboratorySchematicCreator { PotionMode = (SlimeLaboratoryPotionMode)99 }.Build());
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new SlimeLaboratorySchematicCreator { TimerDuration = TimeSpan.Zero }.Build());
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new SlimeLaboratorySchematicCreator { TimerDuration = TimeSpan.FromSeconds(257) }.Build());
    }

    [Fact]
    public void Build_WithEmptyPotionMode_LeavesDispenserEmptyWithoutPotionBrewerAndKeepsTimer()
    {
        var farm = new SlimeLaboratorySchematicCreator()
            .WithPotionMode(SlimeLaboratoryPotionMode.Empty);

        var schematic = farm.Build();

        Assert.Equal(27, schematic.Height);
        Assert.Equal(Minecraft.Blocks.Dispenser, schematic[9, 18, 10].Identifier);
        Assert.Empty(schematic.GetItems(9, 18, 10));
        Assert.Equal(Minecraft.Blocks.Air, schematic[8, 18, 10].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, schematic[6, 21, 6].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, schematic[5, 22, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, schematic[13, 22, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.Tripwire, schematic[9, 21, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.Observer, schematic[9, 21, 10].Identifier);
        Assert.Equal(Minecraft.Blocks.RedstoneWire, schematic[9, 20, 11].Identifier);
        Assert.Equal(19, Assert.Single(schematic.GetItems(14, 18, 13)).Count);
    }
}
