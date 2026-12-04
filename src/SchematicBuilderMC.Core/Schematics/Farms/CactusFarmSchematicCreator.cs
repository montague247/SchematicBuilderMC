using SchematicBuilderMC.Builder;
using SchematicBuilderMC.Enums;
using SchematicBuilderMC.Extensions;
using SchematicBuilderMC.Models;
using SchematicBuilderMC.Registries;
using SchematicBuilderMC.Schematics.Redstone.Internal;

namespace SchematicBuilderMC.Schematics.Farms;

/// <summary>
/// Generates a stackable automatic cactus farm schematic with a blue-ice water collection network,
/// 5 double collection chests, an optional green-dye furnace smelter, an optional bone-meal composter,
/// and a configurable number of farming stacks topped by a lime green glass roof.
/// </summary>
public sealed class CactusFarmSchematicCreator : SchematicCreator
{
    private const int FootprintSize = 19;
    private const int InteriorMin = 1;
    private const int InteriorMax = 17;
    private const int StackHeight = 4;
    private const int CollectionHeight = 2;

    private static readonly (int U, int V)[] DropHoles =
    [
        (5, 5), (13, 5),
        (7, 7), (11, 7),
        (9, 9),
        (7, 11), (11, 11),
        (5, 13), (13, 13)
    ];

    private static readonly (int U, int V)[] StackWaterSources =
    [
        (1, 1), (9, 1), (17, 1),
        (1, 9), (17, 9),
        (1, 17), (9, 17), (17, 17)
    ];

    private static readonly IReadOnlyDictionary<(int U, int V), int> StackWaterLevels = ComputeStackWaterLevels();

    private static readonly (int U, int V, int Level)[] CollectionWaterCells =
    [
        // Top row (v = 5): (13,5) flows west to (7,5), plus (5,5) -> (4,5)
        (13, 5, 0), (12, 5, 1), (11, 5, 2), (10, 5, 3), (9, 5, 4), (8, 5, 5), (7, 5, 6),
        (5, 5, 0), (4, 5, 1),
        // West trunk (u = 4): flows south into (4, 10) glow lichen
        (4, 6, 2), (4, 7, 3), (4, 8, 4), (4, 9, 5),
        // Middle-upper branch (v = 7): flows west to (6,7)
        (11, 7, 0), (10, 7, 1), (9, 7, 2), (8, 7, 3), (7, 7, 4), (6, 7, 5),
        // Center branch (v = 9): flows west to (6,9)
        (9, 9, 0), (8, 9, 1), (7, 9, 2), (6, 9, 3),
        // Middle-lower branch (v = 11): flows west to (6,11), plus (4,11) source
        (11, 11, 0), (10, 11, 1), (9, 11, 2), (8, 11, 3), (7, 11, 4), (6, 11, 5),
        (4, 11, 0),
        // Bottom trunk (u = 4 -> v = 13): flows east along v = 13 into (9,13) glow lichen, then (10,13) -> (13,13)
        (4, 12, 1), (4, 13, 2), (5, 13, 3), (6, 13, 4), (7, 13, 5), (8, 13, 6),
        (10, 13, 0), (11, 13, 1), (12, 13, 2), (13, 13, 3),
        // East pickup trunk (u = 13): flows north across chest & iron-bar aligner
        (13, 12, 4), (13, 11, 5), (13, 10, 6),
        (13, 8, 0), (13, 7, 1)
    ];

    private static readonly (int U, int V, Direction AttachmentFace)[] CollectionGlowLichens =
    [
        (6, 5, Direction.North),
        (5, 7, Direction.North),
        (5, 9, Direction.North),
        (5, 11, Direction.North),
        (4, 10, Direction.West),
        (9, 13, Direction.North),
        (13, 9, Direction.West)
    ];

    private static readonly (int U, int V)[] CollectionBlueIceCells = BuildCollectionBlueIceCells();
    private static readonly (int U, int V)[] CollectionChannelWallCells = BuildCollectionChannelWallCells();

    /// <summary>
    /// Number of stacked cactus farming layers (minimum 1, default 5).
    /// </summary>
    public int StackCount { get; set; } = 5;

    /// <summary>
    /// Side of the 19x19 farm where the collection chests, smelter, and composter are located
    /// (<see cref="Direction.North"/>, <see cref="Direction.South"/>, <see cref="Direction.East"/>, or <see cref="Direction.West"/>).
    /// Defaults to <see cref="Direction.East"/>.
    /// </summary>
    public Direction Facing { get; set; } = Direction.East;

    /// <summary>
    /// Whether to include the automatic <see cref="Minecraft.Blocks.Furnace"/> smelter and green dye double chest below collection (default <c>true</c>).
    /// </summary>
    public bool IncludeSmelter { get; set; } = true;

    /// <summary>
    /// Whether to include the <see cref="Minecraft.Blocks.Composter"/> and bone meal double chest below collection (default <c>true</c>).
    /// </summary>
    public bool IncludeComposter { get; set; } = true;

    /// <summary>
    /// Perimeter wall block used on the water-and-sand layer of each stack (default <see cref="Minecraft.Blocks.GreenStainedGlass"/>).
    /// </summary>
    public string WaterWallBlock { get; set; } = Minecraft.Blocks.GreenStainedGlass;

    /// <summary>
    /// Perimeter wall block used around the cactus, break-bar, and inter-stack floor layers (default <see cref="Minecraft.Blocks.LimeStainedGlass"/>).
    /// </summary>
    public string StackWallBlock { get; set; } = Minecraft.Blocks.LimeStainedGlass;

    /// <summary>
    /// Roof block placed across the top of the last stack (default <see cref="Minecraft.Blocks.LimeStainedGlass"/>; <c>null</c> omits the roof).
    /// </summary>
    public string? RoofBlock { get; set; } = Minecraft.Blocks.LimeStainedGlass;

    /// <summary>
    /// Top-half slab block used for each stack's floor (default <see cref="Minecraft.Blocks.SmoothStoneSlab"/>).
    /// </summary>
    public string FloorSlabBlock { get; set; } = Minecraft.Blocks.SmoothStoneSlab;

    /// <summary>
    /// Sand block placed beneath each cactus column (default <see cref="Minecraft.Blocks.Sand"/>).
    /// </summary>
    public string SandBlock { get; set; } = Minecraft.Blocks.Sand;

    /// <summary>
    /// Block placed beside growing cacti to break them automatically (default <see cref="Minecraft.Blocks.IronBars"/>).
    /// </summary>
    public string BreakBlock { get; set; } = Minecraft.Blocks.IronBars;

    /// <summary>
    /// Wall block enclosing the lower blue-ice water collection channels (default <see cref="Minecraft.Blocks.Glass"/>).
    /// </summary>
    public string CollectionChannelWallBlock { get; set; } = Minecraft.Blocks.Glass;

    /// <summary>
    /// Ice block placed beneath the lower water collection channels (default <see cref="Minecraft.Blocks.BlueIce"/>).
    /// </summary>
    public string IceBlock { get; set; } = Minecraft.Blocks.BlueIce;

    /// <summary>
    /// Support block placed beneath the chest aligner in the collection layer (default <see cref="Minecraft.Blocks.SmoothStone"/>).
    /// </summary>
    public string AlignmentBlock { get; set; } = Minecraft.Blocks.SmoothStone;

    /// <summary>
    /// Initial growth age (0..15) of planted <see cref="Minecraft.Blocks.Cactus"/> blocks (default <c>0</c>).
    /// </summary>
    public int CactusAge { get; set; }

    /// <summary>
    /// Optional fuel stack placed in slot 1 of the smelter <see cref="Minecraft.Blocks.Furnace"/> when <see cref="IncludeSmelter"/> is enabled.
    /// </summary>
    public ItemStack? FurnaceFuel { get; set; } = Minecraft.Items.DriedKelpBlock;

    /// <summary>
    /// Optional initial items placed in the first collection double chest (slots 0..53, counts 1..64).
    /// </summary>
    public IReadOnlyList<ItemStack>? CollectionChestItems { get; set; }

    /// <summary>
    /// Optional initial items placed in the green dye output double chest when <see cref="IncludeSmelter"/> is enabled (slots 0..53, counts 1..64).
    /// </summary>
    public IReadOnlyList<ItemStack>? DyeChestItems { get; set; }

    /// <summary>
    /// Optional initial items placed in the bone meal output double chest when <see cref="IncludeComposter"/> is enabled (slots 0..53, counts 1..64).
    /// </summary>
    public IReadOnlyList<ItemStack>? BoneMealChestItems { get; set; }

    private int BasementHeight => (IncludeSmelter, IncludeComposter) switch
    {
        (true, true) => 4,
        (true, false) or (false, true) => 3,
        (false, false) => 0
    };

    /// <summary>
    /// Total schematic width along the X axis (19 blocks).
    /// </summary>
    public int Width => FootprintSize;

    /// <summary>
    /// Total schematic height along the Y axis.
    /// </summary>
    public int Height => BasementHeight + CollectionHeight + (StackCount * StackHeight) + (RoofBlock != null ? 1 : 0);

    /// <summary>
    /// Total schematic length along the Z axis (19 blocks).
    /// </summary>
    public int Length => FootprintSize;

    /// <summary>
    /// Configures <see cref="StackCount"/> and returns this creator instance.
    /// </summary>
    public CactusFarmSchematicCreator WithStackCount(int stackCount)
    {
        StackCount = stackCount;
        return this;
    }

    /// <summary>
    /// Configures <see cref="Facing"/> and returns this creator instance.
    /// </summary>
    public CactusFarmSchematicCreator WithFacing(Direction facing)
    {
        Facing = facing;
        return this;
    }

    /// <summary>
    /// Configures <see cref="IncludeSmelter"/> and returns this creator instance.
    /// </summary>
    public CactusFarmSchematicCreator WithSmelter(bool includeSmelter = true)
    {
        IncludeSmelter = includeSmelter;
        return this;
    }

    /// <summary>
    /// Configures <see cref="IncludeComposter"/> and returns this creator instance.
    /// </summary>
    public CactusFarmSchematicCreator WithComposter(bool includeComposter = true)
    {
        IncludeComposter = includeComposter;
        return this;
    }

    /// <summary>
    /// Configures <see cref="RoofBlock"/> and returns this creator instance.
    /// </summary>
    public CactusFarmSchematicCreator WithRoofBlock(string? roofBlock)
    {
        RoofBlock = roofBlock;
        return this;
    }

    /// <summary>
    /// Configures <see cref="FurnaceFuel"/> and returns this creator instance.
    /// </summary>
    public CactusFarmSchematicCreator WithFurnaceFuel(string itemId, int count = 64)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(itemId);
        FurnaceFuel = new ItemStack(itemId, count, slot: 1);
        return this;
    }

    /// <summary>
    /// Places the cactus farm into an existing <see cref="SchematicBuilder"/> starting at (startX, startY, startZ),
    /// extending its dimensions automatically if needed.
    /// </summary>
    public override SchematicBuilder Place(SchematicBuilder builder, int startX = 0, int startY = 0, int startZ = 0)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ValidateConfiguration();
        EnsurePlacementBounds(builder, startX, startY, startZ, Width, Height, Length);

        int collectionY = BasementHeight;
        int stackBaseY = collectionY + CollectionHeight;

        PlaceProcessingBasement(builder, startX, startY, startZ);
        PlaceCollectionLayer(builder, startX, startY, startZ, collectionY);

        for (int stackIndex = 0; stackIndex < StackCount; stackIndex++)
        {
            PlaceStack(builder, startX, startY, startZ, stackBaseY + (stackIndex * StackHeight), includeFloorPerimeter: stackIndex > 0);
        }

        if (RoofBlock != null)
        {
            int roofY = stackBaseY + (StackCount * StackHeight);
            PlaceRoof(builder, startX, startY, startZ, roofY, RoofBlock);
        }

        return builder;
    }

    /// <summary>
    /// Creates a new schematic containing this cactus farm.
    /// </summary>
    public override SchematicBuilder Create()
    {
        ValidateConfiguration();

        var builder = SchematicBuilder.Create(Width, Height, Length)
            .WithRotation(Rotation)
            .WithOffset(0, 0, 0)
            .WithName("Cactus Farm")
            .WithAuthor("SchematicBuilderMC")
            .WithDescription($"A {StackCount}-stack automatic cactus farm facing {Facing}.");

        return Place(builder, 0, 0, 0);
    }

    private void PlaceProcessingBasement(SchematicBuilder builder, int startX, int startY, int startZ)
    {
        if (!IncludeSmelter && !IncludeComposter)
        {
            return;
        }

        if (IncludeSmelter && IncludeComposter)
        {
            // y = 0: composter output hopper -> bone meal double chest
            SetHopper(builder, startX, startY, startZ, 15, 0, 8, Direction.East);
            PlaceDoubleChest(builder, startX, startY, startZ, (16, 0, 8), (17, 0, 8), Direction.South, BoneMealChestItems);

            // y = 1: green dye double chest <- furnace output hopper <- furnace above; composter beside it
            PlaceDoubleChest(builder, startX, startY, startZ, (15, 1, 5), (15, 1, 6), Direction.West, DyeChestItems);
            SetHopper(builder, startX, startY, startZ, 15, 1, 7, Direction.North);
            builder.SetBlock(MapPosition(startX, startY, startZ, 15, 1, 8), Minecraft.Blocks.Composter.WithLevel(0));

            // y = 2: furnace and overflow hopper feeding composter
            PlaceFurnace(builder, startX, startY, startZ, 15, 2, 7);
            SetHopper(builder, startX, startY, startZ, 15, 2, 8, Direction.Down);

            // y = 3: hopper feed line from the 5 collection chests
            SetHopper(builder, startX, startY, startZ, 15, 3, 7, Direction.Down);
            for (int v = 8; v <= 11; v++)
            {
                SetHopper(builder, startX, startY, startZ, 15, 3, v, Direction.North);
            }

            return;
        }

        if (IncludeSmelter)
        {
            // y = 0..2: green dye chest, furnace, and collection feed hoppers
            PlaceDoubleChest(builder, startX, startY, startZ, (15, 0, 5), (15, 0, 6), Direction.West, DyeChestItems);
            SetHopper(builder, startX, startY, startZ, 15, 0, 7, Direction.North);
            PlaceFurnace(builder, startX, startY, startZ, 15, 1, 7);
            SetHopper(builder, startX, startY, startZ, 15, 2, 7, Direction.Down);
            for (int v = 8; v <= 11; v++)
            {
                SetHopper(builder, startX, startY, startZ, 15, 2, v, Direction.North);
            }

            return;
        }

        // Composter-only basement (y = 0..2)
        SetHopper(builder, startX, startY, startZ, 15, 0, 8, Direction.East);
        PlaceDoubleChest(builder, startX, startY, startZ, (16, 0, 8), (17, 0, 8), Direction.South, BoneMealChestItems);
        builder.SetBlock(MapPosition(startX, startY, startZ, 15, 1, 8), Minecraft.Blocks.Composter.WithLevel(0));
        SetHopper(builder, startX, startY, startZ, 15, 2, 7, Direction.South);
        SetHopper(builder, startX, startY, startZ, 15, 2, 8, Direction.Down);
        for (int v = 9; v <= 11; v++)
        {
            SetHopper(builder, startX, startY, startZ, 15, 2, v, Direction.North);
        }
    }

    private void PlaceCollectionLayer(SchematicBuilder builder, int startX, int startY, int startZ, int collectionY)
    {
        int streamY = collectionY + 1;

        foreach (var (u, v) in CollectionBlueIceCells)
        {
            builder.SetBlock(MapPosition(startX, startY, startZ, u, collectionY, v), IceBlock);
        }

        builder.SetBlock(MapPosition(startX, startY, startZ, 14, collectionY, 12), AlignmentBlock);
        builder.SetBlock(MapPosition(startX, startY, startZ, 14, collectionY, 13), AlignmentBlock);

        for (int v = 7; v <= 11; v++)
        {
            SetHopper(builder, startX, startY, startZ, 14, collectionY, v, Direction.East);
            IReadOnlyList<ItemStack>? items = v == 7 ? CollectionChestItems : null;
            PlaceDoubleChest(builder, startX, startY, startZ, (16, collectionY, v), (15, collectionY, v), Direction.North, items);
        }

        foreach (var (u, v) in CollectionChannelWallCells)
        {
            builder.SetBlock(MapPosition(startX, startY, startZ, u, streamY, v), CollectionChannelWallBlock);
        }

        foreach (var (u, v, level) in CollectionWaterCells)
        {
            builder.SetBlock(MapPosition(startX, startY, startZ, u, streamY, v), Minecraft.Blocks.Water.WithLevel(level));
        }

        foreach (var (u, v, attachmentFace) in CollectionGlowLichens)
        {
            builder.SetBlock(MapPosition(startX, startY, startZ, u, streamY, v), CreateGlowLichen(attachmentFace));
        }

        // Aligner chest and connected iron bars along u = 14
        PlaceDoubleChest(builder, startX, startY, startZ, (14, streamY, 13), (14, streamY, 12), Direction.East);
        for (int v = 7; v <= 11; v++)
        {
            bool connectNorth = v > 7;
            bool connectSouth = v < 11;
            builder.SetBlock(MapPosition(startX, startY, startZ, 14, streamY, v), CreateIronBars(connectNorth, connectSouth));
        }
    }

    private void PlaceStack(SchematicBuilder builder, int startX, int startY, int startZ, int yFloor, bool includeFloorPerimeter)
    {
        int yWater = yFloor + 1;
        int yCactus = yFloor + 2;
        int yBreak = yFloor + 3;

        // 1. Floor slab layer (with 9 drop holes)
        var floorSlabState = FloorSlabBlock.WithSlabType(SlabType.Top).WithWaterlogged(false);
        for (int v = InteriorMin; v <= InteriorMax; v++)
        {
            for (int u = InteriorMin; u <= InteriorMax; u++)
            {
                if (!IsDropHole(u, v))
                {
                    builder.SetBlock(MapPosition(startX, startY, startZ, u, yFloor, v), floorSlabState);
                }
            }
        }

        if (includeFloorPerimeter)
        {
            PlacePerimeterWall(builder, startX, startY, startZ, yFloor, StackWallBlock);
        }

        // 2. Water + sand layer
        PlacePerimeterWall(builder, startX, startY, startZ, yWater, WaterWallBlock);
        for (int v = InteriorMin; v <= InteriorMax; v++)
        {
            for (int u = InteriorMin; u <= InteriorMax; u++)
            {
                if (IsCactusColumn(u, v))
                {
                    builder.SetBlock(MapPosition(startX, startY, startZ, u, yWater, v), SandBlock);
                }
                else if (StackWaterLevels.TryGetValue((u, v), out int level))
                {
                    builder.SetBlock(MapPosition(startX, startY, startZ, u, yWater, v), Minecraft.Blocks.Water.WithLevel(level));
                }
            }
        }

        // 3. Cactus layer
        PlacePerimeterWall(builder, startX, startY, startZ, yCactus, StackWallBlock);
        var cactusState = Minecraft.Blocks.Cactus.WithProperty("age", CactusAge.ToString());
        for (int v = 2; v <= 16; v += 2)
        {
            for (int u = 2; u <= 16; u += 2)
            {
                builder.SetBlock(MapPosition(startX, startY, startZ, u, yCactus, v), cactusState);
            }
        }

        // 4. Break-bar layer
        PlacePerimeterWall(builder, startX, startY, startZ, yBreak, StackWallBlock);
        var breakState = CreateStackBreakBlockState();
        for (int v = 2; v <= 16; v += 2)
        {
            for (int u = 3; u <= 15; u += 4)
            {
                builder.SetBlock(MapPosition(startX, startY, startZ, u, yBreak, v), breakState);
            }
        }
    }

    private void PlaceRoof(SchematicBuilder builder, int startX, int startY, int startZ, int roofY, string roofBlock)
    {
        for (int v = 0; v < FootprintSize; v++)
        {
            for (int u = 0; u < FootprintSize; u++)
            {
                builder.SetBlock(MapPosition(startX, startY, startZ, u, roofY, v), roofBlock);
            }
        }
    }

    private void PlacePerimeterWall(SchematicBuilder builder, int startX, int startY, int startZ, int y, string blockId)
    {
        for (int i = 0; i < FootprintSize; i++)
        {
            builder.SetBlock(MapPosition(startX, startY, startZ, i, y, 0), blockId);
            builder.SetBlock(MapPosition(startX, startY, startZ, i, y, FootprintSize - 1), blockId);
        }

        for (int v = 1; v < FootprintSize - 1; v++)
        {
            builder.SetBlock(MapPosition(startX, startY, startZ, 0, y, v), blockId);
            builder.SetBlock(MapPosition(startX, startY, startZ, FootprintSize - 1, y, v), blockId);
        }
    }

    private void PlaceFurnace(SchematicBuilder builder, int startX, int startY, int startZ, int u, int y, int v)
    {
        var pos = MapPosition(startX, startY, startZ, u, y, v);
        var facing = CircuitLayout.RotateDirection(Direction.North, Facing);
        builder.SetBlock(pos, Minecraft.Blocks.Furnace.WithFacing(facing).WithLit(false));

        if (FurnaceFuel != null)
        {
            var fuel = FurnaceFuel.Clone();
            fuel.Slot = 1;
            builder.SetContainer(Minecraft.Blocks.Furnace, Minecraft.BlockEntities.Furnace, pos, fuel);
        }
        else
        {
            builder.SetContainer(Minecraft.Blocks.Furnace, Minecraft.BlockEntities.Furnace, pos);
        }
    }

    private void SetHopper(SchematicBuilder builder, int startX, int startY, int startZ, int u, int y, int v, Direction canonicalFacing)
    {
        var pos = MapPosition(startX, startY, startZ, u, y, v);
        var facing = CircuitLayout.RotateDirection(canonicalFacing, Facing);
        CircuitLayout.SetHopper(builder, pos, facing);
    }

    private void PlaceDoubleChest(
        SchematicBuilder builder,
        int startX,
        int startY,
        int startZ,
        (int U, int Y, int V) right,
        (int U, int Y, int V) left,
        Direction canonicalFacing,
        IReadOnlyList<ItemStack>? items = null)
    {
        var rightPos = MapPosition(startX, startY, startZ, right.U, right.Y, right.V);
        var leftPos = MapPosition(startX, startY, startZ, left.U, left.Y, left.V);
        var facing = CircuitLayout.RotateDirection(canonicalFacing, Facing);
        ItemStack[] clonedItems = items is { Count: > 0 } ? items.Select(item => item.Clone()).ToArray() : [];
        builder.SetDoubleChest(rightPos, leftPos, facing, clonedItems);
    }

    private BlockState CreateGlowLichen(Direction canonicalAttachmentFace)
    {
        var rotatedFace = CircuitLayout.RotateDirection(canonicalAttachmentFace, Facing);
        return Minecraft.Blocks.GlowLichen
            .WithProperty("down", "false")
            .WithProperty("up", "false")
            .WithProperty("north", rotatedFace == Direction.North ? "true" : "false")
            .WithProperty("east", rotatedFace == Direction.East ? "true" : "false")
            .WithProperty("south", rotatedFace == Direction.South ? "true" : "false")
            .WithProperty("west", rotatedFace == Direction.West ? "true" : "false")
            .WithWaterlogged(false);
    }

    private BlockState CreateIronBars(bool canonicalNorth, bool canonicalSouth)
    {
        var dirs = new HashSet<Direction>();
        if (canonicalNorth) dirs.Add(CircuitLayout.RotateDirection(Direction.North, Facing));
        if (canonicalSouth) dirs.Add(CircuitLayout.RotateDirection(Direction.South, Facing));

        return Minecraft.Blocks.IronBars
            .WithProperty("north", dirs.Contains(Direction.North) ? "true" : "false")
            .WithProperty("east", dirs.Contains(Direction.East) ? "true" : "false")
            .WithProperty("south", dirs.Contains(Direction.South) ? "true" : "false")
            .WithProperty("west", dirs.Contains(Direction.West) ? "true" : "false")
            .WithWaterlogged(false);
    }

    private BlockState CreateStackBreakBlockState()
    {
        string normalized = BreakBlock.Trim();
        bool isPostConnectable =
            normalized.Equals(Minecraft.Blocks.IronBars, StringComparison.OrdinalIgnoreCase) ||
            normalized.EndsWith("_pane", StringComparison.OrdinalIgnoreCase) ||
            (normalized.EndsWith("_fence", StringComparison.OrdinalIgnoreCase) &&
             !normalized.EndsWith("_fence_gate", StringComparison.OrdinalIgnoreCase));

        return isPostConnectable
            ? BreakBlock
                .WithProperty("north", "false")
                .WithProperty("east", "false")
                .WithProperty("south", "false")
                .WithProperty("west", "false")
                .WithWaterlogged(false)
            : new BlockState(BreakBlock);
    }

    private BlockPosition MapPosition(int startX, int startY, int startZ, int u, int y, int v) =>
        CircuitLayout.Map(startX, startY, startZ, u, y, v, FootprintSize - 1, FootprintSize - 1, Facing);

    private void ValidateConfiguration()
    {
        if (StackCount < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(StackCount), StackCount, "StackCount must be at least 1.");
        }

        CircuitLayout.ValidateHorizontalFacing(Facing);

        if (CactusAge is < 0 or > 15)
        {
            throw new ArgumentOutOfRangeException(nameof(CactusAge), CactusAge, "CactusAge must be between 0 and 15.");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(WaterWallBlock);
        ArgumentException.ThrowIfNullOrWhiteSpace(StackWallBlock);
        ArgumentException.ThrowIfNullOrWhiteSpace(FloorSlabBlock);
        ArgumentException.ThrowIfNullOrWhiteSpace(SandBlock);
        ArgumentException.ThrowIfNullOrWhiteSpace(BreakBlock);
        ArgumentException.ThrowIfNullOrWhiteSpace(CollectionChannelWallBlock);
        ArgumentException.ThrowIfNullOrWhiteSpace(IceBlock);
        ArgumentException.ThrowIfNullOrWhiteSpace(AlignmentBlock);

        if (RoofBlock != null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(RoofBlock);
        }

        if (FurnaceFuel != null && FurnaceFuel.Count is < 1 or > 64)
        {
            throw new ArgumentOutOfRangeException(nameof(FurnaceFuel), FurnaceFuel.Count, "Furnace fuel count must be between 1 and 64.");
        }

        ValidateDoubleChestItems(CollectionChestItems, nameof(CollectionChestItems));
        ValidateDoubleChestItems(DyeChestItems, nameof(DyeChestItems));
        ValidateDoubleChestItems(BoneMealChestItems, nameof(BoneMealChestItems));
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

    private static bool IsCactusColumn(int u, int v) =>
        u is >= 2 and <= 16 && v is >= 2 and <= 16 && u % 2 == 0 && v % 2 == 0;

    private static bool IsDropHole(int u, int v)
    {
        foreach (var (holeU, holeV) in DropHoles)
        {
            if (holeU == u && holeV == v)
            {
                return true;
            }
        }

        return false;
    }

    private static IReadOnlyDictionary<(int U, int V), int> ComputeStackWaterLevels()
    {
        var levels = new Dictionary<(int U, int V), int>();
        var queue = new Queue<(int U, int V)>();

        foreach (var source in StackWaterSources)
        {
            levels[source] = 0;
            queue.Enqueue(source);
        }

        ReadOnlySpan<(int Du, int Dv)> offsets = [(1, 0), (-1, 0), (0, 1), (0, -1)];
        while (queue.Count > 0)
        {
            var (u, v) = queue.Dequeue();
            int currentLevel = levels[(u, v)];
            if (currentLevel >= 7)
            {
                continue;
            }

            foreach (var (du, dv) in offsets)
            {
                int nu = u + du;
                int nv = v + dv;
                if (nu is < InteriorMin or > InteriorMax || nv is < InteriorMin or > InteriorMax || IsCactusColumn(nu, nv))
                {
                    continue;
                }

                if (!levels.TryGetValue((nu, nv), out int existing) || existing > currentLevel + 1)
                {
                    levels[(nu, nv)] = currentLevel + 1;
                    queue.Enqueue((nu, nv));
                }
            }
        }

        return levels;
    }

    private static (int U, int V)[] BuildCollectionBlueIceCells()
    {
        var cells = new List<(int U, int V)>();
        for (int u = 4; u <= 13; u++)
        {
            cells.Add((u, 5));
            cells.Add((u, 13));
        }

        foreach (int v in new[] { 6, 8, 10, 12 })
        {
            cells.Add((4, v));
            if (v > 6)
            {
                cells.Add((13, v));
            }
        }

        for (int u = 4; u <= 11; u++)
        {
            cells.Add((u, 7));
            cells.Add((u, 11));
        }

        for (int u = 4; u <= 9; u++)
        {
            cells.Add((u, 9));
        }

        foreach (int v in new[] { 7, 9, 11 })
        {
            cells.Add((13, v));
        }

        return cells.ToArray();
    }

    private static (int U, int V)[] BuildCollectionChannelWallCells()
    {
        var cells = new List<(int U, int V)>();
        for (int u = 3; u <= 14; u++)
        {
            cells.Add((u, 4));
            cells.Add((u, 14));
        }

        for (int v = 5; v <= 13; v++)
        {
            cells.Add((3, v));
        }

        cells.Add((14, 5));

        for (int u = 5; u <= 13; u++)
        {
            cells.Add((u, 6));
        }

        foreach (int v in new[] { 8, 10, 12 })
        {
            for (int u = 5; u <= 12; u++)
            {
                cells.Add((u, v));
            }
        }

        cells.Add((12, 7));
        cells.Add((10, 9));
        cells.Add((12, 9));
        cells.Add((12, 11));

        return cells.ToArray();
    }
}
