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
        Assert.Equal(38, schematic.Height);
        Assert.Equal(19, schematic.Length);
        Assert.True(farm.IncludeAutoCrafter);
        Assert.Equal(SlimeLaboratoryPotionMode.PotionBrewer, farm.PotionMode);
        Assert.Equal(SlimeLaboratoryPotionMode.PotionBrewer, farm.InfestationPotionMode);
        Assert.Equal(Minecraft.Blocks.Dispenser, schematic[9, 20, 10].Identifier);
        Assert.Equal("north", schematic[9, 20, 10].Properties["facing"]);
        Assert.Empty(schematic.GetItems(9, 20, 10));
        Assert.Equal(Minecraft.Blocks.Hopper, schematic[9, 2, 9].Identifier);
        Assert.Equal("down", schematic[9, 2, 9].Properties["facing"]);

        // Default auto-crafter basement below collecting hopper (9, 2, 9) -> Slime Blocks to front double chest (8..9, 0, 17)
        Assert.Equal(Minecraft.Blocks.Crafter, schematic[9, 1, 9].Identifier);
        Assert.Equal("down_north", schematic[9, 1, 9].Properties["orientation"]);
        var mainCrafter = schematic.GetBlockEntity(9, 1, 9);
        Assert.NotNull(mainCrafter);
        Assert.Empty(mainCrafter!.GetDisabledSlots());

        Assert.Equal(Minecraft.Blocks.Comparator, schematic[10, 1, 9].Identifier);
        Assert.Equal("west", schematic[10, 1, 9].Properties["facing"]);
        Assert.Equal("subtract", schematic[10, 1, 9].Properties["mode"]);
        Assert.Equal(Minecraft.Blocks.Comparator, schematic[10, 1, 10].Identifier);
        Assert.Equal("south", schematic[10, 1, 10].Properties["facing"]);
        Assert.Equal("compare", schematic[10, 1, 10].Properties["mode"]);
        Assert.Equal(Minecraft.Blocks.Crafter, schematic[10, 1, 11].Identifier);
        var refCrafter = schematic.GetBlockEntity(10, 1, 11);
        Assert.NotNull(refCrafter);
        Assert.Equal([0, 1, 2, 3, 4, 5, 6, 7], refCrafter!.GetDisabledSlots());

        Assert.Equal(Minecraft.Blocks.Repeater, schematic[11, 1, 9].Identifier);
        Assert.Equal("1", schematic[11, 1, 9].Properties["delay"]);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, schematic[12, 1, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.RedstoneWire, schematic[10, 1, 8].Identifier);
        Assert.Equal(Minecraft.Blocks.Repeater, schematic[9, 1, 8].Identifier);
        Assert.Equal("north", schematic[9, 1, 8].Properties["facing"]);
        Assert.Equal("1", schematic[9, 1, 8].Properties["delay"]);

        for (int z = 9; z <= 16; z++)
        {
            Assert.Equal(Minecraft.Blocks.Hopper, schematic[9, 0, z].Identifier);
            Assert.Equal("south", schematic[9, 0, z].Properties["facing"]);
        }

        Assert.Equal(Minecraft.Blocks.Chest, schematic[8, 0, 17].Identifier);
        Assert.Equal("right", schematic[8, 0, 17].Properties["type"]);
        Assert.Equal(Minecraft.Blocks.Chest, schematic[9, 0, 17].Identifier);
        Assert.Equal("left", schematic[9, 0, 17].Properties["type"]);
        Assert.Equal(Minecraft.Blocks.Air, schematic[8, 1, 17].Identifier);
        Assert.Equal(Minecraft.Blocks.Air, schematic[9, 1, 17].Identifier);

        // 7x7 quartz layer raised to y = 27 (baseY + 25), surrounded by 3-high Quartz wall above floor (y = 27..30),
        // water sources in the 4 corners at y = 28, and an open fence gate in the center at y = 28 above the center hole (9, 27, 9), while observer stays at minimal y = 23
        Assert.Equal(Minecraft.Blocks.QuartzBlock, schematic[6, 27, 6].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, schematic[12, 27, 12].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, schematic[9, 27, 11].Identifier);
        Assert.Equal(Minecraft.Blocks.Air, schematic[9, 27, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.OakFenceGate, schematic[9, 28, 9].Identifier);
        Assert.Equal("true", schematic[9, 28, 9].Properties["open"]);
        Assert.Equal(Minecraft.Blocks.Water, schematic[6, 28, 6].Identifier);
        Assert.Equal("0", schematic[6, 28, 6].Properties["level"]);
        Assert.Equal(Minecraft.Blocks.Water, schematic[12, 28, 6].Identifier);
        Assert.Equal(Minecraft.Blocks.Water, schematic[6, 28, 12].Identifier);
        Assert.Equal(Minecraft.Blocks.Water, schematic[12, 28, 12].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, schematic[5, 27, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.VerdantFroglight, schematic[5, 28, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, schematic[5, 30, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, schematic[13, 27, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.VerdantFroglight, schematic[13, 28, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, schematic[13, 30, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.VerdantFroglight, schematic[9, 28, 5].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, schematic[9, 30, 5].Identifier);
        Assert.Equal(Minecraft.Blocks.VerdantFroglight, schematic[9, 28, 13].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, schematic[9, 30, 13].Identifier);
        Assert.Equal(Minecraft.Blocks.VerdantFroglight, schematic[9, 3, 2].Identifier);
        Assert.Equal(Minecraft.Blocks.VerdantFroglight, schematic[2, 3, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzSlab, schematic[9, 29, 9].Identifier);
        Assert.Equal("top", schematic[9, 29, 9].Properties["type"]);
        Assert.Equal(Minecraft.Blocks.OakFenceGate, schematic[9, 29, 8].Identifier);
        Assert.Equal("south", schematic[9, 29, 8].Properties["facing"]);
        Assert.Equal("true", schematic[9, 29, 8].Properties["open"]);
        Assert.Equal(Minecraft.Blocks.OakFenceGate, schematic[10, 29, 9].Identifier);
        Assert.Equal("west", schematic[10, 29, 9].Properties["facing"]);
        Assert.Equal("true", schematic[10, 29, 9].Properties["open"]);
        Assert.Equal(Minecraft.Blocks.Air, schematic[9, 29, 7].Identifier);
        Assert.Equal(Minecraft.Blocks.Air, schematic[9, 30, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzSlab, schematic[9, 31, 9].Identifier);
        Assert.Equal("bottom", schematic[9, 31, 9].Properties["type"]);
        Assert.Equal(Minecraft.Blocks.QuartzSlab, schematic[10, 30, 9].Identifier);
        Assert.Equal("top", schematic[10, 30, 9].Properties["type"]);
        Assert.Equal(Minecraft.Blocks.Air, schematic[8, 30, 8].Identifier);
        Assert.Equal(Minecraft.Blocks.Air, schematic[10, 30, 8].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzSlab, schematic[9, 30, 8].Identifier);
        Assert.Equal("top", schematic[9, 30, 8].Properties["type"]);
        Assert.Equal(Minecraft.Blocks.Air, schematic[9, 30, 7].Identifier);
        Assert.Equal(Minecraft.Blocks.Dispenser, schematic[8, 30, 9].Identifier);
        Assert.Equal("east", schematic[8, 30, 9].Properties["facing"]);
        var waterBucket = Assert.Single(schematic.GetItems(8, 30, 9));
        Assert.Equal(Minecraft.Items.WaterBucket, waterBucket.Id);
        Assert.Equal(1, waterBucket.Count);
        Assert.Equal(Minecraft.Blocks.StoneButton, schematic[8, 31, 9].Identifier);
        Assert.Equal("floor", schematic[8, 31, 9].Properties["face"]);

        // Splash Potion of Infestation dispenser + default Infestation PotionBrewer connected above it
        Assert.Equal(Minecraft.Blocks.Dispenser, schematic[9, 30, 10].Identifier);
        Assert.Equal("north", schematic[9, 30, 10].Properties["facing"]);
        Assert.Empty(schematic.GetItems(9, 30, 10));
        Assert.Equal(Minecraft.Blocks.Hopper, schematic[9, 31, 10].Identifier);
        Assert.Equal("down", schematic[9, 31, 10].Properties["facing"]);
        Assert.Equal(Minecraft.Blocks.Hopper, schematic[9, 31, 13].Identifier);
        Assert.Equal("north", schematic[9, 31, 13].Properties["facing"]);
        Assert.Equal(Minecraft.Blocks.BrewingStand, schematic[6, 34, 16].Identifier);
        Assert.Single(schematic.GetItems(6, 34, 16));

        // Simulation wireline + button (1, 31, 9): activates water immediately (1 rt) and Infestation dispenser 5+ seconds later (13 x 4 rt = 52 rt)
        Assert.Equal(Minecraft.Blocks.QuartzBlock, schematic[1, 30, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.StoneButton, schematic[1, 31, 9].Identifier);
        Assert.Equal("floor", schematic[1, 31, 9].Properties["face"]);
        Assert.Equal(Minecraft.Blocks.RedstoneWire, schematic[2, 30, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.RedstoneWire, schematic[3, 30, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.Repeater, schematic[4, 30, 9].Identifier);
        Assert.Equal("1", schematic[4, 30, 9].Properties["delay"]);
        Assert.Equal(Minecraft.Blocks.RedstoneWire, schematic[7, 30, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.Repeater, schematic[3, 30, 10].Identifier);
        Assert.Equal("4", schematic[3, 30, 10].Properties["delay"]);
        Assert.Equal(Minecraft.Blocks.Repeater, schematic[9, 30, 14].Identifier);
        Assert.Equal("4", schematic[9, 30, 14].Properties["delay"]);
        Assert.Equal(Minecraft.Blocks.RedstoneWire, schematic[10, 30, 14].Identifier);
        Assert.Equal(Minecraft.Blocks.Repeater, schematic[10, 30, 13].Identifier);
        Assert.Equal("4", schematic[10, 30, 13].Properties["delay"]);
        Assert.Equal(Minecraft.Blocks.Repeater, schematic[10, 30, 11].Identifier);
        Assert.Equal("4", schematic[10, 30, 11].Properties["delay"]);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, schematic[10, 30, 10].Identifier);
        Assert.Equal(Minecraft.Blocks.Air, schematic[9, 30, 15].Identifier);

        Assert.Equal(Minecraft.Blocks.OakFenceGate, schematic[11, 27, 9].Identifier);
        Assert.Equal("true", schematic[11, 27, 9].Properties["open"]);
        var allays = schematic.Entities.Where(e => e.Id == Minecraft.Entities.Allay).ToList();
        Assert.Equal(24, allays.Count);
        Assert.All(allays, a =>
        {
            Assert.Equal(9.5, a.X);
            Assert.Equal(30.2, a.Y);
            Assert.Equal(9.5, a.Z);
            Assert.True(a.PersistenceRequired);
        });
        Assert.Equal(Minecraft.Blocks.Air, schematic[4, 27, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.Air, schematic[14, 27, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.Air, schematic[9, 28, 11].Identifier);
        Assert.Equal(Minecraft.Blocks.Air, schematic[6, 26, 10].Identifier);
        Assert.Equal(Minecraft.Blocks.Air, schematic[6, 26, 11].Identifier);
        Assert.Equal(Minecraft.Blocks.Glass, schematic[8, 26, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.Glass, schematic[9, 26, 10].Identifier);
        Assert.Equal(Minecraft.Blocks.Air, schematic[9, 26, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.Cobweb, schematic[9, 22, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, schematic[9, 23, 11].Identifier);
        Assert.Equal(Minecraft.Blocks.RedstoneWire, schematic[9, 22, 11].Identifier);
        Assert.Equal(Minecraft.Blocks.RedstoneWire, schematic[12, 22, 11].Identifier);
        Assert.Equal(Minecraft.Blocks.RedstoneWire, schematic[12, 22, 12].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzSlab, schematic[9, 21, 11].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzSlab, schematic[12, 21, 11].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzSlab, schematic[12, 21, 12].Identifier);
        Assert.Equal(Minecraft.Blocks.StickyPiston, schematic[12, 21, 13].Identifier);
        Assert.Equal("east", schematic[12, 21, 13].Properties["facing"]);
        Assert.Equal("false", schematic[12, 21, 13].Properties["extended"]);
        Assert.Equal(Minecraft.Blocks.RedstoneBlock, schematic[13, 21, 13].Identifier);
        Assert.Equal(Minecraft.Blocks.Piston, schematic[15, 21, 13].Identifier);
        Assert.Equal("west", schematic[15, 21, 13].Properties["facing"]);
        Assert.Equal("false", schematic[15, 21, 13].Properties["extended"]);
        Assert.Equal(Minecraft.Blocks.RedstoneWire, schematic[11, 21, 13].Identifier);
        Assert.Equal("3", schematic[11, 21, 13].Properties["power"]);
        Assert.Equal(Minecraft.Blocks.Comparator, schematic[12, 20, 13].Identifier);
        Assert.Equal("east", schematic[12, 20, 13].Properties["facing"]);
        Assert.Equal("true", schematic[12, 20, 13].Properties["powered"]);
        var compAEntity = schematic.GetBlockEntity(12, 20, 13);
        Assert.NotNull(compAEntity);
        Assert.Equal(3, compAEntity!.Data["OutputSignal"]!.IntValue);
        Assert.Equal(Minecraft.Blocks.Comparator, schematic[15, 20, 13].Identifier);
        Assert.Equal("west", schematic[15, 20, 13].Properties["facing"]);
        Assert.Equal("false", schematic[15, 20, 13].Properties["powered"]);
        Assert.Equal(Minecraft.Blocks.RedstoneWallTorch, schematic[10, 20, 13].Identifier);
        Assert.Equal("west", schematic[10, 20, 13].Properties["facing"]);
        Assert.Equal("false", schematic[10, 20, 13].Properties["lit"]);

        // Silverfish tripwire + observer kept at minimal position (y = 23 above cobweb), 45s hopper clock (57 items), and dispenser firing wire
        Assert.Equal(Minecraft.Blocks.Tripwire, schematic[9, 23, 9].Identifier);
        Assert.Equal("false", schematic[9, 23, 9].Properties["powered"]);
        Assert.Equal(Minecraft.Blocks.Observer, schematic[9, 23, 10].Identifier);
        Assert.Equal("north", schematic[9, 23, 10].Properties["facing"]);
        Assert.Equal(Minecraft.Blocks.RedstoneWire, schematic[9, 20, 11].Identifier);
        Assert.Equal(Minecraft.Blocks.Hopper, schematic[13, 20, 13].Identifier);
        ItemStack timerStack = Assert.Single(schematic.GetItems(13, 20, 13));
        Assert.Equal(Minecraft.Items.Cobblestone, timerStack.Id);
        Assert.Equal(57, timerStack.Count);
        Assert.Equal(Minecraft.Blocks.Hopper, schematic[14, 20, 13].Identifier);
        Assert.Empty(schematic.GetItems(14, 20, 13));

        // Write to file
        string spongePath = Path.Combine(SchematicCreatorTests.TestOutputDirectory, $"{schematic.Metadata.Name}.schem");
        SchematicFile.Write(schematic, spongePath, SchematicFormat.SpongeV2);

        farm.LaboratoryType = SlimeLaboratoryType.Magma;
        schematic = farm.Build();
        Assert.Equal(Minecraft.Blocks.Hopper, schematic[9, 2, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.MagmaBlock, schematic[9, 2, 10].Identifier);
        Assert.Equal(Minecraft.Blocks.Crafter, schematic[9, 1, 9].Identifier);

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
        Assert.Equal(35, schematic.Height);
        Assert.Equal(19, schematic.Length);
        Assert.Equal(Minecraft.Blocks.Air, schematic[7, 20, 10].Identifier);

        IReadOnlyList<ItemStack> items = schematic.GetItems(9, 20, 10);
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
        IReadOnlyList<ItemStack> roundTripped = loaded.GetItems(9, 20, 10);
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
        Assert.Equal(38, schematic.Height);
        Assert.Equal(19, schematic.Length);

        // Chamber dispenser and connecting hopper line from PotionBrewer output
        Assert.Equal(Minecraft.Blocks.Dispenser, schematic[9, 20, 10].Identifier);
        Assert.Equal("north", schematic[9, 20, 10].Properties["facing"]);
        Assert.Empty(schematic.GetItems(9, 20, 10));

        for (int x = 6; x <= 8; x++)
        {
            Assert.Equal(Minecraft.Blocks.Hopper, schematic[x, 20, 10].Identifier);
            Assert.Equal("east", schematic[x, 20, 10].Properties["facing"]);
        }

        // PotionBrewer barrel, brewing stand (seeded Nether Wart), chest clearance, and rotated oozing droppers
        Assert.Equal(Minecraft.Blocks.Barrel, schematic[6, 21, 10].Identifier);
        Assert.Equal("east", schematic[6, 21, 10].Properties["facing"]);
        Assert.Equal(Minecraft.Blocks.Chest, schematic[6, 25, 10].Identifier);
        Assert.Equal(Minecraft.Blocks.Chest, schematic[6, 25, 11].Identifier);
        Assert.Equal(Minecraft.Blocks.Air, schematic[6, 26, 10].Identifier);
        Assert.Equal(Minecraft.Blocks.Air, schematic[6, 26, 11].Identifier);

        Assert.Equal(Minecraft.Blocks.BrewingStand, schematic[6, 23, 11].Identifier);
        ItemStack standIngredient = Assert.Single(schematic.GetItems(6, 23, 11));
        Assert.Equal(Minecraft.Items.NetherWart, standIngredient.Id);
        Assert.Equal((byte)3, standIngredient.Slot);

        Assert.All(schematic.GetItems(5, 25, 11), item => Assert.Equal(Minecraft.Items.SlimeBlock, item.Id));
        Assert.All(schematic.GetItems(4, 25, 11), item => Assert.Equal(Minecraft.Items.Gunpowder, item.Id));
        Assert.All(schematic.GetItems(3, 25, 11), item => Assert.Equal(Minecraft.Items.NetherWart, item.Id));
        Assert.All(schematic.GetItems(5, 36, 16), item => Assert.Equal(Minecraft.Items.Stone, item.Id));
        Assert.All(schematic.GetItems(4, 36, 16), item => Assert.Equal(Minecraft.Items.Gunpowder, item.Id));
        Assert.All(schematic.GetItems(3, 36, 16), item => Assert.Equal(Minecraft.Items.NetherWart, item.Id));
        Assert.Equal(6, schematic.Entities.Count(e => e.Id == Minecraft.Entities.ItemFrame));
        Assert.Equal(SlimeLaboratorySchematicCreator.DefaultAllayCount, schematic.Entities.Count(e => e.Id == Minecraft.Entities.Allay));

        if (laboratoryType == SlimeLaboratoryType.Tnt)
        {
            Assert.Equal(Minecraft.Blocks.Air, schematic[11, 26, 9].Identifier);
            Assert.Equal(Minecraft.Blocks.OakFenceGate, schematic[11, 27, 9].Identifier);
            Assert.Equal("true", schematic[11, 27, 9].Properties["open"]);
            Assert.Equal(Minecraft.Blocks.DioriteWall, schematic[11, 26, 10].Identifier);
            Assert.Equal(Minecraft.Blocks.Tnt, schematic[11, 33, 8].Identifier);
        }
        else
        {
            Assert.Equal(Minecraft.Blocks.MagmaBlock, schematic[9, 2, 10].Identifier);
            Assert.Equal(Minecraft.Blocks.QuartzBlock, schematic[11, 27, 9].Identifier);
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
        Assert.Throws<ArgumentException>(() =>
            new SlimeLaboratorySchematicCreator { LightBlockId = "   " }.Build());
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

        Assert.Equal(Minecraft.Blocks.QuartzSlab, emptyAllays[9, 26, 9].Identifier);
        Assert.Equal("top", emptyAllays[9, 26, 9].Properties["type"]);
        Assert.Equal(Minecraft.Blocks.Air, emptyAllays[9, 27, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzSlab, emptyAllays[9, 28, 9].Identifier);
        Assert.Equal("bottom", emptyAllays[9, 28, 9].Properties["type"]);
        Assert.Equal(Minecraft.Blocks.Dispenser, emptyAllays[8, 27, 9].Identifier);
        Assert.Equal(Minecraft.Items.WaterBucket, Assert.Single(emptyAllays.GetItems(8, 27, 9)).Id);
        Assert.Equal(Minecraft.Blocks.Dispenser, emptyAllays[9, 27, 10].Identifier);
        var infestationItems = emptyAllays.GetItems(9, 27, 10);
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
            Assert.Equal(27.2, e.Y);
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

        Assert.Equal(32, schematic.Height);
        Assert.Equal(Minecraft.Blocks.Dispenser, schematic[9, 20, 10].Identifier);
        Assert.Empty(schematic.GetItems(9, 20, 10));
        Assert.Empty(schematic.GetItems(9, 27, 10));
        Assert.Equal(Minecraft.Blocks.Air, schematic[8, 20, 10].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, schematic[6, 24, 6].Identifier);
        Assert.Equal(Minecraft.Blocks.Air, schematic[9, 24, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.OakFenceGate, schematic[9, 25, 9].Identifier);
        Assert.Equal("true", schematic[9, 25, 9].Properties["open"]);
        Assert.Equal(Minecraft.Blocks.Water, schematic[6, 25, 6].Identifier);
        Assert.Equal(Minecraft.Blocks.Water, schematic[12, 25, 12].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, schematic[5, 27, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, schematic[13, 27, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.Tripwire, schematic[9, 23, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.Observer, schematic[9, 23, 10].Identifier);
        Assert.Equal(Minecraft.Blocks.RedstoneWire, schematic[9, 22, 11].Identifier);
        Assert.Equal(57, Assert.Single(schematic.GetItems(13, 20, 13)).Count);
    }

    [Fact]
    public void Build_WithAutoCrafterDisabled_PlacesCollectingHopperAtBaseWithoutCrafterBasement()
    {
        var farm = new SlimeLaboratorySchematicCreator()
            .WithAutoCrafter(false);

        var schematic = farm.Build();

        Assert.Equal(36, schematic.Height);
        Assert.Equal(Minecraft.Blocks.Hopper, schematic[9, 0, 9].Identifier);
        Assert.Equal("down", schematic[9, 0, 9].Properties["facing"]);
        Assert.Equal(Minecraft.Blocks.Dispenser, schematic[9, 18, 10].Identifier);
        Assert.DoesNotContain(schematic.BlockEntities, be => be.IsCrafter);
    }

    [Fact]
    public void Build_WithCustomAndDisabledLightBlock_UpdatesBothChambersAndMagmaRadius()
    {
        var withLight = new SlimeLaboratorySchematicCreator()
            .WithLaboratoryType(SlimeLaboratoryType.Magma)
            .WithLightBlock(Minecraft.Blocks.SeaLantern)
            .Build();

        Assert.Equal(Minecraft.Blocks.SeaLantern, withLight[9, 3, 2].Identifier);
        Assert.Equal(Minecraft.Blocks.SeaLantern, withLight[5, 28, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.SeaLantern, withLight[13, 28, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.SeaLantern, withLight[9, 28, 5].Identifier);
        Assert.Equal(Minecraft.Blocks.SeaLantern, withLight[9, 28, 13].Identifier);
        Assert.Equal(Minecraft.Blocks.MagmaBlock, withLight[9, 2, 3].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, withLight[9, 2, 2].Identifier);

        var withoutLight = new SlimeLaboratorySchematicCreator()
            .WithLaboratoryType(SlimeLaboratoryType.Magma)
            .WithLightBlock(null)
            .Build();

        Assert.Equal(Minecraft.Blocks.MagmaBlock, withoutLight[9, 2, 2].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, withoutLight[5, 28, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, withoutLight[13, 28, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, withoutLight[9, 28, 5].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, withoutLight[9, 28, 13].Identifier);
    }
}
