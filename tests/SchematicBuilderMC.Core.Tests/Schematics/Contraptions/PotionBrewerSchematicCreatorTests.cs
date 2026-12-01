using SchematicBuilderMC.Builder;
using SchematicBuilderMC.Enums;
using SchematicBuilderMC.Extensions;
using SchematicBuilderMC.IO;
using SchematicBuilderMC.Models;
using SchematicBuilderMC.Registries;
using SchematicBuilderMC.Schematics.Contraptions;

namespace SchematicBuilderMC.Core.Tests.Schematics.Contraptions;

public sealed class PotionBrewerSchematicCreatorTests
{
    [Fact]
    public void Build_Default_ProducesNamedPotionBrewerWithExpectedLayoutAndFilter()
    {
        var creator = new PotionBrewerSchematicCreator();
        var schematic = creator.Build();

        Assert.Equal("Potion Brewer", schematic.Metadata.Name);
        Assert.Equal(7, schematic.Width);
        Assert.Equal(7, schematic.Height);
        Assert.Equal(2, schematic.Length);
        Assert.Equal(creator.Width, schematic.Width);
        Assert.Equal(creator.Height, schematic.Height);
        Assert.Equal(creator.Length, schematic.Length);

        // Key functional blocks in canonical West-facing layout
        Assert.Equal(Minecraft.Blocks.BrewingStand, schematic[1, 3, 0].Identifier);
        Assert.Equal(Minecraft.Blocks.Barrel, schematic[1, 1, 1].Identifier);
        Assert.Equal("west", schematic[1, 1, 1].Properties["facing"]);
        Assert.Equal(Minecraft.Blocks.Dispenser, schematic[2, 4, 1].Identifier);
        Assert.Equal("west", schematic[2, 4, 1].Properties["facing"]);
        Assert.Equal(Minecraft.Blocks.OxidizedCopperTrapdoor, schematic[0, 4, 1].Identifier);
        Assert.Equal("west", schematic[0, 4, 1].Properties["facing"]);
        Assert.Equal("bottom", schematic[0, 4, 1].Properties["half"]);
        Assert.Equal("true", schematic[0, 4, 1].Properties["open"]);
        Assert.Equal("false", schematic[0, 4, 1].Properties["waterlogged"]);
        Assert.Equal(Minecraft.Blocks.OxidizedCopperTrapdoor, schematic[1, 4, 1].Identifier);
        Assert.Equal("north", schematic[1, 4, 1].Properties["facing"]);
        Assert.Equal("true", schematic[1, 4, 1].Properties["waterlogged"]);
        Assert.Equal("true", schematic[1, 4, 1].Properties["open"]);
        Assert.Equal(Minecraft.Blocks.OxidizedCutCopperStairs, schematic[4, 4, 0].Identifier);
        Assert.Equal("top", schematic[4, 4, 0].Properties["half"]);
        Assert.Equal(Minecraft.Blocks.Lever, schematic[5, 0, 1].Identifier);
        Assert.Equal("false", schematic[5, 0, 1].Properties["powered"]);
        Assert.Equal(Minecraft.Blocks.Chest, schematic[1, 5, 0].Identifier);
        Assert.Equal("right", schematic[1, 5, 0].Properties["type"]);
        Assert.Equal(Minecraft.Blocks.Chest, schematic[1, 5, 1].Identifier);
        Assert.Equal("left", schematic[1, 5, 1].Properties["type"]);

        // 5 ingredient droppers (2..6, 5, 0) and 5 transport hoppers (2..6, 5, 1)
        for (int x = 2; x <= 6; x++)
        {
            Assert.Equal(Minecraft.Blocks.Dropper, schematic[x, 5, 0].Identifier);
            Assert.Equal("south", schematic[x, 5, 0].Properties["facing"]);
            Assert.Equal(Minecraft.Blocks.Hopper, schematic[x, 5, 1].Identifier);
            Assert.Equal("west", schematic[x, 5, 1].Properties["facing"]);
        }

        // Top ingredient filter hopper (1, 4, 0): 19 + 1 + 1 + 1 paper items in slots 1..4
        var filterItems = schematic.GetItems(1, 4, 0);
        Assert.Equal(4, filterItems.Count);
        Assert.All(filterItems, item => Assert.Equal(Minecraft.Items.Paper, item.Id));
        Assert.Equal(19, filterItems.Single(i => i.Slot == 1).Count);
        Assert.Equal(1, filterItems.Single(i => i.Slot == 2).Count);
        Assert.Equal(1, filterItems.Single(i => i.Slot == 3).Count);
        Assert.Equal(1, filterItems.Single(i => i.Slot == 4).Count);

        // 1 brewing stand + 1 barrel + 1 dispenser + 2 chest halves + 5 droppers + 11 hoppers = 21 block entities
        Assert.Equal(21, schematic.BlockEntities.Count);
        //Assert.Empty(schematic.Entities);

        string spongePath = Path.Combine(SchematicCreatorTests.TestOutputDirectory, $"PotionBrewer_{creator.Recipe}.schem");
        SchematicFile.Write(schematic, spongePath, SchematicFormat.SpongeV2);
        var loaded = SchematicFile.Read(spongePath, SchematicFormat.SpongeV2);
        Assert.Equal("Potion Brewer", loaded.Metadata.Name);
        Assert.Equal(schematic.Width, loaded.Width);
        Assert.Equal(schematic.Height, loaded.Height);
        Assert.Equal(schematic.Length, loaded.Length);
        Assert.Equal(4, loaded.GetItems(1, 4, 0).Count);

        creator.Recipe = "oozing";
        schematic = creator.Build();

        spongePath = Path.Combine(SchematicCreatorTests.TestOutputDirectory, $"PotionBrewer_{creator.Recipe}.schem");
        SchematicFile.Write(schematic, spongePath, SchematicFormat.SpongeV2);
    }

    [Theory]
    [InlineData(Direction.West, 7, 2, "west")]
    [InlineData(Direction.North, 2, 7, "north")]
    [InlineData(Direction.East, 7, 2, "east")]
    [InlineData(Direction.South, 2, 7, "south")]
    public void Build_SupportsAllHorizontalFacings(Direction facing, int expectedWidth, int expectedLength, string expectedBarrelFacing)
    {
        var creator = new PotionBrewerSchematicCreator
        {
            Facing = facing
        };
        var schematic = creator.Build();

        Assert.Equal(expectedWidth, creator.Width);
        Assert.Equal(7, creator.Height);
        Assert.Equal(expectedLength, creator.Length);
        Assert.Equal(expectedWidth, schematic.Width);
        Assert.Equal(7, schematic.Height);
        Assert.Equal(expectedLength, schematic.Length);

        bool foundBarrel = false;
        bool foundBrewingStand = false;
        int dryTrapdoorCount = 0;
        int waterloggedTrapdoorCount = 0;
        for (int x = 0; x < schematic.Width; x++)
        {
            for (int y = 0; y < schematic.Height; y++)
            {
                for (int z = 0; z < schematic.Length; z++)
                {
                    var block = schematic[x, y, z];
                    if (block.Identifier == Minecraft.Blocks.Barrel)
                    {
                        Assert.Equal(expectedBarrelFacing, block.Properties["facing"]);
                        foundBarrel = true;
                    }
                    else if (block.Identifier == Minecraft.Blocks.BrewingStand)
                    {
                        foundBrewingStand = true;
                    }
                    else if (block.Identifier == Minecraft.Blocks.OxidizedCopperTrapdoor)
                    {
                        if (block.Properties["waterlogged"] == "true")
                        {
                            waterloggedTrapdoorCount++;
                        }
                        else
                        {
                            Assert.Equal(expectedBarrelFacing, block.Properties["facing"]);
                            Assert.Equal("true", block.Properties["open"]);
                            dryTrapdoorCount++;
                        }
                    }
                }
            }
        }

        Assert.True(foundBarrel);
        Assert.True(foundBrewingStand);
        Assert.Equal(1, waterloggedTrapdoorCount);
        Assert.Equal(1, dryTrapdoorCount);
    }

    [Fact]
    public void PlaceAndFluentExtension_SupportCustomMaterialsAndInventories()
    {
        var creator = new PotionBrewerSchematicCreator
        {
            CircuitBlock = Minecraft.Blocks.SmoothStone,
            StairBlock = Minecraft.Blocks.StoneBrickStairs,
            TrapdoorBlock = Minecraft.Blocks.SpruceTrapdoor,
            Powered = true,
            FilterItemId = Minecraft.Items.Stick,
            InputItems = [new ItemStack(Minecraft.Items.GlassBottle, count: 64, slot: 0), new ItemStack(Minecraft.Items.GlassBottle, count: 32, slot: 30)],
            OutputItems = [new ItemStack(Minecraft.Items.Potion, count: 1, slot: 2)],
            FuelItems = [new ItemStack(Minecraft.Items.BlazePowder, count: 64, slot: 0)],
            BottleItems = [new ItemStack(Minecraft.Items.GlassBottle, count: 64, slot: 0)],
            BrewingStandItems = [new ItemStack(Minecraft.Items.BlazePowder, count: 64, slot: 4)]
        }.WithIngredients(Minecraft.Items.NetherWart, Minecraft.Items.Gunpowder, Minecraft.Items.Redstone);

        var schematic = SchematicBuilder.Create(11, 10, 5)
            .Create(creator, startX: 2, startY: 1, startZ: 2)
            .Build();

        Assert.Equal(Minecraft.Blocks.SmoothStone, schematic[3, 1, 2].Identifier);
        Assert.Equal(Minecraft.Blocks.StoneBrickStairs, schematic[6, 5, 2].Identifier);
        Assert.Equal(Minecraft.Blocks.SpruceTrapdoor, schematic[2, 5, 3].Identifier);
        Assert.Equal("false", schematic[2, 5, 3].Properties["waterlogged"]);
        Assert.Equal(Minecraft.Blocks.SpruceTrapdoor, schematic[3, 5, 3].Identifier);
        Assert.Equal("true", schematic[3, 5, 3].Properties["waterlogged"]);
        Assert.Equal("true", schematic[7, 1, 3].Properties["powered"]);

        Assert.All(schematic.GetItems(3, 5, 2), item => Assert.Equal(Minecraft.Items.Stick, item.Id));
        Assert.Equal(Minecraft.Items.GlassBottle, schematic.GetItems(3, 6, 2)[0].Id);
        Assert.Equal(Minecraft.Items.GlassBottle, schematic.GetItems(3, 6, 3)[0].Id);
        Assert.Equal(Minecraft.Items.Potion, schematic.GetItems(3, 2, 3)[0].Id);
        Assert.Equal(Minecraft.Items.BlazePowder, schematic.GetItems(3, 4, 3)[0].Id);
        Assert.Equal(Minecraft.Items.GlassBottle, schematic.GetItems(4, 5, 3)[0].Id);
        Assert.Equal(Minecraft.Items.BlazePowder, schematic.GetItems(3, 4, 2)[0].Id);

        Assert.Equal(9, schematic.GetItems(4, 6, 2).Count);
        Assert.All(schematic.GetItems(4, 6, 2), item => Assert.Equal(Minecraft.Items.NetherWart, item.Id));
        Assert.All(schematic.GetItems(5, 6, 2), item => Assert.Equal(Minecraft.Items.Gunpowder, item.Id));
        Assert.All(schematic.GetItems(6, 6, 2), item => Assert.Equal(Minecraft.Items.Redstone, item.Id));
        Assert.Empty(schematic.GetItems(7, 6, 2));
        Assert.Empty(schematic.GetItems(8, 6, 2));
        Assert.Empty(schematic.Entities);
    }

    [Fact]
    public void Build_WithRotation_RotatesDimensions()
    {
        var rotated = new PotionBrewerSchematicCreator()
            .WithRotation(Rotation.Clockwise90)
            .Build();

        Assert.Equal("Potion Brewer", rotated.Metadata.Name);
        Assert.Equal(2, rotated.Width);
        Assert.Equal(7, rotated.Height);
        Assert.Equal(7, rotated.Length);
    }

    [Fact]
    public void Build_InvalidArguments_ThrowsExpectedExceptions()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new PotionBrewerSchematicCreator { Facing = Direction.Up }.Build());
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new PotionBrewerSchematicCreator { InputItems = [new ItemStack(Minecraft.Items.GlassBottle, count: 1, slot: 54)] }.Build());
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new PotionBrewerSchematicCreator { OutputItems = [new ItemStack(Minecraft.Items.Potion, count: 1, slot: 27)] }.Build());
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new PotionBrewerSchematicCreator { FuelItems = [new ItemStack(Minecraft.Items.BlazePowder, count: 1, slot: 5)] }.Build());
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new PotionBrewerSchematicCreator { BottleItems = [new ItemStack(Minecraft.Items.GlassBottle, count: 1, slot: 9)] }.Build());
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new PotionBrewerSchematicCreator { BrewingStandItems = [new ItemStack(Minecraft.Items.BlazePowder, count: 65, slot: 4)] }.Build());
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new PotionBrewerSchematicCreator().WithIngredients("a", "b", "c", "d", "e", "f"));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new PotionBrewerSchematicCreator { DropperItems = [[new ItemStack(Minecraft.Items.NetherWart, count: 1, slot: 9)]] }.Build());
        Assert.Throws<ArgumentException>(() =>
            new PotionBrewerSchematicCreator { Recipe = Minecraft.Recipes.Ids.Hopper }.Build());
        Assert.Throws<KeyNotFoundException>(() =>
            new PotionBrewerSchematicCreator { Recipe = "nonexistent_potion_xyz" }.Build());
        Assert.Throws<KeyNotFoundException>(() =>
            new PotionBrewerSchematicCreator { Recipe = "infested", PotionItemId = Minecraft.Items.Diamond }.Build());
        Assert.Throws<InvalidOperationException>(() =>
            new PotionBrewerSchematicCreator { Recipe = "strong_harming", PotionItemId = Minecraft.Items.LingeringPotion }.Build());
    }

    [Fact]
    public void Build_WithBrewingRecipeId_PopulatesDroppersFromRecipeRegistry()
    {
        var creator = new PotionBrewerSchematicCreator
        {
            Recipe = Minecraft.Recipes.Ids.BrewingPotionInfestedGunpowder
        };

        Assert.Equal(
            [Minecraft.Items.Stone, Minecraft.Items.Gunpowder, Minecraft.Items.NetherWart],
            creator.GetResolvedIngredients());

        var schematic = creator.Build();

        var brewingStandItems = schematic.GetItems(1, 3, 0);
        ItemStack standIngredient = Assert.Single(brewingStandItems);
        Assert.Equal(Minecraft.Items.NetherWart, standIngredient.Id);
        Assert.Equal(1, standIngredient.Count);
        Assert.Equal((byte)3, standIngredient.Slot);

        Assert.All(schematic.GetItems(2, 5, 0), item => Assert.Equal(Minecraft.Items.Stone, item.Id));
        Assert.Equal(9, schematic.GetItems(2, 5, 0).Count);
        Assert.All(schematic.GetItems(3, 5, 0), item => Assert.Equal(Minecraft.Items.Gunpowder, item.Id));
        Assert.Equal(9, schematic.GetItems(3, 5, 0).Count);
        Assert.All(schematic.GetItems(4, 5, 0), item => Assert.Equal(Minecraft.Items.NetherWart, item.Id));
        Assert.Equal(9, schematic.GetItems(4, 5, 0).Count);
        Assert.Empty(schematic.GetItems(5, 5, 0));
        Assert.Empty(schematic.GetItems(6, 5, 0));
        Assert.Contains("minecraft:brewing/potion_infested_gunpowder", schematic.Metadata.Description);

        Assert.Equal(3, schematic.Entities.Count);
        string[] expected = [Minecraft.Items.Stone, Minecraft.Items.Gunpowder, Minecraft.Items.NetherWart];
        for (int i = 0; i < expected.Length; i++)
        {
            Entity frame = schematic.Entities[i];
            Assert.True(frame.IsItemFrame);
            Assert.Equal(i + 2.5, frame.X, precision: 5);
            Assert.Equal(6.03125, frame.Y, precision: 5);
            Assert.Equal(1.5, frame.Z, precision: 5);
            var (frameFacing, item, _, _, _, _) = frame.GetItemFrameData();
            Assert.Equal(Direction.Up, frameFacing);
            Assert.NotNull(item);
            Assert.Equal(expected[i], item.Id);
        }
    }

    [Fact]
    public void Build_WithTargetPotionAndContainerType_PopulatesFull5StepChain()
    {
        var creator = new PotionBrewerSchematicCreator()
            .WithRecipe("strong_harming", Minecraft.Items.SplashPotion);

        Assert.Equal(
            [
                Minecraft.Items.GlisteringMelonSlice,
                Minecraft.Items.FermentedSpiderEye,
                Minecraft.Items.GlowstoneDust,
                Minecraft.Items.Gunpowder,
                Minecraft.Items.NetherWart
            ],
            creator.GetResolvedIngredients());

        var schematic = creator.Build();

        ItemStack standIngredient = Assert.Single(schematic.GetItems(1, 3, 0));
        Assert.Equal(Minecraft.Items.NetherWart, standIngredient.Id);
        Assert.Equal(1, standIngredient.Count);
        Assert.Equal((byte)3, standIngredient.Slot);

        Assert.All(schematic.GetItems(2, 5, 0), item => Assert.Equal(Minecraft.Items.GlisteringMelonSlice, item.Id));
        Assert.All(schematic.GetItems(3, 5, 0), item => Assert.Equal(Minecraft.Items.FermentedSpiderEye, item.Id));
        Assert.All(schematic.GetItems(4, 5, 0), item => Assert.Equal(Minecraft.Items.GlowstoneDust, item.Id));
        Assert.All(schematic.GetItems(5, 5, 0), item => Assert.Equal(Minecraft.Items.Gunpowder, item.Id));
        Assert.All(schematic.GetItems(6, 5, 0), item => Assert.Equal(Minecraft.Items.NetherWart, item.Id));
        Assert.Equal(5, schematic.Entities.Count);
        Assert.Equal(
            [
                Minecraft.Items.GlisteringMelonSlice,
                Minecraft.Items.FermentedSpiderEye,
                Minecraft.Items.GlowstoneDust,
                Minecraft.Items.Gunpowder,
                Minecraft.Items.NetherWart
            ],
            schematic.Entities.Select(e => e.GetItemFrameData().Item!.Id));
    }

    [Fact]
    public void WithRecipe_FromMinecraftRecipeAndPotionItemOverride_ResolvesExpectedIngredients()
    {
        var baseRecipe = Minecraft.Recipes.GetById(Minecraft.Recipes.Ids.BrewingPotionAwkwardStone);
        var creator = new PotionBrewerSchematicCreator().WithRecipe(baseRecipe, Minecraft.Items.SplashPotion);

        Assert.Equal(
            [Minecraft.Items.Stone, Minecraft.Items.Gunpowder, Minecraft.Items.NetherWart],
            creator.GetResolvedIngredients());

        var weakness = new PotionBrewerSchematicCreator
        {
            Recipe = "long_weakness",
            PotionItemId = null
        };

        var schematic = weakness.Build();
        ItemStack weaknessStandIngredient = Assert.Single(schematic.GetItems(1, 3, 0));
        Assert.Equal(Minecraft.Items.FermentedSpiderEye, weaknessStandIngredient.Id);
        Assert.Equal(1, weaknessStandIngredient.Count);
        Assert.Equal((byte)3, weaknessStandIngredient.Slot);
        Assert.All(schematic.GetItems(2, 5, 0), item => Assert.Equal(Minecraft.Items.Redstone, item.Id));
        Assert.All(schematic.GetItems(3, 5, 0), item => Assert.Equal(Minecraft.Items.FermentedSpiderEye, item.Id));
        Assert.Empty(schematic.GetItems(4, 5, 0));
    }

    [Fact]
    public void Build_WithRecipeAndExistingBrewingStandItems_PreservesOtherSlotsAndRespectsExplicitSlot3()
    {
        var withFuelOnly = new PotionBrewerSchematicCreator
        {
            Recipe = Minecraft.Recipes.Ids.BrewingPotionInfestedGunpowder,
            BrewingStandItems = [new ItemStack(Minecraft.Items.BlazePowder, count: 64, slot: 4)]
        }.Build();

        var itemsWithFuel = withFuelOnly.GetItems(1, 3, 0);
        Assert.Equal(2, itemsWithFuel.Count);
        Assert.Contains(itemsWithFuel, i => i.Slot == 4 && i.Id == Minecraft.Items.BlazePowder && i.Count == 64);
        Assert.Contains(itemsWithFuel, i => i.Slot == 3 && i.Id == Minecraft.Items.NetherWart && i.Count == 1);

        var withExplicitSlot3 = new PotionBrewerSchematicCreator
        {
            Recipe = Minecraft.Recipes.Ids.BrewingPotionInfestedGunpowder,
            BrewingStandItems = [new ItemStack(Minecraft.Items.Stone, count: 2, slot: 3)]
        }.Build();

        ItemStack explicitItem = Assert.Single(withExplicitSlot3.GetItems(1, 3, 0));
        Assert.Equal(Minecraft.Items.Stone, explicitItem.Id);
        Assert.Equal(2, explicitItem.Count);
        Assert.Equal((byte)3, explicitItem.Slot);
    }

    [Fact]
    public void Build_WithToItemStacksAndFluentFuelBottles_PopulatesFuelAndBottleContainers()
    {
        var usingExtension = new PotionBrewerSchematicCreator
        {
            FuelItems = Minecraft.Items.BlazePowder.ToItemStacks(stackCount: 4, count: 64),
            BottleItems = Minecraft.Items.GlassBottle.ToItemStacks(stackCount: 9, count: 32)
        }.Build();

        var fuelItems = usingExtension.GetItems(1, 3, 1);
        Assert.Equal(4, fuelItems.Count);
        Assert.All(fuelItems, item =>
        {
            Assert.Equal(Minecraft.Items.BlazePowder, item.Id);
            Assert.Equal(64, item.Count);
        });

        var bottleItems = usingExtension.GetItems(2, 4, 1);
        Assert.Equal(9, bottleItems.Count);
        Assert.All(bottleItems, item =>
        {
            Assert.Equal(Minecraft.Items.GlassBottle, item.Id);
            Assert.Equal(32, item.Count);
        });

        var usingFluent = new PotionBrewerSchematicCreator()
            .WithFuel(stackCount: 5, count: 48)
            .WithBottles(stackCount: 6, count: 64)
            .Build();

        Assert.Equal(5, usingFluent.GetItems(1, 3, 1).Count);
        Assert.All(usingFluent.GetItems(1, 3, 1), item => Assert.Equal(48, item.Count));
        Assert.Equal(6, usingFluent.GetItems(2, 4, 1).Count);
        Assert.All(usingFluent.GetItems(2, 4, 1), item => Assert.Equal(64, item.Count));

        Assert.Throws<ArgumentOutOfRangeException>(() => new PotionBrewerSchematicCreator().WithFuel(stackCount: 6));
        Assert.Throws<ArgumentOutOfRangeException>(() => new PotionBrewerSchematicCreator().WithBottles(stackCount: 10));
    }

    [Theory]
    [InlineData(Direction.West, 2.5, 1.5)]
    [InlineData(Direction.North, 0.5, 2.5)]
    [InlineData(Direction.East, 4.5, 0.5)]
    [InlineData(Direction.South, 1.5, 4.5)]
    public void Build_WithRecipeAndAllFacings_RotatesTopHopperItemFramesAndRoundTripsSponge(
        Direction brewerFacing,
        double expectedFirstX,
        double expectedFirstZ)
    {
        var schematic = new PotionBrewerSchematicCreator
        {
            Facing = brewerFacing,
            Recipe = "long_weakness",
            PotionItemId = null
        }.Build();

        Assert.Equal(2, schematic.Entities.Count);
        var first = schematic.Entities[0];
        Assert.Equal(expectedFirstX, first.X, precision: 5);
        Assert.Equal(6.03125, first.Y, precision: 5);
        Assert.Equal(expectedFirstZ, first.Z, precision: 5);
        Assert.Equal(Direction.Up, first.GetItemFrameData().Facing);
        Assert.Equal(Minecraft.Items.Redstone, first.GetItemFrameData().Item!.Id);
        Assert.Equal(Minecraft.Items.FermentedSpiderEye, schematic.Entities[1].GetItemFrameData().Item!.Id);

        byte[] bytes = SchematicFile.WriteToBytes(schematic, SchematicFormat.SpongeV2);
        var loaded = SchematicFile.Read(bytes, SchematicFormat.SpongeV2);
        Assert.Equal(2, loaded.Entities.Count);
        Assert.Equal(Direction.Up, loaded.Entities[0].GetItemFrameData().Facing);
        Assert.Equal(Minecraft.Items.Redstone, loaded.Entities[0].GetItemFrameData().Item!.Id);

        var withoutFrames = new PotionBrewerSchematicCreator
        {
            Facing = brewerFacing,
            Recipe = "long_weakness",
            PotionItemId = null,
            IncludeItemFrames = false
        }.Build();
        Assert.Empty(withoutFrames.Entities);
    }
}
