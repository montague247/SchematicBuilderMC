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
        Assert.Equal(36, schematic.Height);
        Assert.Equal(19, schematic.Length);
        Assert.Equal(SlimeLaboratoryPotionMode.PotionBrewer, farm.PotionMode);
        Assert.Equal(SlimeLaboratoryPotionMode.PotionBrewer, farm.InfestationPotionMode);
        Assert.Equal(Minecraft.Blocks.Dispenser, schematic[9, 18, 10].Identifier);
        Assert.Equal("north", schematic[9, 18, 10].Properties["facing"]);
        Assert.Empty(schematic.GetItems(9, 18, 10));
        Assert.Equal(Minecraft.Blocks.Hopper, schematic[9, 0, 9].Identifier);
        Assert.Equal("down", schematic[9, 0, 9].Properties["facing"]);

        // 7x7 quartz layer raised to y = 25 in PotionBrewer mode (1 block above PotionBrewer), surrounded by 3-high Quartz wall above floor (y = 25..28),
        // water sources in the 4 corners at y = 26, and an open fence gate in the center at y = 26 above the center hole (9, 25, 9), while observer stays at minimal y = 21
        Assert.Equal(Minecraft.Blocks.QuartzBlock, schematic[6, 25, 6].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, schematic[12, 25, 12].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, schematic[9, 25, 11].Identifier);
        Assert.Equal(Minecraft.Blocks.Air, schematic[9, 25, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.OakFenceGate, schematic[9, 26, 9].Identifier);
        Assert.Equal("true", schematic[9, 26, 9].Properties["open"]);
        Assert.Equal(Minecraft.Blocks.Water, schematic[6, 26, 6].Identifier);
        Assert.Equal("0", schematic[6, 26, 6].Properties["level"]);
        Assert.Equal(Minecraft.Blocks.Water, schematic[12, 26, 6].Identifier);
        Assert.Equal(Minecraft.Blocks.Water, schematic[6, 26, 12].Identifier);
        Assert.Equal(Minecraft.Blocks.Water, schematic[12, 26, 12].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, schematic[5, 25, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, schematic[5, 28, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, schematic[13, 25, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, schematic[13, 28, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, schematic[9, 28, 5].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, schematic[9, 28, 13].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzSlab, schematic[9, 27, 9].Identifier);
        Assert.Equal("top", schematic[9, 27, 9].Properties["type"]);
        Assert.Equal(Minecraft.Blocks.OakFenceGate, schematic[9, 27, 8].Identifier);
        Assert.Equal("south", schematic[9, 27, 8].Properties["facing"]);
        Assert.Equal("true", schematic[9, 27, 8].Properties["open"]);
        Assert.Equal(Minecraft.Blocks.OakFenceGate, schematic[10, 27, 9].Identifier);
        Assert.Equal("west", schematic[10, 27, 9].Properties["facing"]);
        Assert.Equal("true", schematic[10, 27, 9].Properties["open"]);
        Assert.Equal(Minecraft.Blocks.Air, schematic[9, 27, 7].Identifier);
        Assert.Equal(Minecraft.Blocks.Air, schematic[9, 28, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzSlab, schematic[9, 29, 9].Identifier);
        Assert.Equal("bottom", schematic[9, 29, 9].Properties["type"]);
        Assert.Equal(Minecraft.Blocks.QuartzSlab, schematic[10, 28, 9].Identifier);
        Assert.Equal("top", schematic[10, 28, 9].Properties["type"]);
        Assert.Equal(Minecraft.Blocks.Air, schematic[8, 28, 8].Identifier);
        Assert.Equal(Minecraft.Blocks.Air, schematic[10, 28, 8].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzSlab, schematic[9, 28, 8].Identifier);
        Assert.Equal("top", schematic[9, 28, 8].Properties["type"]);
        Assert.Equal(Minecraft.Blocks.Air, schematic[9, 28, 7].Identifier);
        Assert.Equal(Minecraft.Blocks.Dispenser, schematic[8, 28, 9].Identifier);
        Assert.Equal("east", schematic[8, 28, 9].Properties["facing"]);
        var waterBucket = Assert.Single(schematic.GetItems(8, 28, 9));
        Assert.Equal(Minecraft.Items.WaterBucket, waterBucket.Id);
        Assert.Equal(1, waterBucket.Count);
        Assert.Equal(Minecraft.Blocks.StoneButton, schematic[8, 29, 9].Identifier);
        Assert.Equal("floor", schematic[8, 29, 9].Properties["face"]);

        // Splash Potion of Infestation dispenser + default Infestation PotionBrewer connected above it
        Assert.Equal(Minecraft.Blocks.Dispenser, schematic[9, 28, 10].Identifier);
        Assert.Equal("north", schematic[9, 28, 10].Properties["facing"]);
        Assert.Empty(schematic.GetItems(9, 28, 10));
        Assert.Equal(Minecraft.Blocks.Hopper, schematic[9, 29, 10].Identifier);
        Assert.Equal("down", schematic[9, 29, 10].Properties["facing"]);
        Assert.Equal(Minecraft.Blocks.Hopper, schematic[9, 29, 13].Identifier);
        Assert.Equal("north", schematic[9, 29, 13].Properties["facing"]);
        Assert.Equal(Minecraft.Blocks.BrewingStand, schematic[6, 32, 16].Identifier);
        Assert.Single(schematic.GetItems(6, 32, 16));

        // Simulation wireline + button (1, 29, 9): activates water immediately (1 rt) and Infestation dispenser 5+ seconds later (13 x 4 rt = 52 rt)
        Assert.Equal(Minecraft.Blocks.QuartzBlock, schematic[1, 28, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.StoneButton, schematic[1, 29, 9].Identifier);
        Assert.Equal("floor", schematic[1, 29, 9].Properties["face"]);
        Assert.Equal(Minecraft.Blocks.RedstoneWire, schematic[2, 28, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.RedstoneWire, schematic[3, 28, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.Repeater, schematic[4, 28, 9].Identifier);
        Assert.Equal("1", schematic[4, 28, 9].Properties["delay"]);
        Assert.Equal(Minecraft.Blocks.RedstoneWire, schematic[7, 28, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.Repeater, schematic[3, 28, 10].Identifier);
        Assert.Equal("4", schematic[3, 28, 10].Properties["delay"]);
        Assert.Equal(Minecraft.Blocks.Repeater, schematic[9, 28, 14].Identifier);
        Assert.Equal("4", schematic[9, 28, 14].Properties["delay"]);
        Assert.Equal(Minecraft.Blocks.RedstoneWire, schematic[10, 28, 14].Identifier);
        Assert.Equal(Minecraft.Blocks.Repeater, schematic[10, 28, 13].Identifier);
        Assert.Equal("4", schematic[10, 28, 13].Properties["delay"]);
        Assert.Equal(Minecraft.Blocks.Repeater, schematic[10, 28, 11].Identifier);
        Assert.Equal("4", schematic[10, 28, 11].Properties["delay"]);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, schematic[10, 28, 10].Identifier);
        Assert.Equal(Minecraft.Blocks.Air, schematic[9, 28, 15].Identifier);

        Assert.Equal(Minecraft.Blocks.OakFenceGate, schematic[11, 25, 9].Identifier);
        Assert.Equal("true", schematic[11, 25, 9].Properties["open"]);
        var allays = schematic.Entities.Where(e => e.Id == Minecraft.Entities.Allay).ToList();
        Assert.Equal(24, allays.Count);
        Assert.All(allays, a =>
        {
            Assert.Equal(9.5, a.X);
            Assert.Equal(28.2, a.Y);
            Assert.Equal(9.5, a.Z);
            Assert.True(a.PersistenceRequired);
        });
        Assert.Equal(Minecraft.Blocks.Air, schematic[4, 25, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.Air, schematic[14, 25, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.Air, schematic[9, 26, 11].Identifier);
        Assert.Equal(Minecraft.Blocks.Air, schematic[6, 24, 10].Identifier);
        Assert.Equal(Minecraft.Blocks.Air, schematic[6, 24, 11].Identifier);
        Assert.Equal(Minecraft.Blocks.Glass, schematic[8, 24, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.Glass, schematic[9, 24, 10].Identifier);
        Assert.Equal(Minecraft.Blocks.Air, schematic[9, 24, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.Cobweb, schematic[9, 20, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, schematic[9, 21, 11].Identifier);
        Assert.Equal(Minecraft.Blocks.RedstoneWire, schematic[9, 20, 11].Identifier);
        Assert.Equal(Minecraft.Blocks.RedstoneWire, schematic[12, 20, 11].Identifier);
        Assert.Equal(Minecraft.Blocks.RedstoneWire, schematic[12, 20, 12].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzSlab, schematic[9, 19, 11].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzSlab, schematic[12, 19, 11].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzSlab, schematic[12, 19, 12].Identifier);
        Assert.Equal(Minecraft.Blocks.StickyPiston, schematic[12, 19, 13].Identifier);
        Assert.Equal("east", schematic[12, 19, 13].Properties["facing"]);
        Assert.Equal("false", schematic[12, 19, 13].Properties["extended"]);
        Assert.Equal(Minecraft.Blocks.RedstoneBlock, schematic[13, 19, 13].Identifier);
        Assert.Equal(Minecraft.Blocks.Piston, schematic[15, 19, 13].Identifier);
        Assert.Equal("west", schematic[15, 19, 13].Properties["facing"]);
        Assert.Equal("false", schematic[15, 19, 13].Properties["extended"]);
        Assert.Equal(Minecraft.Blocks.RedstoneWire, schematic[11, 19, 13].Identifier);
        Assert.Equal("3", schematic[11, 19, 13].Properties["power"]);
        Assert.Equal(Minecraft.Blocks.Comparator, schematic[12, 18, 13].Identifier);
        Assert.Equal("east", schematic[12, 18, 13].Properties["facing"]);
        Assert.Equal("true", schematic[12, 18, 13].Properties["powered"]);
        var compAEntity = schematic.GetBlockEntity(12, 18, 13);
        Assert.NotNull(compAEntity);
        Assert.Equal(3, compAEntity!.Data["OutputSignal"]!.IntValue);
        Assert.Equal(Minecraft.Blocks.Comparator, schematic[15, 18, 13].Identifier);
        Assert.Equal("west", schematic[15, 18, 13].Properties["facing"]);
        Assert.Equal("false", schematic[15, 18, 13].Properties["powered"]);
        Assert.Equal(Minecraft.Blocks.RedstoneWallTorch, schematic[10, 18, 13].Identifier);
        Assert.Equal("west", schematic[10, 18, 13].Properties["facing"]);
        Assert.Equal("false", schematic[10, 18, 13].Properties["lit"]);

        // Silverfish tripwire + observer kept at minimal position (y = 21 above cobweb), 45s hopper clock (57 items), and dispenser firing wire
        Assert.Equal(Minecraft.Blocks.Tripwire, schematic[9, 21, 9].Identifier);
        Assert.Equal("false", schematic[9, 21, 9].Properties["powered"]);
        Assert.Equal(Minecraft.Blocks.Observer, schematic[9, 21, 10].Identifier);
        Assert.Equal("north", schematic[9, 21, 10].Properties["facing"]);
        Assert.Equal(Minecraft.Blocks.RedstoneWire, schematic[9, 18, 11].Identifier);
        Assert.Equal(Minecraft.Blocks.Hopper, schematic[13, 18, 13].Identifier);
        ItemStack timerStack = Assert.Single(schematic.GetItems(13, 18, 13));
        Assert.Equal(Minecraft.Items.Cobblestone, timerStack.Id);
        Assert.Equal(57, timerStack.Count);
        Assert.Equal(Minecraft.Blocks.Hopper, schematic[14, 18, 13].Identifier);
        Assert.Empty(schematic.GetItems(14, 18, 13));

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
        Assert.Equal(33, schematic.Height);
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
        Assert.Equal(36, schematic.Height);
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
        Assert.All(schematic.GetItems(5, 34, 16), item => Assert.Equal(Minecraft.Items.Stone, item.Id));
        Assert.All(schematic.GetItems(4, 34, 16), item => Assert.Equal(Minecraft.Items.Gunpowder, item.Id));
        Assert.All(schematic.GetItems(3, 34, 16), item => Assert.Equal(Minecraft.Items.NetherWart, item.Id));
        Assert.Equal(6, schematic.Entities.Count(e => e.Id == Minecraft.Entities.ItemFrame));
        Assert.Equal(SlimeLaboratorySchematicCreator.DefaultAllayCount, schematic.Entities.Count(e => e.Id == Minecraft.Entities.Allay));

        if (laboratoryType == SlimeLaboratoryType.Tnt)
        {
            Assert.Equal(Minecraft.Blocks.Air, schematic[11, 24, 9].Identifier);
            Assert.Equal(Minecraft.Blocks.OakFenceGate, schematic[11, 25, 9].Identifier);
            Assert.Equal("true", schematic[11, 25, 9].Properties["open"]);
            Assert.Equal(Minecraft.Blocks.DioriteWall, schematic[11, 24, 10].Identifier);
            Assert.Equal(Minecraft.Blocks.Tnt, schematic[11, 31, 8].Identifier);
        }
        else
        {
            Assert.Equal(Minecraft.Blocks.MagmaBlock, schematic[9, 0, 10].Identifier);
            Assert.Equal(Minecraft.Blocks.QuartzBlock, schematic[11, 25, 9].Identifier);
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
            new SlimeLaboratorySchematicCreator { InfestationPotionMode = (SlimeLaboratoryPotionMode)99 }.Build());
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new SlimeLaboratorySchematicCreator { TimerDuration = TimeSpan.Zero }.Build());
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new SlimeLaboratorySchematicCreator { TimerDuration = TimeSpan.FromSeconds(257) }.Build());
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new SlimeLaboratorySchematicCreator { AllayCount = -1 }.Build());
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new SlimeLaboratorySchematicCreator { AllayCount = SlimeLaboratorySchematicCreator.MaxAllaysPerBlock + 1 }.Build());
    }

    [Fact]
    public void Build_WithOptionalAllayCount_PlacesRequestedAllaysUpToBlockCrammingLimit()
    {
        var emptyAllays = new SlimeLaboratorySchematicCreator()
            .WithPotionMode(SlimeLaboratoryPotionMode.Empty)
            .WithInfestationPotionMode(SlimeLaboratoryPotionMode.Filled)
            .WithAllayCount(0)
            .Build();

        Assert.Equal(Minecraft.Blocks.QuartzSlab, emptyAllays[9, 24, 9].Identifier);
        Assert.Equal("top", emptyAllays[9, 24, 9].Properties["type"]);
        Assert.Equal(Minecraft.Blocks.Air, emptyAllays[9, 25, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzSlab, emptyAllays[9, 26, 9].Identifier);
        Assert.Equal("bottom", emptyAllays[9, 26, 9].Properties["type"]);
        Assert.Equal(Minecraft.Blocks.Dispenser, emptyAllays[8, 25, 9].Identifier);
        Assert.Equal(Minecraft.Items.WaterBucket, Assert.Single(emptyAllays.GetItems(8, 25, 9)).Id);
        Assert.Equal(Minecraft.Blocks.Dispenser, emptyAllays[9, 25, 10].Identifier);
        var infestationItems = emptyAllays.GetItems(9, 25, 10);
        Assert.Equal(9, infestationItems.Count);
        Assert.All(infestationItems, item =>
        {
            Assert.Equal(Minecraft.Items.SplashPotion, item.Id);
            Assert.Equal(1, item.Count);
            Assert.NotNull(item.CustomData);
            Assert.Equal("minecraft:infested", item.CustomData["Potion"]?.StringValue);
        });
        Assert.Empty(emptyAllays.Entities);

        var customAllays = new SlimeLaboratorySchematicCreator()
            .WithPotionMode(SlimeLaboratoryPotionMode.Empty)
            .WithAllayCount(8)
            .Build();

        var customAllayEntities = customAllays.Entities.Where(e => e.Id == Minecraft.Entities.Allay).ToList();
        Assert.Equal(8, customAllayEntities.Count);
        Assert.All(customAllayEntities, e =>
        {
            Assert.Equal(Minecraft.Entities.Allay, e.Id);
            Assert.Equal(9.5, e.X);
            Assert.Equal(25.2, e.Y);
            Assert.Equal(9.5, e.Z);
        });
    }

    [Fact]
    public void Build_WithEmptyPotionMode_LeavesDispenserEmptyWithoutPotionBrewerAndKeepsTimer()
    {
        var farm = new SlimeLaboratorySchematicCreator()
            .WithPotionMode(SlimeLaboratoryPotionMode.Empty)
            .WithInfestationPotionMode(SlimeLaboratoryPotionMode.Empty);

        var schematic = farm.Build();

        Assert.Equal(30, schematic.Height);
        Assert.Equal(Minecraft.Blocks.Dispenser, schematic[9, 18, 10].Identifier);
        Assert.Empty(schematic.GetItems(9, 18, 10));
        Assert.Empty(schematic.GetItems(9, 25, 10));
        Assert.Equal(Minecraft.Blocks.Air, schematic[8, 18, 10].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, schematic[6, 22, 6].Identifier);
        Assert.Equal(Minecraft.Blocks.Air, schematic[9, 22, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.OakFenceGate, schematic[9, 23, 9].Identifier);
        Assert.Equal("true", schematic[9, 23, 9].Properties["open"]);
        Assert.Equal(Minecraft.Blocks.Water, schematic[6, 23, 6].Identifier);
        Assert.Equal(Minecraft.Blocks.Water, schematic[12, 23, 12].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, schematic[5, 25, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, schematic[13, 25, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.Tripwire, schematic[9, 21, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.Observer, schematic[9, 21, 10].Identifier);
        Assert.Equal(Minecraft.Blocks.RedstoneWire, schematic[9, 20, 11].Identifier);
        Assert.Equal(57, Assert.Single(schematic.GetItems(13, 18, 13)).Count);
    }
}
