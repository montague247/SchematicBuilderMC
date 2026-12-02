using Charon;
using fNbt;
using SchematicBuilderMC.Builder;
using SchematicBuilderMC.Enums;
using SchematicBuilderMC.Extensions;
using SchematicBuilderMC.Models;
using SchematicBuilderMC.Registries;
using SchematicBuilderMC.Schematics.Contraptions;
using SchematicBuilderMC.Schematics.Redstone.Internal;

namespace SchematicBuilderMC.Schematics.Farms;

/// <summary>
/// Builds a silverfish-and-oozing slime laboratory farm with either a TNT duper or magma killing floor,
/// an Allay infestation chamber with a 5-second activation wireline, a tripwire-and-observer detector driving a
/// one-shot Etho hopper clock (default 45 seconds) for Splash Potion of Oozing, configurable <see cref="PotionBrewerSchematicCreator"/>
/// supplies, optional <see cref="LightBlockId"/> edge lighting, and a default Slime Block auto-crafter basement.
/// </summary>
public sealed class SlimeLaboratorySchematicCreator : SchematicCreator
{
    private const int Radius = 7;
    private const int BaseWidth = 2;
    private const int Width = (BaseWidth + Radius) * 2 + 1;
    private const int Length = Width;
    private const int CenterX = BaseWidth + Radius;
    private const int CenterZ = CenterX;
    private const int DispenserSlotCount = 9;
    private const int UpperPlatformHalfSize = 3; // 7x7 square around (CenterX, CenterZ)
    private const int CobwebChamberHeight = 3;
    private const int DefaultChamberHeight = CobwebChamberHeight + 1; // Clears minimal observer/tripwire layer beneath the watered platform
    private const int AutoCrafterBasementHeight = 2;
    private const int PotionBrewerHeight = 7;
    private const int PotionBrewerStartX = 1;
    private const int PotionBrewerOutputHopperX = PotionBrewerStartX + 5;

    /// <summary>
    /// Default number of persistent Allays placed inside the waterlogged slab chamber (matches the per-block maximum).
    /// </summary>
    public const int DefaultAllayCount = MaxAllaysPerBlock;

    /// <summary>
    /// Maximum Allays allowed in the single-block chamber (matches Minecraft's default <c>max_entity_cramming</c> limit).
    /// </summary>
    public const int MaxAllaysPerBlock = 24;

    private static readonly (int Dx, int Dz)[] ChamberWallOffsets = [(1, 0), (-1, 0), (0, -1), (0, 1)];
    private static readonly int[] ReferenceCrafterDisabledSlots = [0, 1, 2, 3, 4, 5, 6, 7];

    /// <summary>
    /// Killing mechanism used for spawned slimes (default <see cref="SlimeLaboratoryType.Tnt"/>).
    /// </summary>
    public SlimeLaboratoryType LaboratoryType { get; set; } = SlimeLaboratoryType.Tnt;

    /// <summary>
    /// Height of the glass slime-spawning cylinder in blocks (default <c>16</c>, minimum <c>4</c>).
    /// </summary>
    public int CylinderHeight { get; set; } = 16;

    /// <summary>
    /// Controls whether the killing-chamber dispenser starts empty, pre-filled with Splash Potions of Oozing,
    /// or connected to an automatic <see cref="PotionBrewerSchematicCreator"/> (default <see cref="SlimeLaboratoryPotionMode.PotionBrewer"/>).
    /// </summary>
    public SlimeLaboratoryPotionMode PotionMode { get; set; } = SlimeLaboratoryPotionMode.PotionBrewer;

    /// <summary>
    /// Controls whether the upper Allay Splash Potion of Infestation dispenser starts empty, pre-filled,
    /// or connected to an automatic <see cref="PotionBrewerSchematicCreator"/> (default <see cref="SlimeLaboratoryPotionMode.PotionBrewer"/>).
    /// </summary>
    public SlimeLaboratoryPotionMode InfestationPotionMode { get; set; } = SlimeLaboratoryPotionMode.PotionBrewer;

    /// <summary>
    /// Delay timer duration before the dispenser triggers once silverfish pass the sensor (default <c>45</c> seconds).
    /// Further sensor triggers are ignored until the timer cycle completes.
    /// </summary>
    public TimeSpan TimerDuration { get; set; } = TimeSpan.FromSeconds(45);

    /// <summary>
    /// Number of persistent Allays placed inside the waterlogged slab contraption above the center fence gate
    /// (optional; default <c>24</c>, valid range <c>0</c>..<c>24</c> to prevent entity cramming in one block).
    /// </summary>
    public int AllayCount { get; set; } = DefaultAllayCount;

    /// <summary>
    /// Includes an automatic <see cref="Minecraft.Blocks.Crafter"/> contraption below the collecting hopper
    /// that crafts collected slime balls directly into slime blocks (default <c>true</c>).
    /// </summary>
    public bool IncludeAutoCrafter { get; set; } = true;

    /// <summary>
    /// Optional solid light block placed along the bottom perimeter edges of the slime cylinder and
    /// the silverfish spawning chamber (default <see cref="Minecraft.Blocks.VerdantFroglight"/>; <c>null</c> disables lighting).
    /// </summary>
    public string? LightBlockId { get; set; } = Minecraft.Blocks.VerdantFroglight;

    /// <summary>
    /// Configures <see cref="LaboratoryType"/> and returns this creator instance.
    /// </summary>
    public SlimeLaboratorySchematicCreator WithLaboratoryType(SlimeLaboratoryType laboratoryType)
    {
        LaboratoryType = laboratoryType;
        return this;
    }

    /// <summary>
    /// Configures <see cref="CylinderHeight"/> and returns this creator instance.
    /// </summary>
    public SlimeLaboratorySchematicCreator WithCylinderHeight(int cylinderHeight)
    {
        CylinderHeight = cylinderHeight;
        return this;
    }

    /// <summary>
    /// Configures <see cref="PotionMode"/> and returns this creator instance.
    /// </summary>
    public SlimeLaboratorySchematicCreator WithPotionMode(SlimeLaboratoryPotionMode potionMode)
    {
        PotionMode = potionMode;
        return this;
    }

    /// <summary>
    /// Configures <see cref="InfestationPotionMode"/> and returns this creator instance.
    /// </summary>
    public SlimeLaboratorySchematicCreator WithInfestationPotionMode(SlimeLaboratoryPotionMode potionMode)
    {
        InfestationPotionMode = potionMode;
        return this;
    }

    /// <summary>
    /// Configures <see cref="TimerDuration"/> and returns this creator instance.
    /// </summary>
    public SlimeLaboratorySchematicCreator WithTimerDuration(TimeSpan timerDuration)
    {
        TimerDuration = timerDuration;
        return this;
    }

    /// <summary>
    /// Configures <see cref="AllayCount"/> and returns this creator instance.
    /// </summary>
    public SlimeLaboratorySchematicCreator WithAllayCount(int allayCount)
    {
        AllayCount = allayCount;
        return this;
    }

    /// <summary>
    /// Configures <see cref="IncludeAutoCrafter"/> and returns this creator instance.
    /// </summary>
    public SlimeLaboratorySchematicCreator WithAutoCrafter(bool includeAutoCrafter = true)
    {
        IncludeAutoCrafter = includeAutoCrafter;
        return this;
    }

    /// <summary>
    /// Configures <see cref="LightBlockId"/> and returns this creator instance.
    /// </summary>
    public SlimeLaboratorySchematicCreator WithLightBlock(string? lightBlockId)
    {
        LightBlockId = lightBlockId;
        return this;
    }

    public override SchematicBuilder Create()
    {
        ValidateConfiguration();

        int baseY = IncludeAutoCrafter ? AutoCrafterBasementHeight : 0;
        int topLayerY = baseY + CylinderHeight + 1;
        int chamberBottomY = topLayerY + 1;
        int observerY = chamberBottomY + CobwebChamberHeight;
        int cobwebTopY = observerY - 1;
        int chamberHeight = PotionMode == SlimeLaboratoryPotionMode.PotionBrewer ? PotionBrewerHeight : DefaultChamberHeight;
        int chamberTopY = chamberBottomY + chamberHeight - 1;
        int platformY = chamberTopY + 1;
        int baseHeight = platformY + 8;
        int height = InfestationPotionMode == SlimeLaboratoryPotionMode.PotionBrewer
            ? Math.Max(baseHeight, platformY + 4 + PotionBrewerHeight)
            : baseHeight;

        var builder = SchematicBuilder.Create(Width, height, Length, Rotation)
            .WithOffset(0, 0, 0)
            .WithName($"Slime Laboratory with {LaboratoryType.Value()}")
            .WithAuthor("Dirk Helbig")
            .WithDescription("A slime laboratory schematic to produce slimes");

        if (IncludeAutoCrafter)
        {
            PlaceAutoCrafterBasement(builder);
        }

        PlaceBaseAndCylinder(builder, baseY, topLayerY);
        PlaceKillingChamber(builder, topLayerY, chamberBottomY, cobwebTopY, chamberTopY);
        PlaceUpperQuartzPlatform(builder, platformY);
        PlaceAllaySlabContraption(builder, platformY + 1);
        PlaceDispenserAndPotionSupply(builder, chamberBottomY);
        PlaceSilverfishTimerCircuit(builder, chamberBottomY, observerY);

        if (LaboratoryType == SlimeLaboratoryType.Tnt)
        {
            PlaceTntMechanism(builder, chamberTopY);
        }

        // Center hopper must be set after any magma floor circle so collection remains unobstructed.
        CircuitLayout.SetHopper(builder, new BlockPosition(CenterX, baseY, CenterZ), Direction.Down);

        return builder;
    }

    private void PlaceUpperQuartzPlatform(SchematicBuilder builder, int platformY)
    {
        int minX = CenterX - UpperPlatformHalfSize;
        int maxX = CenterX + UpperPlatformHalfSize;
        int minZ = CenterZ - UpperPlatformHalfSize;
        int maxZ = CenterZ + UpperPlatformHalfSize;

        builder.Fill(minX, platformY, minZ, maxX, platformY, maxZ, Minecraft.Blocks.QuartzBlock);
        builder.SetBlock(CenterX, platformY, CenterZ, Minecraft.Blocks.Air);

        int wallMinX = minX - 1;
        int wallMaxX = maxX + 1;
        int wallMinZ = minZ - 1;
        int wallMaxZ = maxZ + 1;
        int wallTopY = platformY + 3;
        int waterY = platformY + 1;

        FillWallPerimeter(builder, wallMinX, wallMaxX, wallMinZ, wallMaxZ, platformY, wallTopY, Minecraft.Blocks.QuartzBlock);

        if (LightBlockId != null)
        {
            FillWallPerimeter(builder, wallMinX, wallMaxX, wallMinZ, wallMaxZ, waterY, waterY, LightBlockId);
        }

        builder.SetBlock(CenterX, waterY, CenterZ, Minecraft.Blocks.OakFenceGate.WithFacing("north").WithOpen(true));

        var waterSource = Minecraft.Blocks.Water.WithLevel(0);
        builder.SetBlock(minX, waterY, minZ, waterSource);
        builder.SetBlock(maxX, waterY, minZ, waterSource);
        builder.SetBlock(minX, waterY, maxZ, waterSource);
        builder.SetBlock(maxX, waterY, maxZ, waterSource);
    }

    private void PlaceAllaySlabContraption(SchematicBuilder builder, int fenceGateY)
    {
        int podY = fenceGateY + 1;
        int podRoofY = fenceGateY + 2;
        int podCeilingY = fenceGateY + 3;

        BlockState topQuartzSlab = Minecraft.Blocks.QuartzSlab.WithSlabType(SlabType.Top);
        BlockState bottomQuartzSlab = Minecraft.Blocks.QuartzSlab.WithSlabType(SlabType.Bottom);

        // Floor & open exit gates at podY: top slab holds Allays above the 0.5-block floor while open fence gates
        // on the north and east sides let spawned silverfish fall straight into the water funnel below.
        builder.SetBlock(CenterX, podY, CenterZ, topQuartzSlab);
        builder.SetBlock(CenterX, podY, CenterZ - 1, Minecraft.Blocks.OakFenceGate.WithFacing("south").WithOpen(true));
        builder.SetBlock(CenterX + 1, podY, CenterZ, Minecraft.Blocks.OakFenceGate.WithFacing("west").WithOpen(true));

        // Activatable Allay damage chamber at podRoofY: starts dry (Air) so Allays only drown while water is dispensed.
        // West dispenser places/retracts 1 WaterBucket; south dispenser sprays Splash Potion of Infestation;
        // north and east top slabs (0.5-tall opening < 0.6 Allay height) contain Allays while letting silverfish exit.
        builder.SetBlock(CenterX, podRoofY, CenterZ, Minecraft.Blocks.Air);
        builder.SetBlock(CenterX, podCeilingY, CenterZ, bottomQuartzSlab);

        builder.SetBlock(CenterX, podRoofY, CenterZ - 1, topQuartzSlab);
        builder.SetBlock(CenterX + 1, podRoofY, CenterZ, topQuartzSlab);

        // Water bucket dispenser (west, facing east) + floor button on top to manually toggle water
        builder.SetBlock(CenterX - 1, podRoofY, CenterZ, Minecraft.Blocks.Dispenser.FacingEast());
        builder.SetContainer(
            Minecraft.Blocks.Dispenser,
            Minecraft.BlockEntities.Dispenser,
            CenterX - 1,
            podRoofY,
            CenterZ,
            new ItemStack(Minecraft.Items.WaterBucket, count: 1, slot: 0));

        // Splash Potion of Infestation dispenser (south, facing north) + optional PotionBrewer supply
        int infestationDispenserZ = CenterZ + 1;
        builder.SetBlock(CenterX, podRoofY, infestationDispenserZ, Minecraft.Blocks.Dispenser.FacingNorth());
        PlaceInfestationPotionSupply(builder, podRoofY, infestationDispenserZ);

        // Simulation wireline + button (west end at 1, podRoofY + 1, 9): triggers WaterBucket immediately and Infestation ~5 seconds later
        PlaceAllayActivationWireline(builder, podY, podRoofY);

        for (int i = 0; i < AllayCount; i++)
        {
            builder.AddEntity(
                new Entity(Minecraft.Entities.Allay, CenterX + 0.5, podRoofY + 0.2, CenterZ + 0.5)
                    .WithPersistenceRequired());
        }
    }

    private void PlaceInfestationPotionSupply(SchematicBuilder builder, int podRoofY, int dispenserZ)
    {
        switch (InfestationPotionMode)
        {
            case SlimeLaboratoryPotionMode.Empty:
                break;

            case SlimeLaboratoryPotionMode.Filled:
                FillDispenserWithSplashPotion(builder, CenterX, podRoofY, dispenserZ, "minecraft:infested");
                break;

            case SlimeLaboratoryPotionMode.PotionBrewer:
                int brewerY = podRoofY + 1;
                int brewerZ = 15;
                builder.Create(CreateSplashPotionBrewer("infested"), PotionBrewerStartX, brewerY, brewerZ);

                for (int x = PotionBrewerOutputHopperX + 1; x < CenterX; x++)
                {
                    CircuitLayout.SetHopper(builder, new BlockPosition(x, brewerY, brewerZ), Direction.East);
                }

                for (int z = brewerZ; z > dispenserZ; z--)
                {
                    CircuitLayout.SetHopper(builder, new BlockPosition(CenterX, brewerY, z), Direction.North);
                }

                CircuitLayout.SetHopper(builder, new BlockPosition(CenterX, brewerY, dispenserZ), Direction.Down);
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(InfestationPotionMode), InfestationPotionMode, null);
        }
    }

    private static void PlaceAllayActivationWireline(SchematicBuilder builder, int podY, int podRoofY)
    {
        BlockState topQuartzSlab = Minecraft.Blocks.QuartzSlab.WithSlabType(SlabType.Top);

        // Exterior quartz support shelf at y = podY (outside X = 5..13, Z = 5..13 quartz wall)
        builder.Fill(1, podY, CenterZ, 4, podY, CenterZ, Minecraft.Blocks.QuartzBlock);
        builder.Fill(3, podY, 10, 4, podY, 13, Minecraft.Blocks.QuartzBlock);
        builder.Fill(3, podY, 14, 10, podY, 14, Minecraft.Blocks.QuartzBlock);

        // Elevated interior slab supports at y = podY (above corner water streams at fenceGateY)
        builder.SetBlock(6, podY, CenterZ, topQuartzSlab);
        builder.SetBlock(7, podY, CenterZ, topQuartzSlab);
        builder.SetBlock(10, podY, 10, topQuartzSlab);
        builder.SetBlock(10, podY, 11, topQuartzSlab);
        builder.SetBlock(10, podY, 12, topQuartzSlab);

        // Simulation button at west end of wireline (1, podRoofY + 1, 9) -> triggers WaterBucket Dispenser (8, podRoofY, 9) immediately (1 rt)
        builder.SetBlock(1, podRoofY, CenterZ, Minecraft.Blocks.QuartzBlock);
        CircuitLayout.SetButton(builder, new BlockPosition(1, podRoofY + 1, CenterZ), BlockFace.Floor, Direction.West);
        builder.SetBlock(2, podRoofY, CenterZ, CircuitLayout.CreateAxisWire(Direction.East, alignedWithForwardAxis: true));
        builder.SetBlock(3, podRoofY, CenterZ, CircuitLayout.CreateWire(Direction.East, north: false, east: true, south: true, west: true));
        CircuitLayout.SetRepeater(builder, new BlockPosition(4, podRoofY, CenterZ), Direction.East, delay: 1);
        builder.SetBlock(6, podRoofY, CenterZ, CircuitLayout.CreateAxisWire(Direction.East, alignedWithForwardAxis: true));
        builder.SetBlock(7, podRoofY, CenterZ, CircuitLayout.CreateAxisWire(Direction.East, alignedWithForwardAxis: true));

        // 5-second delayed branch (13 x 4 rt = 52 rt total, +51 rt after water deploys):
        // South along x = 3 -> east along z = 14 -> north along x = 10 through wall (10, podRoofY, 13) -> strong-powered QuartzBlock (10, podRoofY, 10) -> Infestation Dispenser (9, podRoofY, 10)
        for (int z = 10; z <= 13; z++)
        {
            CircuitLayout.SetRepeater(builder, new BlockPosition(3, podRoofY, z), Direction.South, delay: 4);
        }

        builder.SetBlock(3, podRoofY, 14, CircuitLayout.CreateWire(Direction.East, north: true, east: true, south: false, west: false));
        for (int x = 4; x <= 9; x++)
        {
            CircuitLayout.SetRepeater(builder, new BlockPosition(x, podRoofY, 14), Direction.East, delay: 4);
        }

        builder.SetBlock(10, podRoofY, 14, CircuitLayout.CreateWire(Direction.East, north: true, east: false, south: false, west: true));
        for (int z = 11; z <= 13; z++)
        {
            CircuitLayout.SetRepeater(builder, new BlockPosition(10, podRoofY, z), Direction.North, delay: 4);
        }

        builder.SetBlock(10, podRoofY, 10, Minecraft.Blocks.QuartzBlock);
    }

    private static void PlaceAutoCrafterBasement(SchematicBuilder builder)
    {
        builder.SetCircle(CenterX, 0, CenterZ, BaseWidth + Radius, Minecraft.Blocks.QuartzBlock);

        // Main crafter directly below the collecting hopper (CenterX, baseY = 2, CenterZ):
        // all 9 slots enabled so 9 slime balls compact directly into 1 slime block and eject downward.
        SetConfiguredCrafter(builder, CenterX, 1, CenterZ, "down_north", Array.Empty<int>());

        // Subtract comparator (output = 9 - 8 = 1 only when all 9 slots hold >= 1 slime ball)
        CircuitLayout.SetComparator(builder, new BlockPosition(10, 1, CenterZ), Direction.East, subtractMode: true);
        CircuitLayout.SetComparator(builder, new BlockPosition(10, 1, 10), Direction.North, subtractMode: false);
        SetConfiguredCrafter(builder, 10, 1, 11, "north_up", ReferenceCrafterDisabledSlots);

        // Pulse-and-reset loop around the north-east side back into the main crafter
        CircuitLayout.SetRepeater(builder, new BlockPosition(11, 1, CenterZ), Direction.East, delay: 1);
        builder.SetBlock(12, 1, CenterZ, Minecraft.Blocks.QuartzBlock);
        builder.SetBlock(12, 1, 8, CircuitLayout.CreateWire(Direction.East, north: false, east: false, south: true, west: true));
        builder.SetBlock(11, 1, 8, CircuitLayout.CreateAxisWire(Direction.East, alignedWithForwardAxis: true));
        builder.SetBlock(10, 1, 8, CircuitLayout.CreateWire(Direction.East, north: true, east: true, south: true, west: false));
        builder.SetBlock(10, 1, 7, CircuitLayout.CreateWire(Direction.East, north: false, east: false, south: true, west: true));
        builder.SetBlock(9, 1, 7, CircuitLayout.CreateWire(Direction.East, north: false, east: true, south: true, west: false));
        CircuitLayout.SetRepeater(builder, new BlockPosition(CenterX, 1, 8), Direction.South, delay: 1);

        // Output hopper line (y = 0) piping crafted slime blocks south into an accessible double chest
        for (int z = CenterZ; z <= 16; z++)
        {
            CircuitLayout.SetHopper(builder, new BlockPosition(CenterX, 0, z), Direction.South);
        }

        builder.SetBlock(8, 0, 17, Minecraft.Blocks.Chest.FacingSouth().WithType("right"));
        builder.SetContainer(Minecraft.Blocks.Chest, Minecraft.BlockEntities.Chest, 8, 0, 17);
        builder.SetBlock(CenterX, 0, 17, Minecraft.Blocks.Chest.FacingSouth().WithType("left"));
        builder.SetContainer(Minecraft.Blocks.Chest, Minecraft.BlockEntities.Chest, CenterX, 0, 17);
    }

    private void PlaceBaseAndCylinder(SchematicBuilder builder, int baseY, int topLayerY)
    {
        builder.SetCircle(CenterX, baseY, CenterZ, BaseWidth + Radius, Minecraft.Blocks.QuartzBlock);

        var gradient = new BlockGradient(
            [Minecraft.Blocks.LimeStainedGlass, Minecraft.Blocks.GreenStainedGlass],
            GradientTransition.Fuzzy,
            [35],
            true,
            42);

        builder.SetCylinder(CenterX, baseY + 1, CenterZ, Radius, CylinderHeight, gradient, filled: false);
        builder.SetCylinderWater(CenterX, baseY + 1, CenterZ, Radius);
        builder.SetCylinderBase(CenterX, baseY + 1, CenterZ, Radius, 2, 2, Minecraft.Blocks.DeepslateBricks);
        builder.SetCylinderTop(CenterX, baseY + 1 + CylinderHeight - 2, CenterZ, Radius, 2, 2, Minecraft.Blocks.DeepslateBricks);

        if (LaboratoryType == SlimeLaboratoryType.Magma)
        {
            int magmaRadius = LightBlockId == null ? Radius : Radius - 1;
            builder.SetCircle(CenterX, baseY, CenterZ, magmaRadius, Minecraft.Blocks.MagmaBlock);
        }

        if (LightBlockId != null)
        {
            builder.SetCircle(CenterX, baseY + 1, CenterZ, Radius, LightBlockId, filled: false);
        }

        builder.SetCircle(CenterX, topLayerY, CenterZ, BaseWidth + Radius, Minecraft.Blocks.QuartzBlock);
    }

    private static void PlaceKillingChamber(SchematicBuilder builder, int topLayerY, int chamberBottomY, int cobwebTopY, int chamberTopY)
    {
        builder.Fill(CenterX, topLayerY, CenterZ, CenterX, cobwebTopY, CenterZ, Minecraft.Blocks.Cobweb);

        foreach (var (dx, dz) in ChamberWallOffsets)
        {
            builder.Fill(
                CenterX + dx,
                chamberBottomY,
                CenterZ + dz,
                CenterX + dx,
                chamberTopY,
                CenterZ + dz,
                Minecraft.Blocks.Glass);
        }
    }

    private void PlaceDispenserAndPotionSupply(SchematicBuilder builder, int chamberBottomY)
    {
        int dispenserZ = CenterZ + 1;
        builder.SetBlock(CenterX, chamberBottomY, dispenserZ, Minecraft.Blocks.Dispenser.FacingNorth());

        switch (PotionMode)
        {
            case SlimeLaboratoryPotionMode.Empty:
                break;

            case SlimeLaboratoryPotionMode.Filled:
                FillDispenserWithSplashPotion(builder, CenterX, chamberBottomY, dispenserZ, "minecraft:oozing");
                break;

            case SlimeLaboratoryPotionMode.PotionBrewer:
                builder.Create(CreateSplashPotionBrewer("oozing"), PotionBrewerStartX, chamberBottomY, dispenserZ);

                for (int x = PotionBrewerOutputHopperX + 1; x < CenterX; x++)
                {
                    CircuitLayout.SetHopper(builder, new BlockPosition(x, chamberBottomY, dispenserZ), Direction.East);
                }
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(PotionMode), PotionMode, null);
        }
    }

    /// <summary>
    /// Places a tripwire + north-facing observer at the minimal height above the cobwebs and a one-shot
    /// sticky/regular piston Etho hopper clock on the upper quartz deck so passing silverfish trigger
    /// a single cycle that fires the dispenser once when Hopper A empties.
    /// </summary>
    private void PlaceSilverfishTimerCircuit(SchematicBuilder builder, int y, int observerY)
    {
        int timerItemCount = GetTimerItemCount();
        int compASignal = CalculateContainerComparatorSignal(timerItemCount);

        // Ensure solid quartz support beneath the hopper clock and dispenser output line at y = chamberBottomY
        builder.Fill(9, y - 1, 11, 16, y - 1, 13, Minecraft.Blocks.QuartzBlock);

        // Silverfish detector: pass-through tripwire above top cobweb + observer looking north at it
        builder.SetBlock(
            CenterX,
            observerY,
            CenterZ,
            Minecraft.Blocks.Tripwire
                .WithProperty("attached", "false")
                .WithProperty("disarmed", "false")
                .WithProperty("powered", "false")
                .WithProperty("north", "false")
                .WithProperty("east", "false")
                .WithProperty("south", "false")
                .WithProperty("west", "false"));
        CircuitLayout.SetObserver(builder, new BlockPosition(CenterX, observerY, CenterZ + 1), Direction.North);
        builder.SetBlock(CenterX, observerY, CenterZ + 2, Minecraft.Blocks.QuartzBlock);

        // Signal bridge underneath the observer output block (9, observerY, 11) -> top-slab wire (9..12, y+2, 11) -> (12, y+2, 12) above sticky piston (12, y+1, 13)
        BlockState topSlab = Minecraft.Blocks.QuartzSlab.WithSlabType(SlabType.Top);
        for (int x = CenterX; x <= 12; x++)
        {
            builder.SetBlock(x, y + 1, CenterZ + 2, topSlab);
            builder.SetBlock(
                x,
                y + 2,
                CenterZ + 2,
                x < 12
                    ? CircuitLayout.CreateAxisWire(Direction.East, alignedWithForwardAxis: true)
                    : CircuitLayout.CreateWire(Direction.East, north: false, east: false, south: true, west: true));
        }

        builder.SetBlock(12, y + 1, 12, topSlab);
        builder.SetBlock(12, y + 2, 12, CircuitLayout.CreateAxisWire(Direction.East, alignedWithForwardAxis: false));

        // Dispenser firing line from Hopper A empty torch (10, y, 13) -> (9, y, 11..13) -> Dispenser (9, y, 10)
        builder.SetBlock(9, y, 11, CircuitLayout.CreateAxisWire(Direction.East, alignedWithForwardAxis: false));
        builder.SetBlock(9, y, 12, CircuitLayout.CreateAxisWire(Direction.East, alignedWithForwardAxis: false));
        builder.SetBlock(9, y, 13, CircuitLayout.CreateWire(Direction.East, north: true, east: true, south: false, west: false));
        builder.SetBlock(10, y, 13, Minecraft.Blocks.RedstoneWallTorch.WithFacing(Direction.West).WithLit(false));

        // One-shot Etho hopper clock (X = 11..16, Z = 13, Y = y..y+1): Hopper A at x = 13 holds timerItemCount items, Hopper B at x = 14
        builder.SetBlock(11, y, 13, Minecraft.Blocks.QuartzBlock);
        SetComparatorWithOutput(builder, new BlockPosition(12, y, 13), Direction.West, outputSignal: compASignal);
        CircuitLayout.SetHopper(
            builder,
            new BlockPosition(13, y, 13),
            Direction.East,
            enabled: false,
            CircuitLayout.CreateItemStacks(Minecraft.Items.Cobblestone, timerItemCount, maxSlots: 5));
        CircuitLayout.SetHopper(builder, new BlockPosition(14, y, 13), Direction.West, enabled: true);
        SetComparatorWithOutput(builder, new BlockPosition(15, y, 13), Direction.East, outputSignal: 0);
        builder.SetBlock(16, y, 13, Minecraft.Blocks.QuartzBlock);

        // Sticky piston at x = 12 (unextended BUD state while idle) pushes RedstoneBlock from x = 13 to x = 14 when triggered;
        // regular piston at x = 15 retracts at the end of the return half-cycle without updating x = 12, keeping the clock single-shot.
        builder.SetBlock(11, y + 1, 13, CircuitLayout.CreateWire(Direction.East, north: true, east: true, south: true, west: true, power: compASignal));
        builder.SetPiston(12, y + 1, 13, Direction.East, sticky: true);
        builder.SetBlock(13, y + 1, 13, Minecraft.Blocks.RedstoneBlock);
        builder.SetPiston(15, y + 1, 13, Direction.West, sticky: false);
        builder.SetBlock(16, y + 1, 13, CircuitLayout.CreateWire(Direction.East, north: true, east: true, south: true, west: true));
    }

    private static void FillWallPerimeter(
        SchematicBuilder builder,
        int minX,
        int maxX,
        int minZ,
        int maxZ,
        int minY,
        int maxY,
        string blockId)
    {
        builder.Fill(minX, minY, minZ, maxX, maxY, minZ, blockId);
        builder.Fill(minX, minY, maxZ, maxX, maxY, maxZ, blockId);
        builder.Fill(minX, minY, minZ, minX, maxY, maxZ, blockId);
        builder.Fill(maxX, minY, minZ, maxX, maxY, maxZ, blockId);
    }

    private static void SetConfiguredCrafter(SchematicBuilder builder, int x, int y, int z, string orientation, int[] disabledSlots)
    {
        builder.SetBlock(
            x,
            y,
            z,
            Minecraft.Blocks.Crafter
                .WithProperty("orientation", orientation)
                .WithProperty("crafting", "false")
                .WithProperty("triggered", "false"));
        builder.SetCrafter(x, y, z, disabledSlots);
    }

    private static PotionBrewerSchematicCreator CreateSplashPotionBrewer(string recipe) => new()
    {
        Facing = Direction.East,
        Recipe = recipe,
        PotionItemId = Minecraft.Items.SplashPotion
    };

    private static void FillDispenserWithSplashPotion(SchematicBuilder builder, int x, int y, int z, string potionId)
    {
        ItemStack[] potions = CreateSplashPotion(potionId).ToItemStacks(DispenserSlotCount, count: 1);
        builder.SetContainer(Minecraft.Blocks.Dispenser, Minecraft.BlockEntities.Dispenser, x, y, z, potions);
    }

    private static void SetComparatorWithOutput(SchematicBuilder builder, BlockPosition position, Direction signalDirection, int outputSignal)
    {
        CircuitLayout.SetComparator(builder, position, signalDirection, subtractMode: false, powered: outputSignal > 0);
        builder.AddBlockEntity(new BlockEntity(
            Minecraft.BlockEntities.Comparator,
            position,
            new NbtCompound("Data")
            {
                new NbtInt("OutputSignal", outputSignal)
            }));
    }

    private static int CalculateContainerComparatorSignal(int totalItems, int maxStackSize = 64, int slotCount = 5)
    {
        if (totalItems <= 0)
        {
            return 0;
        }

        double fullness = (double)totalItems / (slotCount * maxStackSize);
        return Math.Clamp(1 + (int)Math.Floor(fullness * 14.0), 1, 15);
    }

    private int GetTimerItemCount()
    {
        int ticks = CircuitLayout.ResolveGameTicks(TimerDuration, null, defaultGameTicks: 300, minGameTicks: 16, stepGameTicks: 16);
        return Math.Clamp((int)Math.Round(ticks / 16.0), 1, 320);
    }

    private static void PlaceTntMechanism(SchematicBuilder builder, int chamberTopY)
    {
        int tntDropX = CenterX + 2;
        int tntDropZ = CenterZ;

        builder.SetBlock(tntDropX, chamberTopY, tntDropZ, Minecraft.Blocks.Air);
        builder.SetBlock(tntDropX, chamberTopY + 1, tntDropZ, Minecraft.Blocks.OakFenceGate.WithFacing("north").WithOpen(true));
        builder.SetBlock(tntDropX, chamberTopY, tntDropZ + 1, Minecraft.Blocks.DioriteWall);
        builder.SetBlock(tntDropX, chamberTopY, tntDropZ - 1, Minecraft.Blocks.DioriteWall);
        builder.SetBlock(tntDropX + 1, chamberTopY, tntDropZ, Minecraft.Blocks.DioriteWall);

        builder.CreateAtDropPosition(
            new TntDuperSchematicCreator { IncludeTriggerButton = true },
            tntDropX,
            chamberTopY + 5,
            tntDropZ);
    }

    private void ValidateConfiguration()
    {
        if (!Enum.IsDefined(LaboratoryType))
        {
            throw new ArgumentOutOfRangeException(nameof(LaboratoryType), LaboratoryType, "Unsupported slime laboratory type.");
        }

        if (!Enum.IsDefined(PotionMode))
        {
            throw new ArgumentOutOfRangeException(nameof(PotionMode), PotionMode, "Unsupported potion supply mode.");
        }

        if (!Enum.IsDefined(InfestationPotionMode))
        {
            throw new ArgumentOutOfRangeException(nameof(InfestationPotionMode), InfestationPotionMode, "Unsupported infestation potion supply mode.");
        }

        if (LightBlockId != null)
        {
            CircuitLayout.ValidateBlockId(LightBlockId, nameof(LightBlockId));
        }

        if (CylinderHeight < 4)
        {
            throw new ArgumentOutOfRangeException(nameof(CylinderHeight), CylinderHeight, "Cylinder height must be at least 4.");
        }

        if (TimerDuration <= TimeSpan.Zero || TimerDuration > TimeSpan.FromSeconds(256))
        {
            throw new ArgumentOutOfRangeException(nameof(TimerDuration), TimerDuration, "TimerDuration must be greater than 0 and at most 256 seconds.");
        }

        if (AllayCount < 0 || AllayCount > MaxAllaysPerBlock)
        {
            throw new ArgumentOutOfRangeException(
                nameof(AllayCount),
                AllayCount,
                $"AllayCount must be between 0 and {MaxAllaysPerBlock} to prevent entity cramming inside one block.");
        }
    }

    private static ItemStack CreateSplashPotion(string potionId) =>
        new(
            Minecraft.Items.SplashPotion,
            count: 1,
            slot: 0,
            customData: new NbtCompound("tag")
            {
                new NbtString("Potion", potionId)
            });
}
