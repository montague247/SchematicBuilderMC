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
        Assert.Equal(22, schematic.Width);
        Assert.Equal(38, schematic.Height);
        Assert.Equal(19, schematic.Length);
        Assert.True(farm.IncludeAutoCrafter);
        Assert.Equal(SlimeLaboratoryPotionMode.PotionBrewer, farm.PotionMode);
        Assert.Equal(SlimeLaboratoryPotionMode.PotionBrewer, farm.InfestationPotionMode);
        Assert.Equal(Minecraft.Blocks.Dispenser, schematic[12, 20, 10].Identifier);
        Assert.Equal("north", schematic[12, 20, 10].Properties["facing"]);
        Assert.Empty(schematic.GetItems(12, 20, 10));
        Assert.Equal(Minecraft.Blocks.Hopper, schematic[12, 2, 9].Identifier);
        Assert.Equal("down", schematic[12, 2, 9].Properties["facing"]);

        // Default auto-crafter basement below collecting hopper (12, 2, 9) -> Slime Blocks ejected west into barrel (11, 1, 9) -> hopper line (11, 0, 9..16) -> front double chest (11..12, 0, 17)
        Assert.Equal(Minecraft.Blocks.Crafter, schematic[12, 1, 9].Identifier);
        Assert.Equal("west_up", schematic[12, 1, 9].Properties["orientation"]);
        var mainCrafter = schematic.GetBlockEntity(12, 1, 9);
        Assert.NotNull(mainCrafter);
        Assert.Empty(mainCrafter!.GetDisabledSlots());
        Assert.Equal(Minecraft.Blocks.Barrel, schematic[11, 1, 9].Identifier);
        Assert.NotNull(schematic.GetBlockEntity(11, 1, 9));
        Assert.Equal(Minecraft.Blocks.QuartzBlock, schematic[12, 0, 9].Identifier);

        Assert.Equal(Minecraft.Blocks.Comparator, schematic[13, 1, 9].Identifier);
        Assert.Equal("west", schematic[13, 1, 9].Properties["facing"]);
        Assert.Equal("subtract", schematic[13, 1, 9].Properties["mode"]);
        Assert.Equal(Minecraft.Blocks.Comparator, schematic[13, 1, 10].Identifier);
        Assert.Equal("south", schematic[13, 1, 10].Properties["facing"]);
        Assert.Equal("compare", schematic[13, 1, 10].Properties["mode"]);
        Assert.Equal("true", schematic[13, 1, 10].Properties["powered"]);
        var refComparator = schematic.GetBlockEntity(13, 1, 10);
        Assert.NotNull(refComparator);
        Assert.Equal(8, refComparator!.Data["OutputSignal"]?.IntValue);
        Assert.Equal(Minecraft.Blocks.Crafter, schematic[13, 1, 11].Identifier);
        var refCrafter = schematic.GetBlockEntity(13, 1, 11);
        Assert.NotNull(refCrafter);
        Assert.Equal([0, 1, 2, 3, 4, 5, 6, 7], refCrafter!.GetDisabledSlots());

        Assert.Equal(Minecraft.Blocks.Repeater, schematic[14, 1, 9].Identifier);
        Assert.Equal("1", schematic[14, 1, 9].Properties["delay"]);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, schematic[15, 1, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.RedstoneWire, schematic[13, 1, 8].Identifier);
        Assert.Equal(Minecraft.Blocks.Repeater, schematic[12, 1, 8].Identifier);
        Assert.Equal("north", schematic[12, 1, 8].Properties["facing"]);
        Assert.Equal("1", schematic[12, 1, 8].Properties["delay"]);

        for (int z = 9; z <= 16; z++)
        {
            Assert.Equal(Minecraft.Blocks.Hopper, schematic[11, 0, z].Identifier);
            Assert.Equal("south", schematic[11, 0, z].Properties["facing"]);
        }

        Assert.Equal(Minecraft.Blocks.Chest, schematic[11, 0, 17].Identifier);
        Assert.Equal("right", schematic[11, 0, 17].Properties["type"]);
        Assert.Equal(Minecraft.Blocks.Chest, schematic[12, 0, 17].Identifier);
        Assert.Equal("left", schematic[12, 0, 17].Properties["type"]);
        Assert.Equal(Minecraft.Blocks.Air, schematic[11, 1, 17].Identifier);
        Assert.Equal(Minecraft.Blocks.Air, schematic[12, 1, 17].Identifier);

        // 7x7 quartz layer at y = 27 (baseY + 25), surrounded by 3-high quartz wall (y = 27..30), with VerdantFroglight in the 4 outer corners (not inside the chamber)
        Assert.Equal(Minecraft.Blocks.VerdantFroglight, schematic[8, 27, 5].Identifier);
        Assert.Equal(Minecraft.Blocks.VerdantFroglight, schematic[16, 27, 5].Identifier);
        Assert.Equal(Minecraft.Blocks.VerdantFroglight, schematic[8, 27, 13].Identifier);
        Assert.Equal(Minecraft.Blocks.VerdantFroglight, schematic[16, 27, 13].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, schematic[9, 27, 6].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, schematic[15, 27, 6].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, schematic[9, 27, 12].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, schematic[15, 27, 12].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, schematic[12, 27, 11].Identifier);
        Assert.Equal(Minecraft.Blocks.Air, schematic[12, 27, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.OakFenceGate, schematic[12, 28, 9].Identifier);
        Assert.Equal("true", schematic[12, 28, 9].Properties["open"]);
        Assert.Equal(Minecraft.Blocks.Water, schematic[9, 28, 6].Identifier);
        Assert.Equal("0", schematic[9, 28, 6].Properties["level"]);
        Assert.Equal(Minecraft.Blocks.Water, schematic[15, 28, 6].Identifier);
        Assert.Equal(Minecraft.Blocks.Water, schematic[9, 28, 12].Identifier);
        Assert.Equal(Minecraft.Blocks.Water, schematic[15, 28, 12].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, schematic[8, 27, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, schematic[8, 28, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, schematic[8, 30, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, schematic[16, 27, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, schematic[16, 28, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, schematic[16, 30, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, schematic[12, 28, 5].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, schematic[12, 30, 5].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, schematic[12, 28, 13].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, schematic[12, 30, 13].Identifier);
        Assert.Equal(Minecraft.Blocks.VerdantFroglight, schematic[12, 3, 2].Identifier);
        Assert.Equal(Minecraft.Blocks.VerdantFroglight, schematic[5, 3, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzSlab, schematic[12, 29, 9].Identifier);
        Assert.Equal("top", schematic[12, 29, 9].Properties["type"]);
        Assert.Equal(Minecraft.Blocks.OakFenceGate, schematic[12, 29, 8].Identifier);
        Assert.Equal("south", schematic[12, 29, 8].Properties["facing"]);
        Assert.Equal("true", schematic[12, 29, 8].Properties["open"]);
        Assert.Equal(Minecraft.Blocks.OakFenceGate, schematic[13, 29, 9].Identifier);
        Assert.Equal("west", schematic[13, 29, 9].Properties["facing"]);
        Assert.Equal("true", schematic[13, 29, 9].Properties["open"]);
        Assert.Equal(Minecraft.Blocks.Air, schematic[12, 29, 7].Identifier);
        Assert.Equal(Minecraft.Blocks.Air, schematic[12, 30, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzSlab, schematic[12, 31, 9].Identifier);
        Assert.Equal("bottom", schematic[12, 31, 9].Properties["type"]);
        Assert.Equal(Minecraft.Blocks.QuartzSlab, schematic[13, 30, 9].Identifier);
        Assert.Equal("top", schematic[13, 30, 9].Properties["type"]);
        Assert.Equal(Minecraft.Blocks.Air, schematic[11, 30, 8].Identifier);
        Assert.Equal(Minecraft.Blocks.Air, schematic[13, 30, 8].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzSlab, schematic[12, 30, 8].Identifier);
        Assert.Equal("top", schematic[12, 30, 8].Properties["type"]);
        Assert.Equal(Minecraft.Blocks.Air, schematic[12, 30, 7].Identifier);
        Assert.Equal(Minecraft.Blocks.Dispenser, schematic[11, 30, 9].Identifier);
        Assert.Equal("east", schematic[11, 30, 9].Properties["facing"]);
        var waterBucket = Assert.Single(schematic.GetItems(11, 30, 9));
        Assert.Equal(Minecraft.Items.WaterBucket, waterBucket.Id);
        Assert.Equal(1, waterBucket.Count);

        // Splash Potion of Infestation dispenser + default Infestation PotionBrewer connected above it
        Assert.Equal(Minecraft.Blocks.Dispenser, schematic[12, 30, 10].Identifier);
        Assert.Equal("north", schematic[12, 30, 10].Properties["facing"]);
        Assert.Empty(schematic.GetItems(12, 30, 10));
        Assert.Equal(Minecraft.Blocks.Hopper, schematic[12, 31, 10].Identifier);
        Assert.Equal("down", schematic[12, 31, 10].Properties["facing"]);
        Assert.Equal(Minecraft.Blocks.Hopper, schematic[12, 31, 13].Identifier);
        Assert.Equal("north", schematic[12, 31, 13].Properties["facing"]);
        Assert.Equal(Minecraft.Blocks.BrewingStand, schematic[9, 34, 16].Identifier);
        Assert.Single(schematic.GetItems(9, 34, 16));

        // Dual-clock Allay controller: button (2, 30, 9) gated by subtract comparator (3, 30, 9) so signal is only allowed
        // while both normal-piston hoppers ((2, 30, 11) and (6, 30, 4)) are empty
        Assert.Equal(Minecraft.Blocks.StoneButton, schematic[2, 30, 9].Identifier);
        Assert.Equal("floor", schematic[2, 30, 9].Properties["face"]);
        Assert.Equal(Minecraft.Blocks.Comparator, schematic[3, 30, 9].Identifier);
        Assert.Equal("west", schematic[3, 30, 9].Properties["facing"]);
        Assert.Equal("subtract", schematic[3, 30, 9].Properties["mode"]);
        Assert.Equal("false", schematic[3, 30, 9].Properties["powered"]);
        Assert.Equal(Minecraft.Blocks.Repeater, schematic[3, 30, 8].Identifier);
        Assert.Equal("north", schematic[3, 30, 8].Properties["facing"]);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, schematic[3, 30, 7].Identifier);
        Assert.Equal(Minecraft.Blocks.Repeater, schematic[0, 30, 10].Identifier);
        Assert.Equal("south", schematic[0, 30, 10].Properties["facing"]);
        Assert.Equal(Minecraft.Blocks.Repeater, schematic[2, 30, 7].Identifier);
        Assert.Equal("west", schematic[2, 30, 7].Properties["facing"]);
        Assert.Equal(Minecraft.Blocks.Repeater, schematic[5, 30, 2].Identifier);
        Assert.Equal("east", schematic[5, 30, 2].Properties["facing"]);
        Assert.Equal(Minecraft.Blocks.Repeater, schematic[3, 30, 6].Identifier);
        Assert.Equal("north", schematic[3, 30, 6].Properties["facing"]);
        Assert.Equal("up", schematic[4, 30, 9].Properties["north"]);
        Assert.Equal("up", schematic[4, 30, 9].Properties["south"]);
        Assert.Equal(Minecraft.Blocks.Repeater, schematic[5, 30, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.RedstoneWire, schematic[6, 30, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.Repeater, schematic[7, 30, 9].Identifier);

        // Potion clock (0..6, 30..31, 11): 38 items (15.2s) + raised damage-chamber wiring (Y = 30..31)
        Assert.Equal(38, Assert.Single(schematic.GetItems(3, 30, 11)).Count);
        Assert.Empty(schematic.GetItems(2, 30, 11));
        Assert.Equal(2, schematic.GetBlockEntity(4, 30, 11)!.Data["OutputSignal"]!.IntValue);
        Assert.Equal(Minecraft.Blocks.StickyPiston, schematic[4, 31, 11].Identifier);
        Assert.Equal("west", schematic[4, 31, 11].Properties["facing"]);
        Assert.Equal(Minecraft.Blocks.Piston, schematic[1, 31, 11].Identifier);
        Assert.Equal("east", schematic[1, 31, 11].Properties["facing"]);
        Assert.Equal(Minecraft.Blocks.RedstoneWallTorch, schematic[6, 30, 11].Identifier);
        Assert.Equal("false", schematic[6, 30, 11].Properties["lit"]);
        Assert.Equal(Minecraft.Blocks.RedstoneWire, schematic[8, 31, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzSlab, schematic[9, 30, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.RedstoneWire, schematic[9, 31, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.Repeater, schematic[10, 31, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, schematic[11, 31, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.Air, schematic[9, 29, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.RedstoneWire, schematic[8, 31, 11].Identifier);
        Assert.Equal(Minecraft.Blocks.RedstoneWire, schematic[9, 31, 11].Identifier);
        Assert.Equal(Minecraft.Blocks.RedstoneWire, schematic[10, 31, 11].Identifier);
        Assert.Equal(Minecraft.Blocks.RedstoneWire, schematic[10, 31, 10].Identifier);
        Assert.Equal(Minecraft.Blocks.Repeater, schematic[11, 31, 10].Identifier);
        Assert.Equal(Minecraft.Blocks.Air, schematic[9, 29, 11].Identifier);
        Assert.Equal(Minecraft.Blocks.Air, schematic[11, 29, 11].Identifier);

        // Damage water-retraction clock (6, 30..31, 2..8): 244 items (195.2s full cycle) and torch at (6, 30, 8)
        int damageItems = schematic.GetItems(6, 30, 5).Sum(item => item.Count);
        Assert.Equal(244, damageItems);
        Assert.Empty(schematic.GetItems(6, 30, 4));
        Assert.Equal(11, schematic.GetBlockEntity(6, 30, 6)!.Data["OutputSignal"]!.IntValue);
        Assert.Equal(Minecraft.Blocks.StickyPiston, schematic[6, 31, 6].Identifier);
        Assert.Equal("north", schematic[6, 31, 6].Properties["facing"]);
        Assert.Equal(Minecraft.Blocks.Piston, schematic[6, 31, 3].Identifier);
        Assert.Equal("south", schematic[6, 31, 3].Properties["facing"]);
        Assert.Equal(Minecraft.Blocks.RedstoneWallTorch, schematic[6, 30, 8].Identifier);
        Assert.Equal("south", schematic[6, 30, 8].Properties["facing"]);
        Assert.Equal("false", schematic[6, 30, 8].Properties["lit"]);
        Assert.Equal(Minecraft.Blocks.Air, schematic[7, 31, 8].Identifier);
        Assert.Equal(Minecraft.Blocks.Air, schematic[7, 30, 2].Identifier);

        Assert.Equal(Minecraft.Blocks.OakFenceGate, schematic[14, 27, 9].Identifier);
        Assert.Equal("true", schematic[14, 27, 9].Properties["open"]);
        var allays = schematic.Entities.Where(e => e.Id == Minecraft.Entities.Allay).ToList();
        Assert.Equal(24, allays.Count);
        Assert.All(allays, a =>
        {
            Assert.Equal(12.5, a.X);
            Assert.Equal(30.2, a.Y);
            Assert.Equal(9.5, a.Z);
            Assert.True(a.PersistenceRequired);
        });
        Assert.Equal(Minecraft.Blocks.Air, schematic[7, 27, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.Air, schematic[17, 27, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.Air, schematic[12, 28, 11].Identifier);
        Assert.Equal(Minecraft.Blocks.Air, schematic[9, 26, 10].Identifier);
        Assert.Equal(Minecraft.Blocks.Air, schematic[9, 26, 11].Identifier);
        Assert.Equal(Minecraft.Blocks.Glass, schematic[11, 26, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.Glass, schematic[12, 26, 10].Identifier);
        Assert.Equal(Minecraft.Blocks.Air, schematic[12, 26, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.Cobweb, schematic[12, 22, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, schematic[12, 23, 11].Identifier);
        Assert.Equal(Minecraft.Blocks.RedstoneWire, schematic[12, 22, 11].Identifier);
        Assert.Equal(Minecraft.Blocks.RedstoneWire, schematic[15, 22, 11].Identifier);
        Assert.Equal(Minecraft.Blocks.RedstoneWire, schematic[15, 22, 12].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzSlab, schematic[12, 21, 11].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzSlab, schematic[15, 21, 11].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzSlab, schematic[15, 21, 12].Identifier);
        Assert.Equal(Minecraft.Blocks.StickyPiston, schematic[15, 21, 13].Identifier);
        Assert.Equal("east", schematic[15, 21, 13].Properties["facing"]);
        Assert.Equal("false", schematic[15, 21, 13].Properties["extended"]);
        Assert.Equal(Minecraft.Blocks.RedstoneBlock, schematic[16, 21, 13].Identifier);
        Assert.Equal(Minecraft.Blocks.Piston, schematic[18, 21, 13].Identifier);
        Assert.Equal("west", schematic[18, 21, 13].Properties["facing"]);
        Assert.Equal("false", schematic[18, 21, 13].Properties["extended"]);
        Assert.Equal(Minecraft.Blocks.RedstoneWire, schematic[14, 21, 13].Identifier);
        Assert.Equal("3", schematic[14, 21, 13].Properties["power"]);
        Assert.Equal(Minecraft.Blocks.Comparator, schematic[15, 20, 13].Identifier);
        Assert.Equal("east", schematic[15, 20, 13].Properties["facing"]);
        Assert.Equal("true", schematic[15, 20, 13].Properties["powered"]);
        var compAEntity = schematic.GetBlockEntity(15, 20, 13);
        Assert.NotNull(compAEntity);
        Assert.Equal(3, compAEntity!.Data["OutputSignal"]!.IntValue);
        Assert.Equal(Minecraft.Blocks.Comparator, schematic[18, 20, 13].Identifier);
        Assert.Equal("west", schematic[18, 20, 13].Properties["facing"]);
        Assert.Equal("false", schematic[18, 20, 13].Properties["powered"]);
        Assert.Equal(Minecraft.Blocks.RedstoneWallTorch, schematic[13, 20, 13].Identifier);
        Assert.Equal("west", schematic[13, 20, 13].Properties["facing"]);
        Assert.Equal("false", schematic[13, 20, 13].Properties["lit"]);

        // Silverfish tripwire + observer kept at minimal position (y = 23 above cobweb), 45s hopper clock (57 items), and dispenser firing wire
        Assert.Equal(Minecraft.Blocks.Tripwire, schematic[12, 23, 9].Identifier);
        Assert.Equal("false", schematic[12, 23, 9].Properties["powered"]);
        Assert.Equal(Minecraft.Blocks.Observer, schematic[12, 23, 10].Identifier);
        Assert.Equal("north", schematic[12, 23, 10].Properties["facing"]);
        Assert.Equal(Minecraft.Blocks.RedstoneWire, schematic[12, 20, 11].Identifier);
        Assert.Equal(Minecraft.Blocks.Hopper, schematic[16, 20, 13].Identifier);
        ItemStack timerStack = Assert.Single(schematic.GetItems(16, 20, 13));
        Assert.Equal(Minecraft.Items.Cobblestone, timerStack.Id);
        Assert.Equal(57, timerStack.Count);
        Assert.Equal(Minecraft.Blocks.Hopper, schematic[17, 20, 13].Identifier);
        Assert.Empty(schematic.GetItems(17, 20, 13));

        // Write to file
        string spongePath = Path.Combine(SchematicCreatorTests.TestOutputDirectory, $"{schematic.Metadata.Name}.schem");
        SchematicFile.Write(schematic, spongePath, SchematicFormat.SpongeV2);

        farm.LaboratoryType = SlimeLaboratoryType.Magma;
        schematic = farm.Build();
        Assert.Equal(Minecraft.Blocks.Hopper, schematic[12, 2, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.MagmaBlock, schematic[12, 2, 10].Identifier);
        Assert.Equal(Minecraft.Blocks.Crafter, schematic[12, 1, 9].Identifier);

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

        Assert.Equal(22, schematic.Width);
        Assert.Equal(35, schematic.Height);
        Assert.Equal(19, schematic.Length);
        Assert.Equal(Minecraft.Blocks.Air, schematic[10, 20, 10].Identifier);

        IReadOnlyList<ItemStack> items = schematic.GetItems(12, 20, 10);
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
        IReadOnlyList<ItemStack> roundTripped = loaded.GetItems(12, 20, 10);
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

        Assert.Equal(22, schematic.Width);
        Assert.Equal(38, schematic.Height);
        Assert.Equal(19, schematic.Length);

        // Chamber dispenser and connecting hopper line from PotionBrewer output
        Assert.Equal(Minecraft.Blocks.Dispenser, schematic[12, 20, 10].Identifier);
        Assert.Equal("north", schematic[12, 20, 10].Properties["facing"]);
        Assert.Empty(schematic.GetItems(12, 20, 10));

        for (int x = 9; x <= 11; x++)
        {
            Assert.Equal(Minecraft.Blocks.Hopper, schematic[x, 20, 10].Identifier);
            Assert.Equal("east", schematic[x, 20, 10].Properties["facing"]);
        }

        // PotionBrewer barrel, brewing stand (seeded Nether Wart), chest clearance, and rotated oozing droppers
        Assert.Equal(Minecraft.Blocks.Barrel, schematic[9, 21, 10].Identifier);
        Assert.Equal("east", schematic[9, 21, 10].Properties["facing"]);
        Assert.Equal(Minecraft.Blocks.Chest, schematic[9, 25, 10].Identifier);
        Assert.Equal(Minecraft.Blocks.Chest, schematic[9, 25, 11].Identifier);
        Assert.Equal(Minecraft.Blocks.Air, schematic[9, 26, 10].Identifier);
        Assert.Equal(Minecraft.Blocks.Air, schematic[9, 26, 11].Identifier);

        Assert.Equal(Minecraft.Blocks.BrewingStand, schematic[9, 23, 11].Identifier);
        ItemStack standIngredient = Assert.Single(schematic.GetItems(9, 23, 11));
        Assert.Equal(Minecraft.Items.NetherWart, standIngredient.Id);
        Assert.Equal((byte)3, standIngredient.Slot);

        Assert.All(schematic.GetItems(8, 25, 11), item => Assert.Equal(Minecraft.Items.SlimeBlock, item.Id));
        Assert.All(schematic.GetItems(7, 25, 11), item => Assert.Equal(Minecraft.Items.Gunpowder, item.Id));
        Assert.All(schematic.GetItems(6, 25, 11), item => Assert.Equal(Minecraft.Items.NetherWart, item.Id));
        Assert.All(schematic.GetItems(8, 36, 16), item => Assert.Equal(Minecraft.Items.Stone, item.Id));
        Assert.All(schematic.GetItems(7, 36, 16), item => Assert.Equal(Minecraft.Items.Gunpowder, item.Id));
        Assert.All(schematic.GetItems(6, 36, 16), item => Assert.Equal(Minecraft.Items.NetherWart, item.Id));
        Assert.Equal(6, schematic.Entities.Count(e => e.Id == Minecraft.Entities.ItemFrame));
        Assert.Equal(SlimeLaboratorySchematicCreator.DefaultAllayCount, schematic.Entities.Count(e => e.Id == Minecraft.Entities.Allay));

        if (laboratoryType == SlimeLaboratoryType.Tnt)
        {
            Assert.Equal(Minecraft.Blocks.Air, schematic[14, 26, 9].Identifier);
            Assert.Equal(Minecraft.Blocks.OakFenceGate, schematic[14, 27, 9].Identifier);
            Assert.Equal("true", schematic[14, 27, 9].Properties["open"]);
            Assert.Equal(Minecraft.Blocks.DioriteWall, schematic[14, 26, 10].Identifier);
            Assert.Equal(Minecraft.Blocks.Tnt, schematic[14, 33, 8].Identifier);
        }
        else
        {
            Assert.Equal(Minecraft.Blocks.MagmaBlock, schematic[12, 2, 10].Identifier);
            Assert.Equal(Minecraft.Blocks.QuartzBlock, schematic[14, 27, 9].Identifier);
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
            new SlimeLaboratorySchematicCreator { InfestationDelay = TimeSpan.Zero }.Build());
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new SlimeLaboratorySchematicCreator { InfestationDelay = TimeSpan.FromSeconds(129) }.Build());
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new SlimeLaboratorySchematicCreator { InfestationEffectDuration = TimeSpan.FromSeconds(242) }.Build());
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

        Assert.Equal(Minecraft.Blocks.QuartzSlab, emptyAllays[12, 26, 9].Identifier);
        Assert.Equal("top", emptyAllays[12, 26, 9].Properties["type"]);
        Assert.Equal(Minecraft.Blocks.Air, emptyAllays[12, 27, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzSlab, emptyAllays[12, 28, 9].Identifier);
        Assert.Equal("bottom", emptyAllays[12, 28, 9].Properties["type"]);
        Assert.Equal(Minecraft.Blocks.Dispenser, emptyAllays[11, 27, 9].Identifier);
        Assert.Equal(Minecraft.Items.WaterBucket, Assert.Single(emptyAllays.GetItems(11, 27, 9)).Id);
        Assert.Equal(Minecraft.Blocks.Dispenser, emptyAllays[12, 27, 10].Identifier);
        var infestationItems = emptyAllays.GetItems(12, 27, 10);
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
            Assert.Equal(12.5, e.X);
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
        Assert.Equal(Minecraft.Blocks.Dispenser, schematic[12, 20, 10].Identifier);
        Assert.Empty(schematic.GetItems(12, 20, 10));
        Assert.Empty(schematic.GetItems(12, 27, 10));
        Assert.Equal(Minecraft.Blocks.Air, schematic[11, 20, 10].Identifier);
        Assert.Equal(Minecraft.Blocks.VerdantFroglight, schematic[8, 24, 5].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, schematic[9, 24, 6].Identifier);
        Assert.Equal(Minecraft.Blocks.Air, schematic[12, 24, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.OakFenceGate, schematic[12, 25, 9].Identifier);
        Assert.Equal("true", schematic[12, 25, 9].Properties["open"]);
        Assert.Equal(Minecraft.Blocks.Water, schematic[9, 25, 6].Identifier);
        Assert.Equal(Minecraft.Blocks.Water, schematic[15, 25, 12].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, schematic[8, 27, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, schematic[16, 27, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.Tripwire, schematic[12, 23, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.Observer, schematic[12, 23, 10].Identifier);
        Assert.Equal(Minecraft.Blocks.RedstoneWire, schematic[12, 22, 11].Identifier);
        Assert.Equal(57, Assert.Single(schematic.GetItems(16, 20, 13)).Count);
    }

    [Fact]
    public void Build_WithAutoCrafterDisabled_PlacesCollectingHopperAtBaseWithoutCrafterBasement()
    {
        var farm = new SlimeLaboratorySchematicCreator()
            .WithAutoCrafter(false);

        var schematic = farm.Build();

        Assert.Equal(36, schematic.Height);
        Assert.Equal(Minecraft.Blocks.Hopper, schematic[12, 0, 9].Identifier);
        Assert.Equal("down", schematic[12, 0, 9].Properties["facing"]);
        Assert.Equal(Minecraft.Blocks.Dispenser, schematic[12, 18, 10].Identifier);
        Assert.DoesNotContain(schematic.BlockEntities, be => be.IsCrafter);
    }

    [Fact]
    public void Build_WithCustomAndDisabledLightBlock_UpdatesBothChambersAndMagmaRadius()
    {
        var withLight = new SlimeLaboratorySchematicCreator()
            .WithLaboratoryType(SlimeLaboratoryType.Magma)
            .WithLightBlock(Minecraft.Blocks.SeaLantern)
            .Build();

        Assert.Equal(Minecraft.Blocks.SeaLantern, withLight[12, 3, 2].Identifier);
        Assert.Equal(Minecraft.Blocks.SeaLantern, withLight[8, 27, 5].Identifier);
        Assert.Equal(Minecraft.Blocks.SeaLantern, withLight[16, 27, 5].Identifier);
        Assert.Equal(Minecraft.Blocks.SeaLantern, withLight[8, 27, 13].Identifier);
        Assert.Equal(Minecraft.Blocks.SeaLantern, withLight[16, 27, 13].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, withLight[9, 27, 6].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, withLight[15, 27, 6].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, withLight[9, 27, 12].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, withLight[15, 27, 12].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, withLight[12, 27, 6].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, withLight[8, 28, 9].Identifier);
        Assert.Equal(Minecraft.Blocks.MagmaBlock, withLight[12, 2, 3].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, withLight[12, 2, 2].Identifier);

        var withoutLight = new SlimeLaboratorySchematicCreator()
            .WithLaboratoryType(SlimeLaboratoryType.Magma)
            .WithLightBlock(null)
            .Build();

        Assert.Equal(Minecraft.Blocks.MagmaBlock, withoutLight[12, 2, 2].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, withoutLight[8, 27, 5].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, withoutLight[16, 27, 5].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, withoutLight[8, 27, 13].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, withoutLight[16, 27, 13].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, withoutLight[9, 27, 6].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, withoutLight[15, 27, 6].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, withoutLight[9, 27, 12].Identifier);
        Assert.Equal(Minecraft.Blocks.QuartzBlock, withoutLight[15, 27, 12].Identifier);
    }
}
