using fNbt;
using SchematicBuilderMC.Builder;
using SchematicBuilderMC.Enums;
using SchematicBuilderMC.Extensions;
using SchematicBuilderMC.Models;
using SchematicBuilderMC.Registries;
using SchematicBuilderMC.Schematics.Redstone.Internal;

namespace SchematicBuilderMC.Schematics.Farms;

/// <summary>
/// Generates a stackable automatic 4-crop farm schematic using the hungry villager mechanic.
/// Each stack contains four 9x9 hydrated farmland quadrants (beetroots, potatoes, carrots, and wheat)
/// arranged around a 3-block central handover spine with hungry villager booths, ceiling headroom trapdoors,
/// open crop-level stop trapdoors over dedicated collection hoppers, and sealed vertical hopper chutes
/// feeding dedicated front double chests (crops plus bone meal), two seed barrels with impulseSV seed sorters
/// overflowing (along with full crop-chest overflow) into a shared composter, and front item frames, topped by an elevated lightning rod
/// to prevent villagers from converting into witches.
/// </summary>
/// <remarks>
/// <para>
/// Carrots and potatoes use the hungry villager mechanic: each active handover cell (<c>u = 10</c> or <c>12</c>)
/// places a collection <see cref="Minecraft.Blocks.Hopper"/> at soil level (<c>ySoil</c>), an open
/// <see cref="Minecraft.Blocks.BambooTrapdoor"/> on the hungry-villager side at <c>yCrop</c> to stop thrown items
/// inside the hopper pickup zone, and a closed top-half <see cref="Minecraft.Blocks.BambooTrapdoor"/> at
/// <c>yHead</c> (<c>y = 6.8125</c> local). Because clearance below the top trapdoor is under <c>1.95</c> blocks,
/// neither farmer nor hungry villager can step onto the hopper while keeping <c>y = 6.0..6.8125</c> completely
/// clear for villager line-of-sight and <c>throwItem</c> trajectories within <c>distSqr &lt;= 4.0</c>.
/// Items are pulled immediately before villager pickup delay expires and routed down sealed vertical hopper
/// chutes inside the booth wall so lower-stack hungry villagers cannot intercept upper-stack drops.
/// </para>
/// <para>
/// Because beetroots and wheat drop separate seeds (<c>minecraft:beetroot_seeds</c> / <c>minecraft:wheat_seeds</c>)
/// that clog hungry-villager inventories (and wheat cannot be shared raw to nitwit hungry villagers),
/// <see cref="BeetrootMode"/> and <see cref="WheatMode"/> default to <see cref="BeetrootHarvestMode.HopperMinecartBeetroot"/>
/// and <see cref="WheatHarvestMode.HopperMinecartWheat"/>: under-farmland serpentine <see cref="Minecraft.Entities.HopperMinecart"/>
/// collectors paired with 8-slot seed-filled farmers harvest raw beetroots and wheat reliably. Both can still be
/// switched back to hungry-villager mode if desired.
/// </para>
/// <para>
/// Runtime prerequisites for peak farmer effectiveness: paste schematics with entities (<c>//paste -e</c>),
/// enable <c>/gamerule mobGriefing true</c>, keep simulation chunks loaded during daytime work ticks
/// (<c>02000-09000</c>), avoid nearby unclaimed composters or reachable villagers outside the enclosure,
/// keep all 8 slots of seed-harvesting farmers full of matching seeds, and keep <see cref="IncludeLightningRod"/> enabled.
/// </para>
/// </remarks>
public sealed class CropFarmSchematicCreator : SchematicCreator
{
    private const int FrontPadding = 1; // Reserves v = 0 as air for the chest item frames
    private const int LateralSpan = 23;
    private const int FarmDepthSpan = 21;
    private const int DepthSpan = FrontPadding + FarmDepthSpan;
    private const int FrontWallV = FrontPadding;
    private const int NorthWindowV = FrontPadding + 5;
    private const int MiddleWallV = FrontPadding + 10;
    private const int SouthWindowV = FrontPadding + 15;
    private const int BackWallV = FrontPadding + 20;
    private const int CollectionHeight = 8;
    private const int PlotSize = 9;
    private const int MaxVillagerInventorySlots = 8;
    private const int LightningRodSpireHeight = 5; // 4-block pillar + rod keeps lightning >= 4 blocks above top ceiling
    private const int SeedFilterCount = 41;

    private static readonly (int LocalU, int LocalV)[] PlotCeilingLightOffsets =
    [
        (2, 2), (6, 2),
        (2, 6), (6, 6)
    ];

    private static readonly int[] BarrelFrontUs = [3, 4];
    private static readonly int[] ChestFrontUs = [6, 7, 9, 10, 12, 13, 15, 16, 18, 19];

    private static readonly (int StartU, int StartV, CropType Crop, int FarmerOffsetU, int FarmerOffsetV)[] Quadrants =
    [
        (1, FrontPadding + 1, CropType.Beetroots, 5, 4),
        (13, FrontPadding + 1, CropType.Potatoes, 3, 4),
        (1, FrontPadding + 11, CropType.Carrots, 5, 4),
        (13, FrontPadding + 11, CropType.Wheat, 3, 4)
    ];

    /// <summary>
    /// Number of stacked 4-crop farming layers (minimum 1, default 3).
    /// </summary>
    public int StackCount { get; set; } = 3;

    /// <summary>
    /// Side of the farm where the four dedicated crop double chests face
    /// (<see cref="Direction.North"/>, <see cref="Direction.South"/>, <see cref="Direction.East"/>, or <see cref="Direction.West"/>).
    /// Defaults to <see cref="Direction.North"/>.
    /// </summary>
    public Direction Facing { get; set; } = Direction.North;

    /// <summary>
    /// Harvesting mode for the beetroot quadrant (default <see cref="BeetrootHarvestMode.HopperMinecartBeetroot"/>).
    /// </summary>
    public BeetrootHarvestMode BeetrootMode { get; set; } = BeetrootHarvestMode.HopperMinecartBeetroot;

    /// <summary>
    /// Harvesting mode for the wheat quadrant (default <see cref="WheatHarvestMode.HopperMinecartWheat"/>).
    /// </summary>
    public WheatHarvestMode WheatMode { get; set; } = WheatHarvestMode.HopperMinecartWheat;

    /// <summary>
    /// Initial growth age (0..7) of planted crops (default <c>0</c>; beetroots are clamped to their max age of <c>3</c>).
    /// </summary>
    public int InitialCropAge { get; set; }

    /// <summary>
    /// Whether to spawn the farmer and hungry villager entities in each stack (default <c>true</c>).
    /// </summary>
    public bool IncludeVillagers { get; set; } = true;

    /// <summary>
    /// Whether to attach item frames on the four front double chests indicating their contents (default <c>true</c>).
    /// </summary>
    public bool IncludeItemFrames { get; set; } = true;

    /// <summary>
    /// Whether to place an elevated <see cref="Minecraft.Blocks.LightningRod"/> spire centered above the farm
    /// so lightning cannot convert villagers into witches (default <c>true</c>).
    /// </summary>
    public bool IncludeLightningRod { get; set; } = true;

    /// <summary>
    /// Block identifier used for the base floor, collection-layer framing, stack perimeter trim, and lightning-rod spire
    /// (default <see cref="Minecraft.Blocks.StoneBricks"/>).
    /// </summary>
    public string BorderBlock { get; set; } = Minecraft.Blocks.StoneBricks;

    /// <summary>
    /// Stair block identifier placed directly above the four front double chests so they can be opened
    /// (default <see cref="Minecraft.Blocks.StoneBrickStairs"/>).
    /// </summary>
    public string ChestHeaderStairsBlock { get; set; } = Minecraft.Blocks.StoneBrickStairs;

    /// <summary>
    /// Block identifier used for inter-stack support floors, safe throwing ledges, and villager booth floors
    /// (default <see cref="Minecraft.Blocks.SmoothStone"/>).
    /// </summary>
    public string FloorBlock { get; set; } = Minecraft.Blocks.SmoothStone;

    /// <summary>
    /// Block identifier used for the 2-block-high enclosure walls around each farming quadrant and hungry villager booth
    /// (default <see cref="Minecraft.Blocks.Glass"/>).
    /// </summary>
    public string WallBlock { get; set; } = Minecraft.Blocks.Glass;

    /// <summary>
    /// Roof block placed across the interior of the final stack (default <see cref="Minecraft.Blocks.Glass"/>; <c>null</c> omits the roof).
    /// </summary>
    public string? RoofBlock { get; set; } = Minecraft.Blocks.Glass;

    /// <summary>
    /// Light block placed above each composter and embedded in stack ceilings to maintain light &gt;= 9 across all crops
    /// (default <see cref="Minecraft.Blocks.Glowstone"/>).
    /// </summary>
    public string LightBlock { get; set; } = Minecraft.Blocks.Glowstone;

    /// <summary>
    /// Trapdoor block placed open at soil level in the throwing drop shafts
    /// (default <see cref="Minecraft.Blocks.BambooTrapdoor"/>).
    /// </summary>
    public string TrapdoorBlock { get; set; } = Minecraft.Blocks.BambooTrapdoor;

    /// <summary>
    /// Fence block placed at crop level between each farmer throwing ledge and drop shaft
    /// (default <see cref="Minecraft.Blocks.BambooFence"/>).
    /// </summary>
    public string FenceBlock { get; set; } = Minecraft.Blocks.BambooFence;

    /// <summary>
    /// Optional initial inventory items placed in the beetroots double chest (slots 0..53, counts 1..64).
    /// </summary>
    public IReadOnlyList<ItemStack>? BeetrootChestItems { get; set; }

    /// <summary>
    /// Optional initial inventory items placed in the carrots double chest (slots 0..53, counts 1..64).
    /// </summary>
    public IReadOnlyList<ItemStack>? CarrotChestItems { get; set; }

    /// <summary>
    /// Optional initial inventory items placed in the wheat/bread double chest (slots 0..53, counts 1..64).
    /// </summary>
    public IReadOnlyList<ItemStack>? WheatChestItems { get; set; }

    /// <summary>
    /// Optional initial inventory items placed in the potatoes double chest (slots 0..53, counts 1..64).
    /// </summary>
    public IReadOnlyList<ItemStack>? PotatoChestItems { get; set; }

    /// <summary>
    /// Optional initial inventory items placed in the beetroot seeds barrel (slots 0..26, counts 1..64).
    /// </summary>
    public IReadOnlyList<ItemStack>? BeetrootSeedBarrelItems { get; set; }

    /// <summary>
    /// Optional initial inventory items placed in the wheat seeds barrel (slots 0..26, counts 1..64).
    /// </summary>
    public IReadOnlyList<ItemStack>? WheatSeedBarrelItems { get; set; }

    /// <summary>
    /// Optional initial inventory items placed in the bone meal double chest fed by the seed composter (slots 0..53, counts 1..64).
    /// </summary>
    public IReadOnlyList<ItemStack>? BoneMealChestItems { get; set; }

    private bool UseBeetrootMinecart => BeetrootMode == BeetrootHarvestMode.HopperMinecartBeetroot;

    private bool UseWheatMinecart => WheatMode == WheatHarvestMode.HopperMinecartWheat;

    private int StackHeight => (UseBeetrootMinecart || UseWheatMinecart) ? 5 : 4;

    private int BaseRoofY => CollectionHeight + (StackCount * StackHeight);

    private Rotation FacingRotation => Facing switch
    {
        Direction.North => Rotation.None,
        Direction.East => Rotation.Clockwise90,
        Direction.South => Rotation.Clockwise180,
        Direction.West => Rotation.Clockwise270,
        _ => throw new ArgumentOutOfRangeException(nameof(Facing), Facing, "Facing must be horizontal.")
    };

    /// <summary>
    /// Total schematic width along the X axis.
    /// </summary>
    public int Width => Facing is Direction.North or Direction.South ? LateralSpan : DepthSpan;

    /// <summary>
    /// Total schematic height along the Y axis.
    /// </summary>
    public int Height => IncludeLightningRod
        ? BaseRoofY + LightningRodSpireHeight + 1
        : BaseRoofY + (RoofBlock != null ? 1 : 0);

    /// <summary>
    /// Total schematic length along the Z axis.
    /// </summary>
    public int Length => Facing is Direction.North or Direction.South ? DepthSpan : LateralSpan;

    /// <summary>
    /// Configures <see cref="StackCount"/> and returns this creator instance.
    /// </summary>
    public CropFarmSchematicCreator WithStackCount(int stackCount)
    {
        StackCount = stackCount;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Facing"/> and returns this creator instance.
    /// </summary>
    public CropFarmSchematicCreator WithFacing(Direction facing)
    {
        Facing = facing;
        return this;
    }

    /// <summary>
    /// Configures <see cref="BeetrootMode"/> and returns this creator instance.
    /// </summary>
    public CropFarmSchematicCreator WithBeetrootMode(BeetrootHarvestMode beetrootMode)
    {
        BeetrootMode = beetrootMode;
        return this;
    }

    /// <summary>
    /// Configures <see cref="WheatMode"/> and returns this creator instance.
    /// </summary>
    public CropFarmSchematicCreator WithWheatMode(WheatHarvestMode wheatMode)
    {
        WheatMode = wheatMode;
        return this;
    }

    /// <summary>
    /// Configures <see cref="InitialCropAge"/> and returns this creator instance.
    /// </summary>
    public CropFarmSchematicCreator WithInitialCropAge(int initialCropAge)
    {
        InitialCropAge = initialCropAge;
        return this;
    }

    /// <summary>
    /// Configures <see cref="IncludeVillagers"/> and returns this creator instance.
    /// </summary>
    public CropFarmSchematicCreator WithVillagers(bool includeVillagers = true)
    {
        IncludeVillagers = includeVillagers;
        return this;
    }

    /// <summary>
    /// Configures <see cref="IncludeItemFrames"/> and returns this creator instance.
    /// </summary>
    public CropFarmSchematicCreator WithItemFrames(bool includeItemFrames = true)
    {
        IncludeItemFrames = includeItemFrames;
        return this;
    }

    /// <summary>
    /// Configures <see cref="IncludeLightningRod"/> and returns this creator instance.
    /// </summary>
    public CropFarmSchematicCreator WithLightningRod(bool includeLightningRod = true)
    {
        IncludeLightningRod = includeLightningRod;
        return this;
    }

    /// <summary>
    /// Configures <see cref="RoofBlock"/> and returns this creator instance.
    /// </summary>
    public CropFarmSchematicCreator WithRoofBlock(string? roofBlock)
    {
        RoofBlock = roofBlock;
        return this;
    }

    /// <summary>
    /// Configures <see cref="WallBlock"/> and returns this creator instance.
    /// </summary>
    public CropFarmSchematicCreator WithWallBlock(string wallBlock)
    {
        WallBlock = wallBlock;
        return this;
    }

    /// <summary>
    /// Configures <see cref="LightBlock"/> and returns this creator instance.
    /// </summary>
    public CropFarmSchematicCreator WithLightBlock(string lightBlock)
    {
        LightBlock = lightBlock;
        return this;
    }

    /// <summary>
    /// Places the stackable 4-crop farm into an existing <see cref="SchematicBuilder"/> starting at (startX, startY, startZ),
    /// extending its dimensions automatically if needed.
    /// </summary>
    public override SchematicBuilder Place(SchematicBuilder builder, int startX = 0, int startY = 0, int startZ = 0)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ValidateConfiguration();
        EnsurePlacementBounds(builder, startX, startY, startZ, Width, Height, Length);

        PlaceCollectionLayer(builder, startX, startY, startZ);

        for (int stackIndex = 0; stackIndex < StackCount; stackIndex++)
        {
            int yBase = CollectionHeight + (stackIndex * StackHeight);
            bool isTopStack = stackIndex == StackCount - 1;
            PlaceStack(builder, startX, startY, startZ, yBase, isTopStack);
        }

        if (RoofBlock != null)
        {
            PlaceRoof(builder, startX, startY, startZ, BaseRoofY, RoofBlock);
        }

        if (IncludeLightningRod)
        {
            PlaceLightningProtection(builder, startX, startY, startZ, BaseRoofY);
        }

        return builder;
    }

    /// <summary>
    /// Creates a new schematic containing this stackable 4-crop farm.
    /// </summary>
    public override SchematicBuilder Create()
    {
        ValidateConfiguration();

        var builder = SchematicBuilder.Create(Width, Height, Length)
            .WithRotation(Rotation)
            .WithOffset(0, 0, 0)
            .WithName("Crop Farm")
            .WithAuthor("SchematicBuilderMC")
            .WithDescription($"A {StackCount}-stack hungry villager 4-crop farm (beetroot, carrots, potatoes, wheat) facing {Facing}.");

        return Place(builder, 0, 0, 0);
    }

    private void PlaceCollectionLayer(SchematicBuilder builder, int startX, int startY, int startZ)
    {
        // y = 0: solid base floor across the 23x21 farm footprint (leaving v = 0 air apron clear)
        for (int v = FrontWallV; v <= BackWallV; v++)
        {
            for (int u = 0; u < LateralSpan; u++)
            {
                builder.SetBlock(MapPosition(startX, startY, startZ, u, 0, v), BorderBlock);
            }
        }

        // y = 1..6: perimeter walls around the collection/sorting basement (leaving front chests & barrels open)
        for (int y = 1; y < CollectionHeight; y++)
        {
            for (int u = 0; u < LateralSpan; u++)
            {
                bool isFrontContainerSlot = y == 1 && (BarrelFrontUs.Contains(u) || ChestFrontUs.Contains(u));
                bool isChestStairHeader = y == 2 && ChestFrontUs.Contains(u);
                if (!isFrontContainerSlot && !isChestStairHeader)
                {
                    builder.SetBlock(MapPosition(startX, startY, startZ, u, y, FrontWallV), BorderBlock);
                }

                builder.SetBlock(MapPosition(startX, startY, startZ, u, y, BackWallV), BorderBlock);
            }

            for (int v = FrontWallV + 1; v < BackWallV; v++)
            {
                builder.SetBlock(MapPosition(startX, startY, startZ, 0, y, v), BorderBlock);
                builder.SetBlock(MapPosition(startX, startY, startZ, LateralSpan - 1, y, v), BorderBlock);
            }
        }

        // Upside-down stairs (half=top) at y = 2 directly above all 5 front double chests so they can open cleanly
        var headerStair = ChestHeaderStairsBlock
            .WithFacing(Direction.South)
            .WithHalf(BlockHalf.Top)
            .WithStairsShape(StairsShape.Straight)
            .WithWaterlogged(false)
            .Rotate(FacingRotation);

        foreach (int chestU in ChestFrontUs)
        {
            builder.SetBlock(MapPosition(startX, startY, startZ, chestU, 2, FrontWallV), headerStair);
        }

        string wheatChestLabelItem = WheatMode == WheatHarvestMode.HopperMinecartWheat
            ? Minecraft.Items.Wheat
            : Minecraft.Items.Bread;

        // Seed barrels (3..4) and 5 dedicated front double chests (6..7, 9..10, 12..13, 15..16, 18..19)
        PlaceSeedSorterSlice(builder, startX, startY, startZ, u: 3, Minecraft.Items.BeetrootSeeds, Direction.West, BeetrootSeedBarrelItems);
        PlaceSeedSorterSlice(builder, startX, startY, startZ, u: 4, Minecraft.Items.WheatSeeds, Direction.East, WheatSeedBarrelItems);
        PlaceDoubleChest(builder, startX, startY, startZ, leftU: 6, rightU: 7, BeetrootChestItems, Minecraft.Items.Beetroot);
        PlaceDoubleChest(builder, startX, startY, startZ, leftU: 9, rightU: 10, CarrotChestItems, Minecraft.Items.Carrot);
        PlaceDoubleChest(builder, startX, startY, startZ, leftU: 12, rightU: 13, PotatoChestItems, Minecraft.Items.Potato);
        PlaceDoubleChest(builder, startX, startY, startZ, leftU: 15, rightU: 16, WheatChestItems, wheatChestLabelItem);
        PlaceDoubleChest(builder, startX, startY, startZ, leftU: 18, rightU: 19, BoneMealChestItems, Minecraft.Items.BoneMeal);

        // Shared Composter at (19, 2, 2) draining directly via (19, 1, 2) into the Bone Meal chest (19, 1, 1)
        SetHopper(builder, startX, startY, startZ, 19, 1, 2, Direction.North);
        builder.SetBlock(MapPosition(startX, startY, startZ, 19, 2, 2), Minecraft.Blocks.Composter.WithLevel(0));
        SetHopper(builder, startX, startY, startZ, 19, 3, 2, Direction.Down);

        // Overflow lines at y = 3 when seed barrels & feed hoppers fill:
        // - Beetroot seeds from (3, 3, 2) -> West -> (1, 3, 2) -> South -> (1, 3, 9) -> East -> (19, 3, 9) -> North -> (19, 3, 2)
        //   (v = 9 stays >= 2 blocks clear of sorter dust at v = 7)
        SetHopper(builder, startX, startY, startZ, 2, 3, 2, Direction.West);
        for (int v = 2; v <= 8; v++)
        {
            SetHopper(builder, startX, startY, startZ, 1, 3, v, Direction.South);
        }
        for (int u = 1; u <= 18; u++)
        {
            SetHopper(builder, startX, startY, startZ, u, 3, 9, Direction.East);
        }
        for (int v = 9; v >= 3; v--)
        {
            SetHopper(builder, startX, startY, startZ, 19, 3, v, Direction.North);
        }

        // - Wheat seeds from (4, 3, 2) -> East straight along v = 2 -> (19, 3, 2)
        for (int u = 5; u <= 18; u++)
        {
            SetHopper(builder, startX, startY, startZ, u, 3, 2, Direction.East);
        }

        // 1. NW Beetroots: Stack 0 chute enters at y = 7 -> y = 6 passes over BeetrootSeeds filter (3, 5, 3) then drops at (7, 6..1, 4) -> chest (7, 1, 1)
        if (UseBeetrootMinecart)
        {
            SetHopper(builder, startX, startY, startZ, 10, 7, NorthWindowV, Direction.Down);
        }
        else
        {
            SetHopper(builder, startX, startY, startZ, 10, 7, NorthWindowV - 1, Direction.Down);
            SetHopper(builder, startX, startY, startZ, 10, 6, NorthWindowV - 1, Direction.South);
        }
        for (int u = 10; u >= 3; u--)
        {
            SetHopper(builder, startX, startY, startZ, u, 6, NorthWindowV, Direction.West);
        }
        for (int v = NorthWindowV; v >= 3; v--)
        {
            SetHopper(builder, startX, startY, startZ, 2, 6, v, Direction.North);
        }
        SetHopper(builder, startX, startY, startZ, 2, 6, 2, Direction.East);
        SetHopper(builder, startX, startY, startZ, 3, 6, 2, Direction.South);
        SetHopper(builder, startX, startY, startZ, 3, 6, 3, Direction.South);
        for (int u = 3; u <= 6; u++)
        {
            SetHopper(builder, startX, startY, startZ, u, 6, 4, Direction.East);
        }
        PlaceCropDropWithComposterOverflow(builder, startX, startY, startZ, dropU: 7, topY: 6, dropV: 4);
        for (int v = 4; v >= FrontWallV + 1; v--)
        {
            SetHopper(builder, startX, startY, startZ, 7, 1, v, Direction.North);
        }

        // 2. SW Carrots: drops down (10, 7..1, 15) -> chest (10, 1, 1); overflows at (10, 3, 15) North -> (10, 3, 9) -> Composter
        PlaceCropDropWithComposterOverflow(builder, startX, startY, startZ, dropU: 10, topY: 7, dropV: SouthWindowV - 1);
        SetHopper(builder, startX, startY, startZ, 10, 1, SouthWindowV - 1, Direction.South);
        SetHopper(builder, startX, startY, startZ, 10, 1, SouthWindowV, Direction.East);
        for (int v = SouthWindowV; v >= FrontWallV + 2; v--)
        {
            SetHopper(builder, startX, startY, startZ, 11, 1, v, Direction.North);
        }
        SetHopper(builder, startX, startY, startZ, 11, 1, FrontWallV + 1, Direction.West);
        SetHopper(builder, startX, startY, startZ, 10, 1, FrontWallV + 1, Direction.North);

        // 3. NE Potatoes: drops down (12, 7..1, 5) -> chest (13, 1, 1); overflows at (12, 3, 5) South -> (12, 3, 9) -> Composter
        PlaceCropDropWithComposterOverflow(builder, startX, startY, startZ, dropU: 12, topY: 7, dropV: NorthWindowV - 1);
        SetHopper(builder, startX, startY, startZ, 12, 1, NorthWindowV - 1, Direction.South);
        SetHopper(builder, startX, startY, startZ, 12, 1, NorthWindowV, Direction.East);
        for (int v = NorthWindowV; v >= FrontWallV + 1; v--)
        {
            SetHopper(builder, startX, startY, startZ, 13, 1, v, Direction.North);
        }

        // 4. SE Wheat/Bread: Stack 0 chute enters at y = 7 -> y = 6 passes over WheatSeeds filter (4, 5, 3) then drops at (15, 6..1, 3) -> chest (15, 1, 1)
        if (UseWheatMinecart)
        {
            SetHopper(builder, startX, startY, startZ, 12, 7, SouthWindowV, Direction.Down);
        }
        else
        {
            SetHopper(builder, startX, startY, startZ, 12, 7, SouthWindowV - 1, Direction.Down);
            SetHopper(builder, startX, startY, startZ, 12, 6, SouthWindowV - 1, Direction.South);
        }
        SetHopper(builder, startX, startY, startZ, 12, 6, SouthWindowV, Direction.East);
        SetHopper(builder, startX, startY, startZ, 13, 6, SouthWindowV, Direction.East);
        for (int v = SouthWindowV; v >= 3; v--)
        {
            SetHopper(builder, startX, startY, startZ, 14, 6, v, Direction.North);
        }
        for (int u = 14; u >= 5; u--)
        {
            SetHopper(builder, startX, startY, startZ, u, 6, 2, Direction.West);
        }
        SetHopper(builder, startX, startY, startZ, 4, 6, 2, Direction.South);
        for (int u = 4; u <= 14; u++)
        {
            SetHopper(builder, startX, startY, startZ, u, 6, 3, Direction.East);
        }
        PlaceCropDropWithComposterOverflow(builder, startX, startY, startZ, dropU: 15, topY: 6, dropV: 3);
        for (int v = 3; v >= FrontWallV + 1; v--)
        {
            SetHopper(builder, startX, startY, startZ, 15, 1, v, Direction.North);
        }
    }

    private void PlaceCropDropWithComposterOverflow(
        SchematicBuilder builder,
        int startX,
        int startY,
        int startZ,
        int dropU,
        int topY,
        int dropV)
    {
        const int overflowTrunkV = 9;
        for (int y = topY; y >= 4; y--)
        {
            SetHopper(builder, startX, startY, startZ, dropU, y, dropV, Direction.Down);
        }

        // At y = 3, point sideways toward the shared v = 9 overflow trunk while (dropU, 2, dropV) directly underneath
        // pulls every item down into the crop chest until the chest and feed hoppers are full.
        if (dropV < overflowTrunkV)
        {
            for (int v = dropV; v < overflowTrunkV; v++)
            {
                SetHopper(builder, startX, startY, startZ, dropU, 3, v, Direction.South);
            }
        }
        else
        {
            for (int v = dropV; v > overflowTrunkV; v--)
            {
                SetHopper(builder, startX, startY, startZ, dropU, 3, v, Direction.North);
            }
        }

        SetHopper(builder, startX, startY, startZ, dropU, 2, dropV, Direction.Down);
    }

    private void PlaceSeedSorterSlice(
        SchematicBuilder builder,
        int startX,
        int startY,
        int startZ,
        int u,
        string seedItemId,
        Direction overflowDirection,
        IReadOnlyList<ItemStack>? barrelItems)
    {
        // Front barrel at (u, 1, 1) + 2-hopper vertical feed (u, 2, 2) -> (u, 1, 2) -> barrel
        var barrelPos = MapPosition(startX, startY, startZ, u, 1, FrontWallV);
        builder.SetBlock(barrelPos, Minecraft.Blocks.Barrel.WithFacing(Facing).WithOpen(false));
        ItemStack[] clonedBarrelItems = barrelItems is { Count: > 0 } ? barrelItems.Select(item => item.Clone()).ToArray() : [];
        builder.SetContainer(Minecraft.Blocks.Barrel, Minecraft.BlockEntities.Barrel, barrelPos, clonedBarrelItems);

        if (IncludeItemFrames)
        {
            PlaceChestItemFrame(builder, startX, startY, startZ, u, seedItemId);
        }

        SetHopper(builder, startX, startY, startZ, u, 1, 2, Direction.North);
        SetHopper(builder, startX, startY, startZ, u, 2, 2, Direction.Down);

        // Overflow splitter at (u, 3, 2): while (u, 2, 2) below has room it pulls all seeds down; once full, redirects sideways
        SetHopper(builder, startX, startY, startZ, u, 3, 2, overflowDirection);
        SetHopper(builder, startX, startY, startZ, u, 4, 2, Direction.Down);

        // ImpulseSV 1-wide overflow-safe sorter (y = 2..5, v = 3..7):
        // Comparator at (u, 5, 4) reads Filter F at (u, 5, 3) [41 seeds + 4 named blockers] -> Dust(5,5), Dust(5,6), Dust(4,7)
        // -> Repeater(3,6) -> Solid(3,5) -> WallTorch(3,4) -> strongly powers Solid(4,4) -> locks Extract E(4,3)
        var filterInventory = new ItemStack[5];
        filterInventory[0] = new ItemStack(seedItemId, SeedFilterCount, slot: 0);
        for (byte slot = 1; slot <= 4; slot++)
        {
            filterInventory[slot] = new ItemStack(Minecraft.Items.Stick, 1, slot: slot).WithDisplayName("Filter");
        }

        SetHopper(builder, startX, startY, startZ, u, 5, 3, Direction.South, enabled: true, filterInventory);
        CircuitLayout.SetComparator(
            builder,
            MapPosition(startX, startY, startZ, u, 5, 4),
            Direction.South.Rotate(FacingRotation),
            subtractMode: false,
            powered: true);

        builder.SetBlock(MapPosition(startX, startY, startZ, u, 4, 4), FloorBlock);
        builder.SetBlock(MapPosition(startX, startY, startZ, u, 4, 5), FloorBlock);
        builder.SetBlock(MapPosition(startX, startY, startZ, u, 4, 6), FloorBlock);

        builder.SetBlock(MapPosition(startX, startY, startZ, u, 5, 5), CreateDustWire(north: "side", south: "side", power: 2));
        builder.SetBlock(MapPosition(startX, startY, startZ, u, 5, 6), CreateDustWire(north: "side", south: "side", power: 1));
        builder.SetBlock(MapPosition(startX, startY, startZ, u, 4, 7), CreateDustWire(north: "up", south: "none", power: 0));

        SetHopper(builder, startX, startY, startZ, u, 4, 3, Direction.North, enabled: false);

        builder.SetBlock(
            MapPosition(startX, startY, startZ, u, 3, 4),
            Minecraft.Blocks.RedstoneWallTorch.WithFacing(Direction.North.Rotate(FacingRotation)).WithLit(true));
        builder.SetBlock(MapPosition(startX, startY, startZ, u, 3, 5), FloorBlock);
        CircuitLayout.SetRepeater(
            builder,
            MapPosition(startX, startY, startZ, u, 3, 6),
            Direction.North.Rotate(FacingRotation),
            delay: 1,
            locked: false,
            powered: false);
        builder.SetBlock(MapPosition(startX, startY, startZ, u, 3, 7), FloorBlock);

        builder.SetBlock(MapPosition(startX, startY, startZ, u, 2, 5), FloorBlock);
        builder.SetBlock(MapPosition(startX, startY, startZ, u, 2, 6), FloorBlock);
        builder.SetBlock(MapPosition(startX, startY, startZ, u, 2, 7), FloorBlock);
    }

    private BlockState CreateDustWire(string north, string south, int power) =>
        Minecraft.Blocks.RedstoneWire
            .WithProperty("north", north)
            .WithProperty("east", "none")
            .WithProperty("south", south)
            .WithProperty("west", "none")
            .WithPower(power)
            .Rotate(FacingRotation);

    private void PlaceStack(SchematicBuilder builder, int startX, int startY, int startZ, int yBase, bool isTopStack)
    {
        bool useUnderRailLayer = UseBeetrootMinecart || UseWheatMinecart;
        int ySupport = yBase;
        int yRail = yBase + 1;
        int ySoil = useUnderRailLayer ? yBase + 2 : yBase + 1;
        int yCrop = ySoil + 1;
        int yHead = ySoil + 2;

        // 1. Sub-floor / ceiling of previous stack (plus rail floor if beetroot or wheat uses a HopperMinecart collector)
        PlaceSupportLayer(builder, startX, startY, startZ, ySupport, placeMinecartChutes: useUnderRailLayer);
        if (useUnderRailLayer)
        {
            PlaceUnderFarmlandRailLayer(builder, startX, startY, startZ, ySupport, yRail);
        }

        // 2. Soil-level solid framing (no glass on soil level) and 2-high enclosure walls
        PlaceSoilFraming(builder, startX, startY, startZ, ySoil);
        PlaceEnclosureWalls(builder, startX, startY, startZ, yCrop);
        PlaceEnclosureWalls(builder, startX, startY, startZ, yHead);

        // 3. 3-wide handover spine with hungry villager booths, ceiling/stop trapdoors, and sealed vertical hopper chutes
        PlaceSpine(builder, startX, startY, startZ, ySoil, yCrop, yHead, isTopStack);

        // 4. Four 9x9 crop quadrants (water center, farmland, composter, composter light, crops, farmers)
        foreach (var (startU, startV, crop, farmerOffsetU, farmerOffsetV) in Quadrants)
        {
            PlaceCropQuadrant(builder, startX, startY, startZ, startU, startV, crop, ySoil, yCrop, yHead);

            if (IncludeVillagers)
            {
                string? fillSeedItemId = crop switch
                {
                    CropType.Beetroots when UseBeetrootMinecart => Minecraft.Items.BeetrootSeeds,
                    CropType.Wheat when UseWheatMinecart => Minecraft.Items.WheatSeeds,
                    _ => null
                };
                var farmer = CreateFarmerVillager(fillSeedItemId);
                var farmerPos = MapPosition(startX, startY, startZ, startU + farmerOffsetU, yCrop, startV + farmerOffsetV);
                builder.AddEntity(farmerPos, farmer);
            }
        }
    }

    private void PlaceSupportLayer(
        SchematicBuilder builder,
        int startX,
        int startY,
        int startZ,
        int ySupport,
        bool placeMinecartChutes)
    {
        for (int v = FrontWallV; v <= BackWallV; v++)
        {
            for (int u = 0; u < LateralSpan; u++)
            {
                bool isPerimeter = u == 0 || u == LateralSpan - 1 || v == FrontWallV || v == BackWallV;
                string blockId = isPerimeter ? BorderBlock : FloorBlock;
                builder.SetBlock(MapPosition(startX, startY, startZ, u, ySupport, v), blockId);
            }
        }

        PlacePlotCeilingLights(builder, startX, startY, startZ, ySupport);

        // Vertical hopper chutes for hungry-villager wall shafts (v = windowV - 1) and minecart collector chutes (v = windowV)
        PlaceSpineVerticalChutes(builder, startX, startY, startZ, ySupport, placeMinecartChutes);
    }

    private void PlaceUnderFarmlandRailLayer(SchematicBuilder builder, int startX, int startY, int startZ, int yCeilingBelow, int yRail)
    {
        int nwStartV = FrontPadding + 1;
        int nwEndV = FrontPadding + 9;
        int seStartV = FrontPadding + 11;
        int seEndV = FrontPadding + 19;

        for (int v = FrontWallV; v <= BackWallV; v++)
        {
            for (int u = 0; u < LateralSpan; u++)
            {
                bool isPerimeter = u == 0 || u == LateralSpan - 1 || v == FrontWallV || v == BackWallV;
                bool isNwRailPlot = UseBeetrootMinecart && u is >= 1 and <= 9 && v >= nwStartV && v <= nwEndV;
                bool isSeRailPlot = UseWheatMinecart && u is >= 13 and <= 21 && v >= seStartV && v <= seEndV;

                if (!isNwRailPlot && !isSeRailPlot)
                {
                    builder.SetBlock(
                        MapPosition(startX, startY, startZ, u, yRail, v),
                        isPerimeter ? BorderBlock : FloorBlock);
                }
            }
        }

        // Route vertical hopper chutes through yRail
        PlaceSpineVerticalChutes(builder, startX, startY, startZ, yRail, placeMinecartChutes: true);

        if (UseBeetrootMinecart)
        {
            PlaceUnderFarmlandRailPlot(
                builder, startX, startY, startZ, yCeilingBelow, yRail,
                plotStartU: 1, plotStartV: nwStartV, windowV: NorthWindowV, unloadOnWestEdge: false);
        }

        if (UseWheatMinecart)
        {
            PlaceUnderFarmlandRailPlot(
                builder, startX, startY, startZ, yCeilingBelow, yRail,
                plotStartU: 13, plotStartV: seStartV, windowV: SouthWindowV, unloadOnWestEdge: true);
        }
    }

    private void PlaceUnderFarmlandRailPlot(
        SchematicBuilder builder,
        int startX,
        int startY,
        int startZ,
        int yCeilingBelow,
        int yRail,
        int plotStartU,
        int plotStartV,
        int windowV,
        bool unloadOnWestEdge)
    {
        int plotEndU = plotStartU + PlotSize - 1;
        int plotEndV = plotStartV + PlotSize - 1;
        int unloadU = unloadOnWestEdge ? plotStartU : plotEndU;
        Direction stepToChute = unloadOnWestEdge ? Direction.West : Direction.East;

        // Unloading hopper line in yCeilingBelow from (unloadU, plotStartV) -> South -> (unloadU, windowV) -> spine chute
        for (int v = plotStartV; v < windowV; v++)
        {
            SetHopper(builder, startX, startY, startZ, unloadU, yCeilingBelow, v, Direction.South);
        }
        SetHopper(builder, startX, startY, startZ, unloadU, yCeilingBelow, windowV, stepToChute);

        // Redstone blocks along midRedstoneU (offset = 4) power every powered_rail within <= 4 blocks while staying >= 2 blocks clear of all hoppers and lights
        int midRedstoneU = unloadOnWestEdge ? plotStartU + 4 : plotEndU - 4;
        for (int v = plotStartV; v <= plotEndV; v++)
        {
            builder.SetBlock(MapPosition(startX, startY, startZ, midRedstoneU, yCeilingBelow, v), Minecraft.Blocks.RedstoneBlock);
        }

        // Serpentine rail track across all 81 cells under the farmland
        for (int row = 0; row < PlotSize; row++)
        {
            int v = plotStartV + row;
            for (int offset = 0; offset < PlotSize; offset++)
            {
                int u = unloadOnWestEdge ? unloadU + offset : unloadU - offset;
                BlockState railState = GetSerpentineRailState(offset, row, unloadOnWestEdge);
                builder.SetBlock(MapPosition(startX, startY, startZ, u, yRail, v), railState.Rotate(FacingRotation));
            }
        }

        var cartPos = MapPosition(startX, startY, startZ, unloadU, yRail, plotStartV);
        builder.AddMinecart(cartPos.X + 0.5, cartPos.Y + 0.0625, cartPos.Z + 0.5, minecartType: Minecraft.Entities.HopperMinecart);
    }

    private void PlaceSpineVerticalChutes(
        SchematicBuilder builder,
        int startX,
        int startY,
        int startZ,
        int y,
        bool placeMinecartChutes)
    {
        if (!UseBeetrootMinecart)
        {
            SetHopper(builder, startX, startY, startZ, 10, y, NorthWindowV - 1, Direction.Down);
        }
        else if (placeMinecartChutes)
        {
            SetHopper(builder, startX, startY, startZ, 10, y, NorthWindowV, Direction.Down);
        }

        SetHopper(builder, startX, startY, startZ, 12, y, NorthWindowV - 1, Direction.Down);
        SetHopper(builder, startX, startY, startZ, 10, y, SouthWindowV - 1, Direction.Down);

        if (!UseWheatMinecart)
        {
            SetHopper(builder, startX, startY, startZ, 12, y, SouthWindowV - 1, Direction.Down);
        }
        else if (placeMinecartChutes)
        {
            SetHopper(builder, startX, startY, startZ, 12, y, SouthWindowV, Direction.Down);
        }
    }

    private static BlockState GetSerpentineRailState(int offsetFromUnload, int row, bool unloadOnWestEdge)
    {
        bool movingAwayFromUnload = row % 2 == 0;
        bool isTurnaroundCorner =
            (offsetFromUnload == PlotSize - 1 && row < PlotSize - 1) ||
            (offsetFromUnload == 0 && row > 0);
        if (!isTurnaroundCorner)
        {
            return Minecraft.Blocks.PoweredRail
                .WithProperty("shape", "east_west")
                .WithPowered(true)
                .WithWaterlogged(false);
        }

        string shape = "east_west";
        if (offsetFromUnload == PlotSize - 1 && row < PlotSize - 1)
        {
            shape = movingAwayFromUnload ? "south_west" : "north_west";
        }
        else if (offsetFromUnload == 0 && row > 0)
        {
            shape = movingAwayFromUnload ? "north_east" : "south_east";
        }

        if (!unloadOnWestEdge)
        {
            shape = shape switch
            {
                "south_west" => "south_east",
                "north_west" => "north_east",
                "south_east" => "south_west",
                "north_east" => "north_west",
                _ => shape
            };
        }

        return Minecraft.Blocks.Rail
            .WithProperty("shape", shape)
            .WithWaterlogged(false);
    }

    private void PlaceSoilFraming(SchematicBuilder builder, int startX, int startY, int startZ, int ySoil)
    {
        for (int u = 0; u < LateralSpan; u++)
        {
            builder.SetBlock(MapPosition(startX, startY, startZ, u, ySoil, FrontWallV), BorderBlock);
            builder.SetBlock(MapPosition(startX, startY, startZ, u, ySoil, BackWallV), BorderBlock);
            builder.SetBlock(MapPosition(startX, startY, startZ, u, ySoil, MiddleWallV), BorderBlock);
        }

        for (int v = FrontWallV + 1; v < BackWallV; v++)
        {
            builder.SetBlock(MapPosition(startX, startY, startZ, 0, ySoil, v), BorderBlock);
            builder.SetBlock(MapPosition(startX, startY, startZ, LateralSpan - 1, ySoil, v), BorderBlock);
        }
    }

    private void PlaceEnclosureWalls(SchematicBuilder builder, int startX, int startY, int startZ, int y)
    {
        for (int u = 0; u < LateralSpan; u++)
        {
            builder.SetBlock(MapPosition(startX, startY, startZ, u, y, FrontWallV), WallBlock);
            builder.SetBlock(MapPosition(startX, startY, startZ, u, y, BackWallV), WallBlock);
            builder.SetBlock(MapPosition(startX, startY, startZ, u, y, MiddleWallV), WallBlock);
        }

        for (int v = FrontWallV + 1; v < BackWallV; v++)
        {
            builder.SetBlock(MapPosition(startX, startY, startZ, 0, y, v), WallBlock);
            builder.SetBlock(MapPosition(startX, startY, startZ, LateralSpan - 1, y, v), WallBlock);
        }
    }

    private void PlaceSpine(
        SchematicBuilder builder,
        int startX,
        int startY,
        int startZ,
        int ySoil,
        int yCrop,
        int yHead,
        bool isTopStack)
    {
        // Soil-level spine floor/framing (solid BorderBlock, no holes or unnecessary glass)
        for (int v = FrontWallV + 1; v < BackWallV; v++)
        {
            if (v == MiddleWallV)
            {
                continue;
            }

            for (int u = 10; u <= 12; u++)
            {
                builder.SetBlock(MapPosition(startX, startY, startZ, u, ySoil, v), BorderBlock);
            }
        }

        // Thin 1-block quadrant separator walls along u = 10 and u = 12 (leaving u = 11 hollow air)
        for (int v = FrontWallV + 1; v < BackWallV; v++)
        {
            if (v == MiddleWallV)
            {
                continue;
            }

            builder.SetBlock(MapPosition(startX, startY, startZ, 10, yCrop, v), WallBlock);
            builder.SetBlock(MapPosition(startX, startY, startZ, 10, yHead, v), WallBlock);
            builder.SetBlock(MapPosition(startX, startY, startZ, 12, yCrop, v), WallBlock);
            builder.SetBlock(MapPosition(startX, startY, startZ, 12, yHead, v), WallBlock);
        }

        // North pair: NW Beetroots (u=10) & NE Potatoes (u=12) share Hungry Villager at (11, NorthWindowV)
        PlaceHungryVillagerHub(
            builder,
            startX,
            startY,
            startZ,
            windowV: NorthWindowV,
            ySoil,
            yCrop,
            yHead,
            isTopStack,
            includeWestWindow: !UseBeetrootMinecart,
            includeEastWindow: true,
            placeWestMinecartChute: UseBeetrootMinecart,
            placeEastMinecartChute: false);

        // South pair: SW Carrots (u=10) & (optionally) SE Wheat (u=12) share Hungry Villager at (11, SouthWindowV)
        PlaceHungryVillagerHub(
            builder,
            startX,
            startY,
            startZ,
            windowV: SouthWindowV,
            ySoil,
            yCrop,
            yHead,
            isTopStack,
            includeWestWindow: true,
            includeEastWindow: !UseWheatMinecart,
            placeWestMinecartChute: false,
            placeEastMinecartChute: UseWheatMinecart);
    }

    private void PlaceHungryVillagerHub(
        SchematicBuilder builder,
        int startX,
        int startY,
        int startZ,
        int windowV,
        int ySoil,
        int yCrop,
        int yHead,
        bool isTopStack,
        bool includeWestWindow,
        bool includeEastWindow,
        bool placeWestMinecartChute,
        bool placeEastMinecartChute)
    {
        // Enclose the 3-block handover chamber on v = windowV - 1 and v = windowV + 1
        foreach (int wallV in new[] { windowV - 1, windowV + 1 })
        {
            for (int u = 10; u <= 12; u++)
            {
                builder.SetBlock(MapPosition(startX, startY, startZ, u, ySoil, wallV), BorderBlock);
                builder.SetBlock(MapPosition(startX, startY, startZ, u, yCrop, wallV), WallBlock);
                builder.SetBlock(MapPosition(startX, startY, startZ, u, yHead, wallV), WallBlock);
            }
        }

        // Hungry villager standing booth at u = 11
        builder.SetBlock(MapPosition(startX, startY, startZ, 11, ySoil, windowV), FloorBlock);
        builder.SetBlock(MapPosition(startX, startY, startZ, 11, yCrop, windowV), BlockState.Air);
        builder.SetBlock(MapPosition(startX, startY, startZ, 11, yHead, windowV), BlockState.Air);

        if (IncludeVillagers)
        {
            var hungryPos = MapPosition(startX, startY, startZ, 11, yCrop, windowV);
            builder.AddEntity(hungryPos, CreateHungryVillager());
        }

        var trapdoorEastOpen = TrapdoorBlock
            .WithFacing(Direction.East)
            .WithHalf(BlockHalf.Top)
            .WithOpen(true)
            .WithPowered(false)
            .WithWaterlogged(false)
            .Rotate(FacingRotation);

        var trapdoorWestOpen = TrapdoorBlock
            .WithFacing(Direction.West)
            .WithHalf(BlockHalf.Top)
            .WithOpen(true)
            .WithPowered(false)
            .WithWaterlogged(false)
            .Rotate(FacingRotation);

        var trapdoorEastCeiling = TrapdoorBlock
            .WithFacing(Direction.East)
            .WithHalf(BlockHalf.Top)
            .WithOpen(false)
            .WithPowered(false)
            .WithWaterlogged(false)
            .Rotate(FacingRotation);

        var trapdoorWestCeiling = TrapdoorBlock
            .WithFacing(Direction.West)
            .WithHalf(BlockHalf.Top)
            .WithOpen(false)
            .WithPowered(false)
            .WithWaterlogged(false)
            .Rotate(FacingRotation);

        if (includeWestWindow)
        {
            PlaceHungryHandoverWindow(
                builder, startX, startY, startZ,
                windowV, ySoil, yCrop, yHead, chuteU: 10,
                trapdoorWestOpen, trapdoorWestCeiling, isTopStack);
        }
        else if (placeWestMinecartChute)
        {
            PlaceSealedMinecartChute(builder, startX, startY, startZ, windowV, ySoil, yCrop, yHead, chuteU: 10, isTopStack);
        }

        if (includeEastWindow)
        {
            PlaceHungryHandoverWindow(
                builder, startX, startY, startZ,
                windowV, ySoil, yCrop, yHead, chuteU: 12,
                trapdoorEastOpen, trapdoorEastCeiling, isTopStack);
        }
        else if (placeEastMinecartChute)
        {
            PlaceSealedMinecartChute(builder, startX, startY, startZ, windowV, ySoil, yCrop, yHead, chuteU: 12, isTopStack);
        }
    }

    private void PlaceHungryHandoverWindow(
        SchematicBuilder builder,
        int startX,
        int startY,
        int startZ,
        int windowV,
        int ySoil,
        int yCrop,
        int yHead,
        int chuteU,
        BlockState stopTrapdoor,
        BlockState ceilingTrapdoor,
        bool isTopStack)
    {
        // Solid Hopper at ySoil sucks thrown crops in < 2 ticks (before pickupDelay expires) and pushes North
        // into a sealed vertical Hopper(Down) column inside the booth's north wall (v = windowV - 1).
        SetHopper(builder, startX, startY, startZ, chuteU, ySoil, windowV, Direction.North);
        SetHopper(builder, startX, startY, startZ, chuteU, ySoil, windowV - 1, Direction.Down);
        if (!isTopStack)
        {
            SetHopper(builder, startX, startY, startZ, chuteU, yCrop, windowV - 1, Direction.Down);
            SetHopper(builder, startX, startY, startZ, chuteU, yHead, windowV - 1, Direction.Down);
        }

        // Open vertical trapdoor at yCrop (facing away from hungry villager) stops thrown crops cleanly over the Hopper,
        // while closed top-half trapdoor at yHead (6.8125..7.0) blocks villagers (height 1.95) yet preserves
        // full unobstructed eye-level (6.56..6.62) line-of-sight and throwItem trajectories (6.26 -> 5.0).
        builder.SetBlock(MapPosition(startX, startY, startZ, chuteU, yCrop, windowV), stopTrapdoor);
        builder.SetBlock(MapPosition(startX, startY, startZ, chuteU, yHead, windowV), ceilingTrapdoor);
    }

    private void PlaceSealedMinecartChute(
        SchematicBuilder builder,
        int startX,
        int startY,
        int startZ,
        int windowV,
        int ySoil,
        int yCrop,
        int yHead,
        int chuteU,
        bool isTopStack)
    {
        if (!isTopStack)
        {
            SetHopper(builder, startX, startY, startZ, chuteU, ySoil, windowV, Direction.Down);
            SetHopper(builder, startX, startY, startZ, chuteU, yCrop, windowV, Direction.Down);
            SetHopper(builder, startX, startY, startZ, chuteU, yHead, windowV, Direction.Down);
        }
        else
        {
            builder.SetBlock(MapPosition(startX, startY, startZ, chuteU, ySoil, windowV), BorderBlock);
            builder.SetBlock(MapPosition(startX, startY, startZ, chuteU, yCrop, windowV), WallBlock);
            builder.SetBlock(MapPosition(startX, startY, startZ, chuteU, yHead, windowV), WallBlock);
        }
    }

    private void PlaceCropQuadrant(
        SchematicBuilder builder,
        int startX,
        int startY,
        int startZ,
        int plotStartU,
        int plotStartV,
        CropType crop,
        int ySoil,
        int yCrop,
        int yHead)
    {
        int centerU = plotStartU + (PlotSize / 2);
        int centerV = plotStartV + (PlotSize / 2);
        bool hasUnderRail = (crop == CropType.Beetroots && UseBeetrootMinecart) ||
                            (crop == CropType.Wheat && UseWheatMinecart);
        var farmlandState = Minecraft.Blocks.Farmland.WithProperty("moisture", "7");
        // Waterlogged bottom-half slab seals its bottom face so water cannot leak onto under-farmland rails while still hydrating the 9x9 plot
        var waterSource = hasUnderRail
            ? Minecraft.Blocks.SmoothStoneSlab.WithProperty("type", "bottom").WithWaterlogged(true)
            : Minecraft.Blocks.Water.WithLevel(0);
        var cropState = GetCropBlockState(crop);

        for (int dv = 0; dv < PlotSize; dv++)
        {
            int v = plotStartV + dv;
            for (int du = 0; du < PlotSize; du++)
            {
                int u = plotStartU + du;
                if (u == centerU && v == centerV)
                {
                    builder.SetBlock(MapPosition(startX, startY, startZ, u, ySoil, v), waterSource);
                    builder.SetBlock(MapPosition(startX, startY, startZ, u, yCrop, v), Minecraft.Blocks.Composter.WithLevel(0));
                    builder.SetBlock(MapPosition(startX, startY, startZ, u, yHead, v), LightBlock);
                }
                else
                {
                    builder.SetBlock(MapPosition(startX, startY, startZ, u, ySoil, v), farmlandState);
                    builder.SetBlock(MapPosition(startX, startY, startZ, u, yCrop, v), cropState);
                }
            }
        }
    }

    private void PlacePlotCeilingLights(SchematicBuilder builder, int startX, int startY, int startZ, int yLayer)
    {
        foreach (var (startU, startV, _, _, _) in Quadrants)
        {
            foreach (var (localU, localV) in PlotCeilingLightOffsets)
            {
                builder.SetBlock(MapPosition(startX, startY, startZ, startU + localU, yLayer, startV + localV), LightBlock);
            }
        }

        // Light above both hungry villager booths
        builder.SetBlock(MapPosition(startX, startY, startZ, 11, yLayer, NorthWindowV), LightBlock);
        builder.SetBlock(MapPosition(startX, startY, startZ, 11, yLayer, SouthWindowV), LightBlock);
    }

    private void PlaceRoof(SchematicBuilder builder, int startX, int startY, int startZ, int roofY, string roofBlock)
    {
        for (int v = FrontWallV; v <= BackWallV; v++)
        {
            for (int u = 0; u < LateralSpan; u++)
            {
                bool isPerimeter = u == 0 || u == LateralSpan - 1 || v == FrontWallV || v == BackWallV;
                builder.SetBlock(MapPosition(startX, startY, startZ, u, roofY, v), isPerimeter ? BorderBlock : roofBlock);
            }
        }

        PlacePlotCeilingLights(builder, startX, startY, startZ, roofY);
    }

    private void PlaceLightningProtection(SchematicBuilder builder, int startX, int startY, int startZ, int baseRoofY)
    {
        int spireStartY = RoofBlock != null ? baseRoofY + 1 : baseRoofY;
        int rodY = baseRoofY + LightningRodSpireHeight;

        for (int y = spireStartY; y < rodY; y++)
        {
            builder.SetBlock(MapPosition(startX, startY, startZ, 11, y, MiddleWallV), BorderBlock);
        }

        var rodState = Minecraft.Blocks.LightningRod
            .WithFacing(Direction.Up)
            .WithPowered(false)
            .WithWaterlogged(false);

        builder.SetBlock(MapPosition(startX, startY, startZ, 11, rodY, MiddleWallV), rodState);
    }

    private void PlaceDoubleChest(
        SchematicBuilder builder,
        int startX,
        int startY,
        int startZ,
        int leftU,
        int rightU,
        IReadOnlyList<ItemStack>? items,
        string labelItemId)
    {
        var rightPos = MapPosition(startX, startY, startZ, rightU, 1, FrontWallV);
        var leftPos = MapPosition(startX, startY, startZ, leftU, 1, FrontWallV);
        ItemStack[] clonedItems = items is { Count: > 0 } ? items.Select(item => item.Clone()).ToArray() : [];
        builder.SetDoubleChest(rightPos, leftPos, Facing, clonedItems);

        if (IncludeItemFrames)
        {
            PlaceChestItemFrame(builder, startX, startY, startZ, leftU, labelItemId);
            PlaceChestItemFrame(builder, startX, startY, startZ, rightU, labelItemId);
        }
    }

    private void PlaceChestItemFrame(SchematicBuilder builder, int startX, int startY, int startZ, int chestU, string itemId)
    {
        var frontCell = MapPosition(startX, startY, startZ, chestU, 1, FrontWallV - 1);
        var (x, z) = Facing switch
        {
            Direction.North => (frontCell.X + 0.5, frontCell.Z + 0.96875),
            Direction.South => (frontCell.X + 0.5, frontCell.Z + 0.03125),
            Direction.East => (frontCell.X + 0.03125, frontCell.Z + 0.5),
            Direction.West => (frontCell.X + 0.96875, frontCell.Z + 0.5),
            _ => throw new ArgumentOutOfRangeException(nameof(Facing), Facing, "Facing must be horizontal.")
        };

        builder.AddItemFrame(x, frontCell.Y + 0.5, z, Facing, new ItemStack(itemId));
    }

    private void SetHopper(
        SchematicBuilder builder,
        int startX,
        int startY,
        int startZ,
        int u,
        int y,
        int v,
        Direction canonicalFacing,
        bool enabled = true,
        params ItemStack[] items)
    {
        var pos = MapPosition(startX, startY, startZ, u, y, v);
        var rotatedFacing = canonicalFacing.Rotate(FacingRotation);
        CircuitLayout.SetHopper(builder, pos, rotatedFacing, enabled, items);
    }

    private static Entity CreateFarmerVillager(string? fillSeedItemId)
    {
        var villager = new Entity(Minecraft.Entities.Villager, 0, 0, 0)
            .WithPersistenceRequired();

        villager.Data["VillagerData"] = new NbtCompound("VillagerData")
        {
            new NbtString("profession", "minecraft:farmer"),
            new NbtString("type", "minecraft:plains"),
            new NbtInt("level", 2)
        };
        villager.Data["Xp"] = new NbtInt("Xp", 1);

        if (fillSeedItemId != null)
        {
            var inventory = new NbtList("Inventory", NbtTagType.Compound);
            for (int slot = 0; slot < MaxVillagerInventorySlots; slot++)
            {
                inventory.Add(new NbtCompound
                {
                    new NbtString("id", fillSeedItemId),
                    new NbtByte("Count", 64)
                });
            }
            villager.Data["Inventory"] = inventory;
        }

        return villager;
    }

    private static Entity CreateHungryVillager()
    {
        var villager = new Entity(Minecraft.Entities.Villager, 0, 0, 0)
            .WithPersistenceRequired();

        villager.Data["VillagerData"] = new NbtCompound("VillagerData")
        {
            new NbtString("profession", "minecraft:nitwit"),
            new NbtString("type", "minecraft:plains"),
            new NbtInt("level", 1)
        };
        villager.Data["Inventory"] = new NbtList("Inventory", NbtTagType.Compound);

        return villager;
    }

    private BlockState GetCropBlockState(CropType crop) => crop switch
    {
        CropType.Wheat => Minecraft.Blocks.Wheat.WithProperty("age", InitialCropAge.ToString()),
        CropType.Carrots => Minecraft.Blocks.Carrots.WithProperty("age", InitialCropAge.ToString()),
        CropType.Potatoes => Minecraft.Blocks.Potatoes.WithProperty("age", InitialCropAge.ToString()),
        CropType.Beetroots => Minecraft.Blocks.Beetroots.WithProperty("age", Math.Min(InitialCropAge, 3).ToString()),
        _ => throw new ArgumentOutOfRangeException(nameof(crop), crop, "Unsupported crop type.")
    };

    private BlockPosition MapPosition(int startX, int startY, int startZ, int u, int y, int v)
    {
        const int maxU = LateralSpan - 1;
        const int maxV = DepthSpan - 1;

        return Facing switch
        {
            Direction.North => new BlockPosition(startX + u, startY + y, startZ + v),
            Direction.South => new BlockPosition(startX + (maxU - u), startY + y, startZ + (maxV - v)),
            Direction.East => new BlockPosition(startX + (maxV - v), startY + y, startZ + u),
            Direction.West => new BlockPosition(startX + v, startY + y, startZ + (maxU - u)),
            _ => throw new ArgumentOutOfRangeException(nameof(Facing), Facing, "Facing must be horizontal.")
        };
    }

    private void ValidateConfiguration()
    {
        if (StackCount < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(StackCount), StackCount, "StackCount must be at least 1.");
        }

        CircuitLayout.ValidateHorizontalFacing(Facing);

        if (!Enum.IsDefined(BeetrootMode))
        {
            throw new ArgumentOutOfRangeException(nameof(BeetrootMode), BeetrootMode, "Unsupported beetroot harvest mode.");
        }

        if (!Enum.IsDefined(WheatMode))
        {
            throw new ArgumentOutOfRangeException(nameof(WheatMode), WheatMode, "Unsupported wheat harvest mode.");
        }

        if (InitialCropAge is < 0 or > 7)
        {
            throw new ArgumentOutOfRangeException(nameof(InitialCropAge), InitialCropAge, "InitialCropAge must be between 0 and 7.");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(BorderBlock);
        ArgumentException.ThrowIfNullOrWhiteSpace(ChestHeaderStairsBlock);
        ArgumentException.ThrowIfNullOrWhiteSpace(FloorBlock);
        ArgumentException.ThrowIfNullOrWhiteSpace(WallBlock);
        ArgumentException.ThrowIfNullOrWhiteSpace(LightBlock);
        ArgumentException.ThrowIfNullOrWhiteSpace(TrapdoorBlock);
        ArgumentException.ThrowIfNullOrWhiteSpace(FenceBlock);

        if (RoofBlock != null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(RoofBlock);
        }

        ValidateContainerItems(BeetrootChestItems, maxSlot: 53, nameof(BeetrootChestItems), "Double chest item slot must be between 0 and 53.");
        ValidateContainerItems(CarrotChestItems, maxSlot: 53, nameof(CarrotChestItems), "Double chest item slot must be between 0 and 53.");
        ValidateContainerItems(WheatChestItems, maxSlot: 53, nameof(WheatChestItems), "Double chest item slot must be between 0 and 53.");
        ValidateContainerItems(PotatoChestItems, maxSlot: 53, nameof(PotatoChestItems), "Double chest item slot must be between 0 and 53.");
        ValidateContainerItems(BoneMealChestItems, maxSlot: 53, nameof(BoneMealChestItems), "Double chest item slot must be between 0 and 53.");
        ValidateContainerItems(BeetrootSeedBarrelItems, maxSlot: 26, nameof(BeetrootSeedBarrelItems), "Barrel item slot must be between 0 and 26.");
        ValidateContainerItems(WheatSeedBarrelItems, maxSlot: 26, nameof(WheatSeedBarrelItems), "Barrel item slot must be between 0 and 26.");
    }

    private static void ValidateContainerItems(IReadOnlyList<ItemStack>? items, byte maxSlot, string paramName, string slotMessage)
    {
        if (items == null)
        {
            return;
        }

        foreach (var item in items)
        {
            ArgumentNullException.ThrowIfNull(item, paramName);

            if (item.Slot > maxSlot)
            {
                throw new ArgumentOutOfRangeException(paramName, item.Slot, slotMessage);
            }

            if (item.Count is < 1 or > 64)
            {
                throw new ArgumentOutOfRangeException(paramName, item.Count, "Container item count must be between 1 and 64.");
            }
        }
    }
}
