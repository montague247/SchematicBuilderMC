using fNbt;
using SchematicBuilderMC.Builder;
using SchematicBuilderMC.Enums;
using SchematicBuilderMC.IO;
using SchematicBuilderMC.Models;
using SchematicBuilderMC.Registries;
using SchematicBuilderMC.Schematics.Farms;

namespace SchematicBuilderMC.Core.Tests.Schematics.Farms;

public sealed class CropFarmSchematicCreatorTests
{
    [Fact]
    public void Build_DefaultConfiguration_CreatesThreeStacksWithAllFourCropsHungryVillagersAndChestFrames()
    {
        var creator = new CropFarmSchematicCreator();

        var schematic = creator.Build();

        // 23 wide x (2 collection + 3*5 stacks + 6 roof+lightning spire = 23 high) x (1 front apron + 21 farm = 22 long)
        Assert.Equal(23, schematic.Width);
        Assert.Equal(23, schematic.Height);
        Assert.Equal(22, schematic.Length);

        // Front apron z = 0 stays air
        Assert.Equal(BlockState.Air, schematic[0, 0, 0]);
        Assert.Equal(BlockState.Air, schematic[6, 1, 0]);

        // 4 dedicated front double chests at z = 1, y = 1 facing north with upside-down StoneBrickStairs above at y = 2
        int[] expectedChestLeftXs = [6, 9, 12, 15];
        foreach (int leftX in expectedChestLeftXs)
        {
            var leftChest = schematic[leftX, 1, 1];
            var rightChest = schematic[leftX + 1, 1, 1];
            Assert.Equal(Minecraft.Blocks.Chest, leftChest.Identifier);
            Assert.Equal("north", leftChest.GetProperty("facing"));
            Assert.Equal("left", leftChest.GetProperty("type"));
            Assert.Equal(Minecraft.Blocks.Chest, rightChest.Identifier);
            Assert.Equal("north", rightChest.GetProperty("facing"));
            Assert.Equal("right", rightChest.GetProperty("type"));

            foreach (int stairX in new[] { leftX, leftX + 1 })
            {
                var stair = schematic[stairX, 2, 1];
                Assert.Equal(Minecraft.Blocks.StoneBrickStairs, stair.Identifier);
                Assert.Equal("south", stair.GetProperty("facing"));
                Assert.Equal("top", stair.GetProperty("half"));
            }
        }

        // Verify 8 item frames on front of both halves of the 4 double chests showing Beetroot, Carrot, Potato, Wheat
        var itemFrames = schematic.Entities.Where(e => e.IsItemFrame).ToList();
        Assert.Equal(8, itemFrames.Count);
        Assert.Equal(
            [
                Minecraft.Items.Beetroot, Minecraft.Items.Beetroot,
                Minecraft.Items.Carrot, Minecraft.Items.Carrot,
                Minecraft.Items.Potato, Minecraft.Items.Potato,
                Minecraft.Items.Wheat, Minecraft.Items.Wheat
            ],
            itemFrames.Select(f => f.GetItemFrameData().Item!.Id));
        Assert.Equal([6, 7, 9, 10, 12, 13, 15, 16], itemFrames.Select(f => f.Data["TileX"]!.IntValue));
        Assert.All(itemFrames, frame =>
        {
            Assert.Equal(Direction.North, frame.GetItemFrameData().Facing);
            Assert.Equal(1.5, frame.Y, precision: 5);
            Assert.Equal(0.96875, frame.Z, precision: 5);
            Assert.Equal((int)Math.Floor(frame.X), frame.Data["TileX"]?.IntValue);
            Assert.Equal(1, frame.Data["TileY"]?.IntValue);
            Assert.Equal(0, frame.Data["TileZ"]?.IntValue);
        });

        // Verify isolated hopper feeds into each of the 4 double chests
        Assert.Equal("north", schematic[7, 1, 2].GetProperty("facing"));
        Assert.Equal("north", schematic[10, 1, 2].GetProperty("facing"));
        Assert.Equal("north", schematic[13, 1, 2].GetProperty("facing"));
        Assert.Equal("north", schematic[15, 1, 2].GetProperty("facing"));

        int beetrootCount = 0;
        int potatoCount = 0;
        int carrotCount = 0;
        int wheatCount = 0;
        int farmlandCount = 0;
        int composterCount = 0;
        int waterCount = 0;

        for (int y = 0; y < schematic.Height; y++)
        {
            for (int z = 0; z < schematic.Length; z++)
            {
                for (int x = 0; x < schematic.Width; x++)
                {
                    var block = schematic[x, y, z];
                    if (block.Identifier == Minecraft.Blocks.Beetroots) beetrootCount++;
                    else if (block.Identifier == Minecraft.Blocks.Potatoes) potatoCount++;
                    else if (block.Identifier == Minecraft.Blocks.Carrots) carrotCount++;
                    else if (block.Identifier == Minecraft.Blocks.Wheat) wheatCount++;
                    else if (block.Identifier == Minecraft.Blocks.Farmland)
                    {
                        farmlandCount++;
                        Assert.Equal("7", block.GetProperty("moisture"));
                    }
                    else if (block.Identifier == Minecraft.Blocks.Composter) composterCount++;
                    else if (block.Identifier == Minecraft.Blocks.Water ||
                             (block.Identifier == Minecraft.Blocks.SmoothStoneSlab && block.GetProperty("waterlogged") == "true")) waterCount++;
                }
            }
        }

        // 3 stacks * 80 crop blocks per 9x9 quadrant = 240 each
        Assert.Equal(240, beetrootCount);
        Assert.Equal(240, potatoCount);
        Assert.Equal(240, carrotCount);
        Assert.Equal(240, wheatCount);
        Assert.Equal(960, farmlandCount);
        Assert.Equal(12, composterCount);
        Assert.Equal(12, waterCount);

        // Entities: per stack = 4 farmers + 2 hungry villagers + 2 under-farmland minecarts -> 18 villagers + 6 minecarts + 8 item frames = 32 entities
        var villagers = schematic.Entities.Where(e => e.Id == Minecraft.Entities.Villager).ToList();
        Assert.Equal(18, villagers.Count);
        Assert.Equal(6, schematic.Entities.Count(e => e.Id == Minecraft.Entities.HopperMinecart));
        Assert.Equal(32, schematic.Entities.Count);

        int farmerCount = villagers.Count(v =>
            v.Data["VillagerData"] is NbtCompound vd &&
            vd["profession"]?.StringValue == "minecraft:farmer");
        int hungryCount = villagers.Count(v =>
            v.Data["VillagerData"] is NbtCompound vd &&
            vd["profession"]?.StringValue == "minecraft:nitwit" &&
            v.Data["Inventory"] is NbtList inv &&
            inv.Count == 0);

        Assert.Equal(12, farmerCount);
        Assert.Equal(6, hungryCount);

        // Verify stack 0 (ySupport = 2, yRail = 3, ySoil = 4, yCrop = 5, yHead = 6):
        // Active hungry-villager windows (NE Potatoes at x=12, z=6 and SW Carrots at x=10, z=16) use Hopper(North) at ySoil,
        // open stop trapdoor at yCrop, closed top-half ceiling trapdoor at yHead, and sealed vertical Hopper(Down) chute at z-1
        Assert.Equal(Minecraft.Blocks.SmoothStone, schematic[11, 4, 6].Identifier);
        Assert.Equal(BlockState.Air, schematic[11, 5, 6]);
        Assert.Equal(BlockState.Air, schematic[11, 6, 6]);
        Assert.Equal(Minecraft.Blocks.Hopper, schematic[12, 4, 6].Identifier);
        Assert.Equal("north", schematic[12, 4, 6].GetProperty("facing"));
        Assert.Equal(Minecraft.Blocks.BambooTrapdoor, schematic[12, 5, 6].Identifier);
        Assert.Equal("east", schematic[12, 5, 6].GetProperty("facing"));
        Assert.Equal("true", schematic[12, 5, 6].GetProperty("open"));
        Assert.Equal(Minecraft.Blocks.BambooTrapdoor, schematic[12, 6, 6].Identifier);
        Assert.Equal("east", schematic[12, 6, 6].GetProperty("facing"));
        Assert.Equal("top", schematic[12, 6, 6].GetProperty("half"));
        Assert.Equal("false", schematic[12, 6, 6].GetProperty("open"));
        Assert.Equal(Minecraft.Blocks.Hopper, schematic[12, 4, 5].Identifier);
        Assert.Equal("down", schematic[12, 4, 5].GetProperty("facing"));
        Assert.Equal(Minecraft.Blocks.Hopper, schematic[12, 14, 5].Identifier);
        Assert.Equal(Minecraft.Blocks.Glass, schematic[12, 15, 5].Identifier);

        Assert.Equal(Minecraft.Blocks.SmoothStone, schematic[11, 4, 16].Identifier);
        Assert.Equal(BlockState.Air, schematic[11, 5, 16]);
        Assert.Equal(BlockState.Air, schematic[11, 6, 16]);
        Assert.Equal(Minecraft.Blocks.Hopper, schematic[10, 4, 16].Identifier);
        Assert.Equal("north", schematic[10, 4, 16].GetProperty("facing"));
        Assert.Equal(Minecraft.Blocks.BambooTrapdoor, schematic[10, 5, 16].Identifier);
        Assert.Equal("west", schematic[10, 5, 16].GetProperty("facing"));
        Assert.Equal("true", schematic[10, 5, 16].GetProperty("open"));
        Assert.Equal(Minecraft.Blocks.BambooTrapdoor, schematic[10, 6, 16].Identifier);
        Assert.Equal("west", schematic[10, 6, 16].GetProperty("facing"));
        Assert.Equal("top", schematic[10, 6, 16].GetProperty("half"));
        Assert.Equal("false", schematic[10, 6, 16].GetProperty("open"));
        Assert.Equal(Minecraft.Blocks.Hopper, schematic[10, 4, 15].Identifier);
        Assert.Equal("down", schematic[10, 4, 15].GetProperty("facing"));
        Assert.Equal(Minecraft.Blocks.Hopper, schematic[10, 14, 15].Identifier);
        Assert.Equal(Minecraft.Blocks.Glass, schematic[10, 15, 15].Identifier);

        // Seed-dropping quadrants (NW Beetroots at x=10, z=6 and SE Wheat at x=12, z=16) use vertical Hopper chutes + under-farmland rails
        Assert.Equal(Minecraft.Blocks.Hopper, schematic[10, 4, 6].Identifier);
        Assert.Equal("down", schematic[10, 4, 6].GetProperty("facing"));
        Assert.Equal(Minecraft.Blocks.Hopper, schematic[10, 5, 6].Identifier);
        Assert.Equal("down", schematic[10, 5, 6].GetProperty("facing"));
        Assert.Equal(Minecraft.Blocks.Hopper, schematic[9, 2, 6].Identifier);
        Assert.Equal("east", schematic[9, 2, 6].GetProperty("facing"));
        Assert.Equal(Minecraft.Blocks.SmoothStoneSlab, schematic[5, 4, 6].Identifier);
        Assert.Equal("bottom", schematic[5, 4, 6].GetProperty("type"));
        Assert.Equal("true", schematic[5, 4, 6].GetProperty("waterlogged"));
        Assert.Equal(Minecraft.Blocks.PoweredRail, schematic[5, 3, 6].Identifier);
        Assert.Equal(Minecraft.Blocks.SmoothStoneSlab, schematic[17, 4, 16].Identifier);
        Assert.Equal("bottom", schematic[17, 4, 16].GetProperty("type"));
        Assert.Equal("true", schematic[17, 4, 16].GetProperty("waterlogged"));
        Assert.Equal(Minecraft.Blocks.PoweredRail, schematic[17, 3, 16].Identifier);
        Assert.Equal(Minecraft.Blocks.SmoothStone, schematic[7, 2, 2].Identifier);
        Assert.Equal(Minecraft.Blocks.SmoothStone, schematic[15, 2, 12].Identifier);
        Assert.Equal(Minecraft.Blocks.RedstoneBlock, schematic[5, 2, 2].Identifier);
        Assert.Equal(Minecraft.Blocks.RedstoneBlock, schematic[17, 2, 12].Identifier);
        Assert.Equal(Minecraft.Blocks.PoweredRail, schematic[9, 3, 2].Identifier);
        Assert.Equal(Minecraft.Blocks.Rail, schematic[1, 3, 2].Identifier);
        Assert.Equal("south_east", schematic[1, 3, 2].GetProperty("shape"));

        Assert.Equal(Minecraft.Blocks.Hopper, schematic[12, 4, 16].Identifier);
        Assert.Equal("down", schematic[12, 4, 16].GetProperty("facing"));
        Assert.Equal(Minecraft.Blocks.Hopper, schematic[12, 5, 16].Identifier);
        Assert.Equal("down", schematic[12, 5, 16].GetProperty("facing"));
        Assert.Equal(Minecraft.Blocks.Hopper, schematic[13, 2, 16].Identifier);
        Assert.Equal("west", schematic[13, 2, 16].GetProperty("facing"));
        Assert.Equal(Minecraft.Blocks.PoweredRail, schematic[13, 3, 12].Identifier);
        Assert.Equal(Minecraft.Blocks.Rail, schematic[21, 3, 12].Identifier);
        Assert.Equal("south_west", schematic[21, 3, 12].GetProperty("shape"));

        AssertUnderFarmlandTrackAndUnlockedHoppers(schematic, (1, 2), (13, 12));

        // All 4 crop collection points (NW 10,6; NE 12,6; SW 10,16; SE 12,16) drain through y=1 hoppers into the 4 chests
        foreach ((int dropX, int dropZ) in new[] { (10, 6), (12, 6), (10, 16), (12, 16) })
        {
            Assert.Equal(Minecraft.Blocks.Hopper, schematic[dropX, 1, dropZ].Identifier);

            int cx = dropX;
            int cz = dropZ;
            for (int step = 0; step < 30 && cz > 1; step++)
            {
                var hopper = schematic[cx, 1, cz];
                Assert.Equal(Minecraft.Blocks.Hopper, hopper.Identifier);
                switch (hopper.GetProperty("facing"))
                {
                    case "north": cz--; break;
                    case "south": cz++; break;
                    case "east": cx++; break;
                    case "west": cx--; break;
                    default: Assert.Fail($"Unexpected hopper facing at ({cx}, 1, {cz})"); break;
                }
            }

            Assert.Equal(1, cz);
            Assert.Equal(Minecraft.Blocks.Chest, schematic[cx, 1, cz].Identifier);
        }

        // Beetroot and Wheat farmers have all 8 slots filled with their seeds (Count byte for DataVersion 3465) so raw drops stay on farmland for the HopperMinecarts
        var seedFilledBeetrootFarmers = villagers.Count(v =>
            v.Data["Inventory"] is NbtList inv && inv.Count == 8 &&
            inv.All(tag => tag is NbtCompound c && c["id"]?.StringValue == Minecraft.Items.BeetrootSeeds && c["Count"] is NbtByte { Value: 64 }));
        var seedFilledWheatFarmers = villagers.Count(v =>
            v.Data["Inventory"] is NbtList inv && inv.Count == 8 &&
            inv.All(tag => tag is NbtCompound c && c["id"]?.StringValue == Minecraft.Items.WheatSeeds && c["Count"] is NbtByte { Value: 64 }));
        Assert.Equal(3, seedFilledBeetrootFarmers);
        Assert.Equal(3, seedFilledWheatFarmers);

        // Unnecessary glass removed: support/soil/roof-rim use StoneBricks, and unused spine center at x=11 is Air
        Assert.Equal(Minecraft.Blocks.StoneBricks, schematic[0, 2, 1].Identifier);
        Assert.Equal(Minecraft.Blocks.StoneBricks, schematic[0, 4, 1].Identifier);
        Assert.Equal(Minecraft.Blocks.StoneBricks, schematic[10, 4, 2].Identifier);
        Assert.Equal(Minecraft.Blocks.Glass, schematic[10, 5, 3].Identifier);
        Assert.Equal(BlockState.Air, schematic[11, 5, 3]);
        Assert.Equal(BlockState.Air, schematic[11, 6, 3]);
        Assert.Equal(Minecraft.Blocks.Glass, schematic[12, 5, 3].Identifier);

        // Roof at y = 17 has StoneBricks rim, Glass interior, and embedded Glowstone lights
        Assert.Equal(Minecraft.Blocks.StoneBricks, schematic[0, 17, 1].Identifier);
        Assert.Equal(Minecraft.Blocks.Glass, schematic[1, 17, 2].Identifier);
        Assert.Equal(Minecraft.Blocks.Glowstone, schematic[3, 17, 4].Identifier);
        Assert.Equal(Minecraft.Blocks.Glowstone, schematic[11, 17, 6].Identifier);

        // Elevated center lightning rod spire prevents lightning from converting villagers to witches
        for (int spireY = 18; spireY <= 21; spireY++)
        {
            Assert.Equal(Minecraft.Blocks.StoneBricks, schematic[11, spireY, 11].Identifier);
        }
        var lightningRod = schematic[11, 22, 11];
        Assert.Equal(Minecraft.Blocks.LightningRod, lightningRod.Identifier);
        Assert.Equal("up", lightningRod.GetProperty("facing"));
    }

    [Theory]
    [InlineData(1, 13)]
    [InlineData(2, 18)]
    [InlineData(3, 23)]
    [InlineData(5, 33)]
    public void Build_ConfigurableStackCount_ScalesDimensionsCropsAndEntities(int stackCount, int expectedHeight)
    {
        var creator = new CropFarmSchematicCreator()
            .WithStackCount(stackCount);

        var schematic = creator.Build();

        Assert.Equal(23, schematic.Width);
        Assert.Equal(expectedHeight, schematic.Height);
        Assert.Equal(22, schematic.Length);

        int beetroots = 0;
        int potatoes = 0;
        int carrots = 0;
        int wheat = 0;

        for (int y = 0; y < schematic.Height; y++)
        {
            for (int z = 0; z < schematic.Length; z++)
            {
                for (int x = 0; x < schematic.Width; x++)
                {
                    string id = schematic[x, y, z].Identifier;
                    if (id == Minecraft.Blocks.Beetroots) beetroots++;
                    else if (id == Minecraft.Blocks.Potatoes) potatoes++;
                    else if (id == Minecraft.Blocks.Carrots) carrots++;
                    else if (id == Minecraft.Blocks.Wheat) wheat++;
                }
            }
        }

        Assert.Equal(stackCount * 80, beetroots);
        Assert.Equal(stackCount * 80, potatoes);
        Assert.Equal(stackCount * 80, carrots);
        Assert.Equal(stackCount * 80, wheat);

        Assert.Equal(stackCount * 6, schematic.Entities.Count(e => e.Id == Minecraft.Entities.Villager));
        Assert.Equal(8, schematic.Entities.Count(e => e.IsItemFrame));
        Assert.Equal(stackCount * 2, schematic.Entities.Count(e => e.Id == Minecraft.Entities.HopperMinecart));
    }

    [Fact]
    public void Build_HungryVillagerAllCropsMode_UsesFourBlockStacksAndBreadLabel()
    {
        var creator = new CropFarmSchematicCreator()
            .WithStackCount(2)
            .WithBeetrootMode(BeetrootHarvestMode.HungryVillagerBeetroot)
            .WithWheatMode(WheatHarvestMode.HungryVillagerBread);

        var schematic = creator.Build();

        // 2 + 2 * 4 + 6 = 16
        Assert.Equal(16, schematic.Height);
        Assert.DoesNotContain(schematic.Entities, e => e.Id == Minecraft.Entities.HopperMinecart);

        // All 4 throwing windows use Hopper(North) at ySoil, open stop trapdoor at yCrop, and closed top-half trapdoor at yHead
        Assert.Equal(Minecraft.Blocks.Hopper, schematic[10, 3, 6].Identifier);
        Assert.Equal(Minecraft.Blocks.BambooTrapdoor, schematic[10, 4, 6].Identifier);
        Assert.Equal("true", schematic[10, 4, 6].GetProperty("open"));
        Assert.Equal("false", schematic[10, 5, 6].GetProperty("open"));

        Assert.Equal(Minecraft.Blocks.Hopper, schematic[12, 3, 6].Identifier);
        Assert.Equal(Minecraft.Blocks.BambooTrapdoor, schematic[12, 4, 6].Identifier);
        Assert.Equal("true", schematic[12, 4, 6].GetProperty("open"));
        Assert.Equal("false", schematic[12, 5, 6].GetProperty("open"));

        Assert.Equal(Minecraft.Blocks.Hopper, schematic[10, 3, 16].Identifier);
        Assert.Equal(Minecraft.Blocks.BambooTrapdoor, schematic[10, 4, 16].Identifier);
        Assert.Equal("true", schematic[10, 4, 16].GetProperty("open"));
        Assert.Equal("false", schematic[10, 5, 16].GetProperty("open"));

        Assert.Equal(Minecraft.Blocks.Hopper, schematic[12, 3, 16].Identifier);
        Assert.Equal(Minecraft.Blocks.BambooTrapdoor, schematic[12, 4, 16].Identifier);
        Assert.Equal("true", schematic[12, 4, 16].GetProperty("open"));
        Assert.Equal("false", schematic[12, 5, 16].GetProperty("open"));

        var frameItems = schematic.Entities
            .Where(e => e.IsItemFrame)
            .Select(e => e.GetItemFrameData().Item!.Id)
            .ToList();
        Assert.Equal(
            [
                Minecraft.Items.Beetroot, Minecraft.Items.Beetroot,
                Minecraft.Items.Carrot, Minecraft.Items.Carrot,
                Minecraft.Items.Potato, Minecraft.Items.Potato,
                Minecraft.Items.Bread, Minecraft.Items.Bread
            ],
            frameItems);
    }

    [Fact]
    public void Build_HopperMinecartWheatMode_PlacesUnderFarmlandRailTrackSeedFilledFarmerAndWheatLabel()
    {
        var creator = new CropFarmSchematicCreator()
            .WithStackCount(2)
            .WithBeetrootMode(BeetrootHarvestMode.HungryVillagerBeetroot)
            .WithWheatMode(WheatHarvestMode.HopperMinecartWheat);

        var schematic = creator.Build();

        // 2 + 2 * 5 + 6 = 18
        Assert.Equal(18, schematic.Height);

        // Stack 0: yCeilingBelow = 2, yRail = 3, ySoil = 4, yCrop = 5, yHead = 6
        Assert.Equal(Minecraft.Blocks.Hopper, schematic[13, 2, 12].Identifier);
        Assert.Equal("south", schematic[13, 2, 12].GetProperty("facing"));
        Assert.Equal(Minecraft.Blocks.Hopper, schematic[13, 2, 16].Identifier);
        Assert.Equal("west", schematic[13, 2, 16].GetProperty("facing"));
        Assert.Equal(Minecraft.Blocks.Hopper, schematic[12, 2, 16].Identifier);
        Assert.Equal("down", schematic[12, 2, 16].GetProperty("facing"));

        // Redstone block at (17, 2, 12) powers row 0 (x = 13..20) while staying clear of all hoppers including y = 1
        Assert.Equal(Minecraft.Blocks.SmoothStone, schematic[15, 2, 12].Identifier);
        Assert.Equal(Minecraft.Blocks.RedstoneBlock, schematic[17, 2, 12].Identifier);
        Assert.Equal(Minecraft.Blocks.SmoothStoneSlab, schematic[17, 4, 16].Identifier);
        Assert.Equal("true", schematic[17, 4, 16].GetProperty("waterlogged"));
        Assert.Equal(Minecraft.Blocks.PoweredRail, schematic[13, 3, 12].Identifier);
        Assert.Equal(Minecraft.Blocks.Rail, schematic[21, 3, 12].Identifier);
        Assert.Equal("south_west", schematic[21, 3, 12].GetProperty("shape"));

        AssertUnderFarmlandTrackAndUnlockedHoppers(schematic, (13, 12));

        // SE minecart chute uses vertical Hopper chute while SW carrots window uses Hopper + open/closed BambooTrapdoor pair
        Assert.Equal(Minecraft.Blocks.Hopper, schematic[12, 5, 16].Identifier);
        Assert.Equal(Minecraft.Blocks.Hopper, schematic[12, 6, 16].Identifier);
        Assert.Equal(Minecraft.Blocks.Hopper, schematic[10, 4, 16].Identifier);
        Assert.Equal(Minecraft.Blocks.BambooTrapdoor, schematic[10, 5, 16].Identifier);
        Assert.Equal("true", schematic[10, 5, 16].GetProperty("open"));
        Assert.Equal(Minecraft.Blocks.BambooTrapdoor, schematic[10, 6, 16].Identifier);
        Assert.Equal("false", schematic[10, 6, 16].GetProperty("open"));

        // 1 hopper minecart per stack under the wheat farmland
        Assert.Equal(2, schematic.Entities.Count(e => e.Id == Minecraft.Entities.HopperMinecart));

        // 4th chest item frames show raw wheat in HopperMinecartWheat mode
        var frameItems = schematic.Entities
            .Where(e => e.IsItemFrame)
            .Select(e => e.GetItemFrameData().Item!.Id)
            .ToList();
        Assert.Equal(
            [
                Minecraft.Items.Beetroot, Minecraft.Items.Beetroot,
                Minecraft.Items.Carrot, Minecraft.Items.Carrot,
                Minecraft.Items.Potato, Minecraft.Items.Potato,
                Minecraft.Items.Wheat, Minecraft.Items.Wheat
            ],
            frameItems);

        // Each stack has 1 wheat farmer whose 8 inventory slots are filled with wheat_seeds
        var seedFilledFarmers = schematic.Entities
            .Where(e => e.Id == Minecraft.Entities.Villager &&
                        e.Data["Inventory"] is NbtList inv &&
                        inv.Count == 8)
            .ToList();
        Assert.Equal(2, seedFilledFarmers.Count);
        foreach (var farmer in seedFilledFarmers)
        {
            var inv = Assert.IsType<NbtList>(farmer.Data["Inventory"]);
            foreach (var tag in inv)
            {
                var item = Assert.IsType<NbtCompound>(tag);
                Assert.Equal(Minecraft.Items.WheatSeeds, item["id"]?.StringValue);
                Assert.Equal((byte)64, Assert.IsType<NbtByte>(item["Count"]).Value);
            }
        }
    }

    [Theory]
    [InlineData(Direction.North, 23, 22, 6, 1, 1, "north", "south")]
    [InlineData(Direction.South, 23, 22, 16, 1, 20, "south", "north")]
    [InlineData(Direction.East, 22, 23, 20, 1, 6, "east", "west")]
    [InlineData(Direction.West, 22, 23, 1, 1, 16, "west", "east")]
    public void Build_AllOrientations_RotatesDimensionsChestsStairsItemFramesAndEntitiesCorrectly(
        Direction facing,
        int expectedWidth,
        int expectedLength,
        int expectedLeftChestX,
        int expectedLeftChestY,
        int expectedLeftChestZ,
        string expectedFacing,
        string expectedStairFacing)
    {
        var creator = new CropFarmSchematicCreator
        {
            StackCount = 1,
            Facing = facing,
            BeetrootChestItems = [new ItemStack(Minecraft.Items.Beetroot, count: 64, slot: 27)]
        };

        var schematic = creator.Build();

        Assert.Equal(expectedWidth, schematic.Width);
        Assert.Equal(expectedLength, schematic.Length);

        var leftChest = schematic[expectedLeftChestX, expectedLeftChestY, expectedLeftChestZ];
        Assert.Equal(Minecraft.Blocks.Chest, leftChest.Identifier);
        Assert.Equal(expectedFacing, leftChest.GetProperty("facing"));
        Assert.Equal("left", leftChest.GetProperty("type"));

        var stairAboveChest = schematic[expectedLeftChestX, expectedLeftChestY + 1, expectedLeftChestZ];
        Assert.Equal(Minecraft.Blocks.StoneBrickStairs, stairAboveChest.Identifier);
        Assert.Equal(expectedStairFacing, stairAboveChest.GetProperty("facing"));
        Assert.Equal("top", stairAboveChest.GetProperty("half"));

        var items = schematic.GetItems(expectedLeftChestX, expectedLeftChestY, expectedLeftChestZ);
        var item = Assert.Single(items);
        Assert.Equal(Minecraft.Items.Beetroot, item.Id);
        Assert.Equal(64, item.Count);

        var frames = schematic.Entities.Where(e => e.IsItemFrame).ToList();
        Assert.Equal(8, frames.Count);
        Assert.All(frames, frame =>
        {
            Assert.Equal(facing, frame.GetItemFrameData().Facing);
            Assert.Equal((int)Math.Floor(frame.X), frame.Data["TileX"]?.IntValue);
            Assert.Equal((int)Math.Floor(frame.Y), frame.Data["TileY"]?.IntValue);
            Assert.Equal((int)Math.Floor(frame.Z), frame.Data["TileZ"]?.IntValue);
        });

        // Every entity stays strictly within the schematic bounding box
        Assert.All(schematic.Entities, entity =>
        {
            Assert.InRange(entity.X, 0.0, schematic.Width);
            Assert.InRange(entity.Y, 0.0, schematic.Height);
            Assert.InRange(entity.Z, 0.0, schematic.Length);
        });
    }

    [Fact]
    public void Build_CustomOptionsAgesMaterialsAndChestItems_AreApplied()
    {
        var creator = new CropFarmSchematicCreator
        {
            StackCount = 1,
            BeetrootMode = BeetrootHarvestMode.HungryVillagerBeetroot,
            WheatMode = WheatHarvestMode.HungryVillagerBread,
            InitialCropAge = 7,
            IncludeVillagers = false,
            IncludeItemFrames = false,
            IncludeLightningRod = false,
            BorderBlock = Minecraft.Blocks.DeepslateBricks,
            ChestHeaderStairsBlock = Minecraft.Blocks.DeepslateBrickStairs,
            FloorBlock = Minecraft.Blocks.PolishedAndesite,
            WallBlock = Minecraft.Blocks.LightGrayStainedGlass,
            RoofBlock = null,
            LightBlock = Minecraft.Blocks.SeaLantern,
            TrapdoorBlock = Minecraft.Blocks.SpruceTrapdoor,
            FenceBlock = Minecraft.Blocks.SpruceFence,
            BeetrootChestItems = [new ItemStack(Minecraft.Items.Beetroot, 16, slot: 0)],
            CarrotChestItems = [new ItemStack(Minecraft.Items.Carrot, 32, slot: 0)],
            PotatoChestItems = [new ItemStack(Minecraft.Items.Potato, 48, slot: 0)],
            WheatChestItems = [new ItemStack(Minecraft.Items.Bread, 24, slot: 0)]
        };

        var schematic = creator.Build();

        // Without roof or lightning spire: 2 + 1*4 = 6
        Assert.Equal(6, schematic.Height);
        Assert.Equal(Minecraft.Blocks.DeepslateBricks, schematic[0, 0, 1].Identifier);
        Assert.Equal(Minecraft.Blocks.DeepslateBrickStairs, schematic[6, 2, 1].Identifier);
        Assert.Equal(Minecraft.Blocks.PolishedAndesite, schematic[1, 2, 2].Identifier);
        Assert.Equal(Minecraft.Blocks.DeepslateBricks, schematic[0, 3, 1].Identifier);
        Assert.Equal(Minecraft.Blocks.LightGrayStainedGlass, schematic[0, 4, 1].Identifier);
        Assert.Equal(Minecraft.Blocks.SeaLantern, schematic[5, 5, 6].Identifier);
        Assert.Equal(Minecraft.Blocks.Hopper, schematic[10, 3, 6].Identifier);
        Assert.Equal(Minecraft.Blocks.SpruceTrapdoor, schematic[10, 4, 6].Identifier);
        Assert.Equal("true", schematic[10, 4, 6].GetProperty("open"));
        Assert.Equal(Minecraft.Blocks.SpruceTrapdoor, schematic[10, 5, 6].Identifier);
        Assert.Equal("false", schematic[10, 5, 6].GetProperty("open"));

        // Beetroot max age is 3 while wheat/carrots/potatoes reach 7
        Assert.Equal("3", schematic[1, 4, 2].GetProperty("age"));
        Assert.Equal("7", schematic[13, 4, 2].GetProperty("age"));
        Assert.Equal("7", schematic[1, 4, 12].GetProperty("age"));
        Assert.Equal("7", schematic[13, 4, 12].GetProperty("age"));

        // Villagers, item frames, and minecarts all omitted
        Assert.Empty(schematic.Entities);

        // Verify all 4 collection chest initial inventories
        Assert.Equal(Minecraft.Items.Beetroot, Assert.Single(schematic.GetItems(7, 1, 1)).Id);
        Assert.Equal(Minecraft.Items.Carrot, Assert.Single(schematic.GetItems(10, 1, 1)).Id);
        Assert.Equal(Minecraft.Items.Potato, Assert.Single(schematic.GetItems(13, 1, 1)).Id);
        Assert.Equal(Minecraft.Items.Bread, Assert.Single(schematic.GetItems(16, 1, 1)).Id);
    }

    [Fact]
    public void Create_InvalidConfiguration_ThrowsExpectedExceptions()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new CropFarmSchematicCreator { StackCount = 0 }.Create());

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new CropFarmSchematicCreator { Facing = Direction.Up }.Create());

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new CropFarmSchematicCreator { BeetrootMode = (BeetrootHarvestMode)99 }.Create());

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new CropFarmSchematicCreator { WheatMode = (WheatHarvestMode)99 }.Create());

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new CropFarmSchematicCreator { InitialCropAge = 8 }.Create());

        Assert.Throws<ArgumentException>(() =>
            new CropFarmSchematicCreator { RoofBlock = "  " }.Create());

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new CropFarmSchematicCreator
            {
                CarrotChestItems = [new ItemStack(Minecraft.Items.Carrot, count: 1, slot: 54)]
            }.Create());

        var farm = new CropFarmSchematicCreator { StackCount = 1 };
        var builder = SchematicBuilder.Create(farm.Width, farm.Height, farm.Length).Create(farm, 0, 0, 0);
        var built = builder.Build();
        Assert.Equal(Minecraft.Blocks.StoneBricks, built[0, 7, 1].Identifier);
        Assert.Equal(Minecraft.Blocks.Glass, built[1, 7, 2].Identifier);
        Assert.Equal(Minecraft.Blocks.LightningRod, built[11, farm.Height - 1, 11].Identifier);
        Assert.Throws<ArgumentOutOfRangeException>(() => builder.Create(farm, -1, 0, 0));
    }

    [Fact]
    public void SpongeAndLitematicaRoundtrips_PreserveCropsChestsItemFramesAndEntities()
    {
        var creator = new CropFarmSchematicCreator
        {
            StackCount = 3,
            Facing = Direction.East,
            WheatChestItems = [new ItemStack(Minecraft.Items.Wheat, count: 12, slot: 0)]
        };

        var schematic = creator.Build();

        byte[] spongeBytes = SchematicFile.WriteToBytes(schematic, SchematicFormat.SpongeV2);
        var loadedSponge = SchematicFile.Read(spongeBytes, SchematicFormat.SpongeV2);

        Assert.Equal(schematic.Width, loadedSponge.Width);
        Assert.Equal(schematic.Height, loadedSponge.Height);
        Assert.Equal(schematic.Length, loadedSponge.Length);
        Assert.Equal(32, loadedSponge.Entities.Count);
        Assert.Equal(8, loadedSponge.Entities.Count(e => e.IsItemFrame));
        Assert.Equal(Minecraft.Blocks.LightningRod, loadedSponge[10, 22, 11].Identifier);

        byte[] litematicBytes = SchematicFile.WriteToBytes(schematic, SchematicFormat.Litematica);
        var loadedLitematic = SchematicFile.Read(litematicBytes, SchematicFormat.Litematica);

        Assert.Equal(schematic.Width, loadedLitematic.Width);
        Assert.Equal(schematic.Height, loadedLitematic.Height);
        Assert.Equal(schematic.Length, loadedLitematic.Length);
        Assert.Equal(32, loadedLitematic.Entities.Count);
        Assert.Equal(8, loadedLitematic.Entities.Count(e => e.IsItemFrame));
        Assert.Equal(Minecraft.Blocks.LightningRod, loadedLitematic[10, 22, 11].Identifier);

        // Write default North-facing 3-stack schematic for inspection
        var defaultSchematic = new CropFarmSchematicCreator().Build();
        string spongePath = Path.Combine(SchematicCreatorTests.TestOutputDirectory, $"{defaultSchematic.Metadata.Name}.schem");
        SchematicFile.Write(defaultSchematic, spongePath, SchematicFormat.SpongeV2);
    }

    private static void AssertUnderFarmlandTrackAndUnlockedHoppers(Schematic schematic, params (int MinX, int MinZ)[] plotOrigins)
    {
        // Every straight segment on each 9x9 under-farmland track uses PoweredRail (65 powered + 16 curved corner Rail = 81)
        foreach ((int minX, int minZ) in plotOrigins)
        {
            int poweredCount = 0;
            int curvedCount = 0;
            for (int z = minZ; z < minZ + 9; z++)
            {
                for (int x = minX; x < minX + 9; x++)
                {
                    var rail = schematic[x, 3, z];
                    Assert.Equal("false", rail.GetProperty("waterlogged"));
                    if (rail.Identifier == Minecraft.Blocks.PoweredRail)
                    {
                        Assert.Equal("true", rail.GetProperty("powered"));
                        poweredCount++;
                    }
                    else
                    {
                        Assert.Equal(Minecraft.Blocks.Rail, rail.Identifier);
                        curvedCount++;
                    }
                }
            }

            Assert.Equal(65, poweredCount);
            Assert.Equal(16, curvedCount);
        }

        // No RedstoneBlock may be orthogonally adjacent to any Hopper (which would lock item collection)
        for (int y = 0; y < schematic.Height; y++)
        {
            for (int z = 0; z < schematic.Length; z++)
            {
                for (int x = 0; x < schematic.Width; x++)
                {
                    if (schematic[x, y, z].Identifier != Minecraft.Blocks.Hopper)
                    {
                        continue;
                    }

                    foreach ((int dx, int dy, int dz) in new[] { (1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1) })
                    {
                        int nx = x + dx;
                        int ny = y + dy;
                        int nz = z + dz;
                        if (nx >= 0 && nx < schematic.Width && ny >= 0 && ny < schematic.Height && nz >= 0 && nz < schematic.Length)
                        {
                            Assert.NotEqual(Minecraft.Blocks.RedstoneBlock, schematic[nx, ny, nz].Identifier);
                        }
                    }
                }
            }
        }
    }
}
