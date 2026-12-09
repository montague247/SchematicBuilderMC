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
/// feeding four dedicated front double chests labeled with item frames, topped by an elevated lightning rod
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
    private const int CollectionHeight = 2;
    private const int PlotSize = 9;
    private const int MaxVillagerInventorySlots = 8;
    private const int LightningRodSpireHeight = 5; // 4-block pillar + rod keeps lightning >= 4 blocks above top ceiling

    private static readonly (int LocalU, int LocalV)[] PlotCeilingLightOffsets =
    [
        (2, 2), (6, 2),
        (2, 6), (6, 6)
    ];

    private static readonly int[] ChestFrontUs = [6, 7, 9, 10, 12, 13, 15, 16];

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
            bool isBottomStack = stackIndex == 0;
            bool isTopStack = stackIndex == StackCount - 1;
            PlaceStack(builder, startX, startY, startZ, yBase, isBottomStack, isTopStack);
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

        // y = 1: perimeter walls (leaving front chest slots open)
        for (int u = 0; u < LateralSpan; u++)
        {
            if (!ChestFrontUs.Contains(u))
            {
                builder.SetBlock(MapPosition(startX, startY, startZ, u, 1, FrontWallV), BorderBlock);
            }

            builder.SetBlock(MapPosition(startX, startY, startZ, u, 1, BackWallV), BorderBlock);
        }

        for (int v = FrontWallV + 1; v < BackWallV; v++)
        {
            builder.SetBlock(MapPosition(startX, startY, startZ, 0, 1, v), BorderBlock);
            builder.SetBlock(MapPosition(startX, startY, startZ, LateralSpan - 1, 1, v), BorderBlock);
        }

        string wheatChestLabelItem = WheatMode == WheatHarvestMode.HopperMinecartWheat
            ? Minecraft.Items.Wheat
            : Minecraft.Items.Bread;

        // 4 dedicated front double chests (planar, non-crossing layout):
        // Beetroots (6..7), Carrots (9..10), Potatoes (12..13), Wheat/Bread (15..16)
        PlaceDoubleChest(builder, startX, startY, startZ, leftU: 6, rightU: 7, BeetrootChestItems, Minecraft.Items.Beetroot);
        PlaceDoubleChest(builder, startX, startY, startZ, leftU: 9, rightU: 10, CarrotChestItems, Minecraft.Items.Carrot);
        PlaceDoubleChest(builder, startX, startY, startZ, leftU: 12, rightU: 13, PotatoChestItems, Minecraft.Items.Potato);
        PlaceDoubleChest(builder, startX, startY, startZ, leftU: 15, rightU: 16, WheatChestItems, wheatChestLabelItem);

        // 1. NW Beetroots: (10,NorthWindowV) -> W -> (7,NorthWindowV) -> N -> chest (7,FrontWallV)
        if (!UseBeetrootMinecart)
        {
            SetHopper(builder, startX, startY, startZ, 10, 1, NorthWindowV - 1, Direction.South);
        }
        SetHopper(builder, startX, startY, startZ, 10, 1, NorthWindowV, Direction.West);
        SetHopper(builder, startX, startY, startZ, 9, 1, NorthWindowV, Direction.West);
        SetHopper(builder, startX, startY, startZ, 8, 1, NorthWindowV, Direction.West);
        for (int v = NorthWindowV; v >= FrontWallV + 1; v--)
        {
            SetHopper(builder, startX, startY, startZ, 7, 1, v, Direction.North);
        }

        // 2. SW Carrots: (10,SouthWindowV-1) -> S -> (10,SouthWindowV) -> E -> (11,SouthWindowV) -> N -> (11,FrontWallV+1) -> W -> chest (10,FrontWallV)
        SetHopper(builder, startX, startY, startZ, 10, 1, SouthWindowV - 1, Direction.South);
        SetHopper(builder, startX, startY, startZ, 10, 1, SouthWindowV, Direction.East);
        for (int v = SouthWindowV; v >= FrontWallV + 2; v--)
        {
            SetHopper(builder, startX, startY, startZ, 11, 1, v, Direction.North);
        }
        SetHopper(builder, startX, startY, startZ, 11, 1, FrontWallV + 1, Direction.West);
        SetHopper(builder, startX, startY, startZ, 10, 1, FrontWallV + 1, Direction.North);

        // 3. NE Potatoes: (12,NorthWindowV-1) -> S -> (12,NorthWindowV) -> E -> (13,NorthWindowV) -> N -> chest (13,FrontWallV)
        SetHopper(builder, startX, startY, startZ, 12, 1, NorthWindowV - 1, Direction.South);
        SetHopper(builder, startX, startY, startZ, 12, 1, NorthWindowV, Direction.East);
        for (int v = NorthWindowV; v >= FrontWallV + 1; v--)
        {
            SetHopper(builder, startX, startY, startZ, 13, 1, v, Direction.North);
        }

        // 4. SE Wheat/Bread: (12,SouthWindowV) -> E -> (15,SouthWindowV) -> N -> chest (15,FrontWallV)
        if (!UseWheatMinecart)
        {
            SetHopper(builder, startX, startY, startZ, 12, 1, SouthWindowV - 1, Direction.South);
        }
        SetHopper(builder, startX, startY, startZ, 12, 1, SouthWindowV, Direction.East);
        SetHopper(builder, startX, startY, startZ, 13, 1, SouthWindowV, Direction.East);
        SetHopper(builder, startX, startY, startZ, 14, 1, SouthWindowV, Direction.East);
        for (int v = SouthWindowV; v >= FrontWallV + 1; v--)
        {
            SetHopper(builder, startX, startY, startZ, 15, 1, v, Direction.North);
        }
    }

    private void PlaceStack(SchematicBuilder builder, int startX, int startY, int startZ, int yBase, bool isBottomStack, bool isTopStack)
    {
        bool useUnderRailLayer = UseBeetrootMinecart || UseWheatMinecart;
        int ySupport = yBase;
        int yRail = yBase + 1;
        int ySoil = useUnderRailLayer ? yBase + 2 : yBase + 1;
        int yCrop = ySoil + 1;
        int yHead = ySoil + 2;

        // 1. Sub-floor / ceiling of previous stack (plus rail floor if beetroot or wheat uses a HopperMinecart collector)
        PlaceSupportLayer(builder, startX, startY, startZ, ySupport, isBottomStack, placeMinecartChutes: useUnderRailLayer);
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
        bool isBottomStack,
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

        // Upside-down stairs (half=top) directly above the 4 front double chests on Stack 0
        // so the empty cutout sits directly above each chest while keeping the top flush with y = 3
        if (isBottomStack)
        {
            var headerStair = ChestHeaderStairsBlock
                .WithFacing(Direction.South)
                .WithHalf(BlockHalf.Top)
                .WithStairsShape(StairsShape.Straight)
                .WithWaterlogged(false)
                .Rotate(FacingRotation);

            foreach (int chestU in ChestFrontUs)
            {
                builder.SetBlock(MapPosition(startX, startY, startZ, chestU, ySupport, FrontWallV), headerStair);
            }
        }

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

    private void SetHopper(SchematicBuilder builder, int startX, int startY, int startZ, int u, int y, int v, Direction canonicalFacing)
    {
        var pos = MapPosition(startX, startY, startZ, u, y, v);
        var rotatedFacing = canonicalFacing.Rotate(FacingRotation);
        CircuitLayout.SetHopper(builder, pos, rotatedFacing);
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

        ValidateDoubleChestItems(BeetrootChestItems, nameof(BeetrootChestItems));
        ValidateDoubleChestItems(CarrotChestItems, nameof(CarrotChestItems));
        ValidateDoubleChestItems(WheatChestItems, nameof(WheatChestItems));
        ValidateDoubleChestItems(PotatoChestItems, nameof(PotatoChestItems));
    }

    private static void ValidateDoubleChestItems(IReadOnlyList<ItemStack>? items, string paramName)
    {
        if (items == null)
        {
            return;
        }

        foreach (var item in items)
        {
            ArgumentNullException.ThrowIfNull(item, paramName);

            if (item.Slot >= 54)
            {
                throw new ArgumentOutOfRangeException(paramName, item.Slot, "Double chest item slot must be between 0 and 53.");
            }

            if (item.Count is < 1 or > 64)
            {
                throw new ArgumentOutOfRangeException(paramName, item.Count, "Double chest item count must be between 1 and 64.");
            }
        }
    }
}
