using SchematicBuilderMC.Builder;
using SchematicBuilderMC.Enums;
using SchematicBuilderMC.IO;
using SchematicBuilderMC.Models;
using SchematicBuilderMC.Registries;
using SchematicBuilderMC.Schematics.Farms;

namespace SchematicBuilderMC.Core.Tests.Schematics.Farms;

public sealed class CactusFarmSchematicCreatorTests
{
    private static readonly (int X, int Z)[] DropHoles =
    [
        (5, 5), (13, 5),
        (7, 7), (11, 7),
        (9, 9),
        (7, 11), (11, 11),
        (5, 13), (13, 13)
    ];

    [Fact]
    public void Build_DefaultConfiguration_MatchesFiveStackLayoutWithLimeGlassRoof()
    {
        var creator = new CactusFarmSchematicCreator();

        var schematic = creator.Build();

        Assert.Equal(19, schematic.Width);
        Assert.Equal(27, schematic.Height);
        Assert.Equal(19, schematic.Length);

        // Processing basement (y = 0..3)
        Assert.Equal(Minecraft.Blocks.Hopper, schematic[15, 0, 8].Identifier);
        Assert.Equal("east", schematic[15, 0, 8].GetProperty("facing"));
        Assert.Equal(Minecraft.Blocks.Chest, schematic[16, 0, 8].Identifier);
        Assert.Equal("south", schematic[16, 0, 8].GetProperty("facing"));
        Assert.Equal("right", schematic[16, 0, 8].GetProperty("type"));
        Assert.Equal("left", schematic[17, 0, 8].GetProperty("type"));

        Assert.Equal(Minecraft.Blocks.Chest, schematic[15, 1, 5].Identifier);
        Assert.Equal("west", schematic[15, 1, 5].GetProperty("facing"));
        Assert.Equal("right", schematic[15, 1, 5].GetProperty("type"));
        Assert.Equal("left", schematic[15, 1, 6].GetProperty("type"));
        Assert.Equal(Minecraft.Blocks.Hopper, schematic[15, 1, 7].Identifier);
        Assert.Equal("north", schematic[15, 1, 7].GetProperty("facing"));
        Assert.Equal(Minecraft.Blocks.Composter, schematic[15, 1, 8].Identifier);

        Assert.Equal(Minecraft.Blocks.Furnace, schematic[15, 2, 7].Identifier);
        Assert.Equal("north", schematic[15, 2, 7].GetProperty("facing"));
        Assert.Equal(Minecraft.Blocks.Hopper, schematic[15, 2, 8].Identifier);
        Assert.Equal("down", schematic[15, 2, 8].GetProperty("facing"));

        Assert.Equal(Minecraft.Blocks.Hopper, schematic[15, 3, 7].Identifier);
        Assert.Equal("down", schematic[15, 3, 7].GetProperty("facing"));
        for (int z = 8; z <= 11; z++)
        {
            Assert.Equal(Minecraft.Blocks.Hopper, schematic[15, 3, z].Identifier);
            Assert.Equal("north", schematic[15, 3, z].GetProperty("facing"));
        }

        // Collection layer (y = 4..5)
        Assert.Equal(Minecraft.Blocks.BlueIce, schematic[5, 4, 5].Identifier);
        Assert.Equal(Minecraft.Blocks.SmoothStone, schematic[14, 4, 12].Identifier);
        Assert.Equal(Minecraft.Blocks.SmoothStone, schematic[14, 4, 13].Identifier);
        for (int z = 7; z <= 11; z++)
        {
            Assert.Equal(Minecraft.Blocks.Hopper, schematic[14, 4, z].Identifier);
            Assert.Equal("east", schematic[14, 4, z].GetProperty("facing"));
            Assert.Equal("left", schematic[15, 4, z].GetProperty("type"));
            Assert.Equal("right", schematic[16, 4, z].GetProperty("type"));
            Assert.Equal(Minecraft.Blocks.IronBars, schematic[14, 5, z].Identifier);
        }

        Assert.Equal(Minecraft.Blocks.GlowLichen, schematic[6, 5, 5].Identifier);
        Assert.Equal("true", schematic[6, 5, 5].GetProperty("north"));
        Assert.Equal(Minecraft.Blocks.GlowLichen, schematic[4, 5, 10].Identifier);
        Assert.Equal("true", schematic[4, 5, 10].GetProperty("west"));
        Assert.Equal("left", schematic[14, 5, 12].GetProperty("type"));
        Assert.Equal("right", schematic[14, 5, 13].GetProperty("type"));

        // All 5 stacks have drop holes, green stained glass water walls, lime stained glass upper walls,
        // 64 sand, 64 cacti, and 32 iron bars per stack
        int cactusCount = 0;
        int sandCount = 0;
        for (int stack = 0; stack < 5; stack++)
        {
            int yFloor = 6 + (stack * 4);
            int yWater = yFloor + 1;
            int yCactus = yFloor + 2;
            int yBreak = yFloor + 3;

            foreach (var (hx, hz) in DropHoles)
            {
                Assert.True(schematic[hx, yFloor, hz].IsAir, $"Expected drop hole at ({hx}, {yFloor}, {hz})");
                Assert.True(schematic[hx, yWater, hz].IsAir, $"Expected dry drop shaft at ({hx}, {yWater}, {hz})");
            }

            Assert.Equal(Minecraft.Blocks.SmoothStoneSlab, schematic[1, yFloor, 1].Identifier);
            Assert.Equal("top", schematic[1, yFloor, 1].GetProperty("type"));
            Assert.Equal(Minecraft.Blocks.GreenStainedGlass, schematic[0, yWater, 0].Identifier);
            Assert.Equal(Minecraft.Blocks.LimeStainedGlass, schematic[0, yCactus, 0].Identifier);
            Assert.Equal(Minecraft.Blocks.LimeStainedGlass, schematic[0, yBreak, 0].Identifier);
            Assert.Equal(Minecraft.Blocks.Water, schematic[1, yWater, 1].Identifier);
            Assert.Equal("0", schematic[1, yWater, 1].GetProperty("level"));

            for (int z = 2; z <= 16; z += 2)
            {
                for (int x = 2; x <= 16; x += 2)
                {
                    Assert.Equal(Minecraft.Blocks.Sand, schematic[x, yWater, z].Identifier);
                    Assert.Equal(Minecraft.Blocks.Cactus, schematic[x, yCactus, z].Identifier);
                    sandCount++;
                    cactusCount++;
                }
            }

            for (int z = 2; z <= 16; z += 2)
            {
                for (int x = 3; x <= 15; x += 4)
                {
                    Assert.Equal(Minecraft.Blocks.IronBars, schematic[x, yBreak, z].Identifier);
                }
            }
        }

        Assert.Equal(320, sandCount);
        Assert.Equal(320, cactusCount);

        // Roof of the last stack (y = 26) is completely LimeStainedGlass
        for (int z = 0; z < 19; z++)
        {
            for (int x = 0; x < 19; x++)
            {
                Assert.Equal(Minecraft.Blocks.LimeStainedGlass, schematic[x, 26, z].Identifier);
            }
        }
    }

    [Theory]
    [InlineData(1, 11)]
    [InlineData(2, 15)]
    [InlineData(3, 19)]
    [InlineData(7, 35)]
    public void Build_ConfigurableStackCount_ScalesHeightCactiAndMovesLimeGlassRoofToLastStack(int stackCount, int expectedHeight)
    {
        var creator = new CactusFarmSchematicCreator()
            .WithStackCount(stackCount);

        var schematic = creator.Build();

        Assert.Equal(19, schematic.Width);
        Assert.Equal(expectedHeight, schematic.Height);
        Assert.Equal(19, schematic.Length);

        int cactusCount = 0;
        for (int y = 0; y < schematic.Height; y++)
        {
            for (int z = 0; z < schematic.Length; z++)
            {
                for (int x = 0; x < schematic.Width; x++)
                {
                    if (schematic[x, y, z].Identifier == Minecraft.Blocks.Cactus)
                    {
                        cactusCount++;
                    }
                }
            }
        }

        Assert.Equal(stackCount * 64, cactusCount);

        int roofY = schematic.Height - 1;
        for (int z = 0; z < 19; z++)
        {
            for (int x = 0; x < 19; x++)
            {
                Assert.Equal(Minecraft.Blocks.LimeStainedGlass, schematic[x, roofY, z].Identifier);
            }
        }
    }

    [Theory]
    [InlineData(true, true, 15)]
    [InlineData(true, false, 14)]
    [InlineData(false, true, 14)]
    [InlineData(false, false, 11)]
    public void Build_ProcessingToggles_ConfiguresSmelterAndComposterCleanly(bool includeSmelter, bool includeComposter, int expectedHeight)
    {
        var creator = new CactusFarmSchematicCreator
        {
            StackCount = 2,
            IncludeSmelter = includeSmelter,
            IncludeComposter = includeComposter
        };

        var schematic = creator.Build();

        Assert.Equal(expectedHeight, schematic.Height);

        int furnaceCount = 0;
        int composterCount = 0;
        for (int y = 0; y < schematic.Height; y++)
        {
            for (int z = 0; z < schematic.Length; z++)
            {
                for (int x = 0; x < schematic.Width; x++)
                {
                    string id = schematic[x, y, z].Identifier;
                    if (id == Minecraft.Blocks.Furnace) furnaceCount++;
                    else if (id == Minecraft.Blocks.Composter) composterCount++;
                }
            }
        }

        Assert.Equal(includeSmelter ? 1 : 0, furnaceCount);
        Assert.Equal(includeComposter ? 1 : 0, composterCount);
    }

    [Theory]
    [InlineData(Direction.East, 15, 4, 7, "north", "north")]
    [InlineData(Direction.South, 11, 4, 15, "east", "east")]
    [InlineData(Direction.West, 3, 4, 11, "south", "south")]
    [InlineData(Direction.North, 7, 4, 3, "west", "west")]
    public void Build_AllOrientations_RotatesCollectionChestsAndGlowLichen(
        Direction facing,
        int expectedChestX,
        int expectedChestY,
        int expectedChestZ,
        string expectedChestFacing,
        string expectedGlowLichenAttach)
    {
        var creator = new CactusFarmSchematicCreator
        {
            StackCount = 1,
            Facing = facing
        };

        var schematic = creator.Build();

        var chest = schematic[expectedChestX, expectedChestY, expectedChestZ];
        Assert.Equal(Minecraft.Blocks.Chest, chest.Identifier);
        Assert.Equal(expectedChestFacing, chest.GetProperty("facing"));

        bool foundRotatedLichen = false;
        for (int z = 0; z < 19; z++)
        {
            for (int x = 0; x < 19; x++)
            {
                var block = schematic[x, 5, z];
                if (block.Identifier == Minecraft.Blocks.GlowLichen &&
                    block.GetProperty(expectedGlowLichenAttach) == "true")
                {
                    foundRotatedLichen = true;
                    break;
                }
            }
        }

        Assert.True(foundRotatedLichen);
    }

    [Fact]
    public void Build_CustomMaterialsRoofAndInventories_AreApplied()
    {
        var creator = new CactusFarmSchematicCreator
        {
            StackCount = 2,
            WaterWallBlock = Minecraft.Blocks.CyanStainedGlass,
            StackWallBlock = Minecraft.Blocks.LightBlueStainedGlass,
            RoofBlock = null,
            FloorSlabBlock = Minecraft.Blocks.StoneBrickSlab,
            SandBlock = Minecraft.Blocks.RedSand,
            BreakBlock = Minecraft.Blocks.OakFence,
            IceBlock = Minecraft.Blocks.PackedIce,
            CactusAge = 7,
            CollectionChestItems = [new ItemStack(Minecraft.Items.Cactus, count: 64, slot: 0)],
            DyeChestItems = [new ItemStack(Minecraft.Items.GreenDye, count: 32, slot: 27)],
            BoneMealChestItems = [new ItemStack(Minecraft.Items.BoneMeal, count: 16, slot: 0)]
        }.WithFurnaceFuel(Minecraft.Items.DriedKelpBlock, 64);

        var schematic = creator.Build();

        // Without roof: 4 (basement) + 2 (collection) + 2*4 (stacks) = 14
        Assert.Equal(14, schematic.Height);
        Assert.Equal(Minecraft.Blocks.PackedIce, schematic[5, 4, 5].Identifier);
        Assert.Equal(Minecraft.Blocks.StoneBrickSlab, schematic[1, 6, 1].Identifier);
        Assert.Equal(Minecraft.Blocks.CyanStainedGlass, schematic[0, 7, 0].Identifier);
        Assert.Equal(Minecraft.Blocks.RedSand, schematic[2, 7, 2].Identifier);
        Assert.Equal(Minecraft.Blocks.LightBlueStainedGlass, schematic[0, 8, 0].Identifier);
        Assert.Equal("7", schematic[2, 8, 2].GetProperty("age"));
        Assert.Equal(Minecraft.Blocks.OakFence, schematic[3, 9, 2].Identifier);
        Assert.Equal("false", schematic[3, 9, 2].GetProperty("north"));

        // Verify inventories
        var fuel = Assert.Single(schematic.GetItems(15, 2, 7));
        Assert.Equal(Minecraft.Items.DriedKelpBlock, fuel.Id);
        Assert.Equal(1, fuel.Slot);
        Assert.Equal(64, fuel.Count);

        var collected = Assert.Single(schematic.GetItems(16, 4, 7));
        Assert.Equal(Minecraft.Items.Cactus, collected.Id);

        var dye = Assert.Single(schematic.GetItems(15, 1, 6));
        Assert.Equal(Minecraft.Items.GreenDye, dye.Id);
        Assert.Equal(32, dye.Count);

        var boneMeal = Assert.Single(schematic.GetItems(16, 0, 8));
        Assert.Equal(Minecraft.Items.BoneMeal, boneMeal.Id);
        Assert.Equal(16, boneMeal.Count);
    }

    [Fact]
    public void Create_InvalidConfiguration_ThrowsExpectedExceptions()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new CactusFarmSchematicCreator { StackCount = 0 }.Create());

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new CactusFarmSchematicCreator { Facing = Direction.Up }.Create());

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new CactusFarmSchematicCreator { CactusAge = 16 }.Create());

        Assert.Throws<ArgumentException>(() =>
            new CactusFarmSchematicCreator { RoofBlock = "  " }.Create());

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new CactusFarmSchematicCreator
            {
                DyeChestItems = [new ItemStack(Minecraft.Items.GreenDye, count: 1, slot: 54)]
            }.Create());

        var farm = new CactusFarmSchematicCreator { StackCount = 1 };
        var builder = SchematicBuilder.Create(19, farm.Height, 19).Create(farm, 0, 0, 0);
        Assert.Equal(Minecraft.Blocks.LimeStainedGlass, builder.Build()[0, farm.Height - 1, 0].Identifier);
        Assert.Throws<ArgumentOutOfRangeException>(() => builder.Create(farm, -1, 0, 0));
    }

    [Fact]
    public void SpongeRoundtrip_PreservesStacksRoofAndContainers()
    {
        var creator = new CactusFarmSchematicCreator
        {
            StackCount = 3,
            Facing = Direction.South,
            BoneMealChestItems = [new ItemStack(Minecraft.Items.BoneMeal, count: 24, slot: 0)]
        }.WithFurnaceFuel(Minecraft.Items.Coal, 32);

        var schematic = creator.Build();
        byte[] bytes = SchematicFile.WriteToBytes(schematic, SchematicFormat.SpongeV2);
        var loaded = SchematicFile.Read(bytes, SchematicFormat.SpongeV2);

        Assert.Equal(schematic.Width, loaded.Width);
        Assert.Equal(schematic.Height, loaded.Height);
        Assert.Equal(schematic.Length, loaded.Length);
        Assert.Equal(Minecraft.Blocks.LimeStainedGlass, loaded[9, loaded.Height - 1, 9].Identifier);

        // South rotation maps canonical (15, 2, 7) -> (18 - 7, 2, 15) = (11, 2, 15)
        Assert.Equal(Minecraft.Blocks.Furnace, loaded[11, 2, 15].Identifier);
        var fuel = Assert.Single(loaded.GetItems(11, 2, 15));
        Assert.Equal(Minecraft.Items.Coal, fuel.Id);
        Assert.Equal(32, fuel.Count);

        // Write to file for manual inspection
        string spongePath = Path.Combine(SchematicCreatorTests.TestOutputDirectory, $"{schematic.Metadata.Name}.schem");
        SchematicFile.Write(schematic, spongePath, SchematicFormat.SpongeV2);
    }
}
