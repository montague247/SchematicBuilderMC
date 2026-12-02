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
    private const int WestMargin = 3; // Clears the 15-second Infestation potion hopper clock on the west side of the upper deck
    private const int Width = (BaseWidth + Radius) * 2 + 1 + WestMargin;
    private const int Length = (BaseWidth + Radius) * 2 + 1;
    private const int CenterX = WestMargin + BaseWidth + Radius;
    private const int CenterZ = BaseWidth + Radius;
    private const int DispenserSlotCount = 9;
    private const int UpperPlatformHalfSize = 3; // 7x7 square around (CenterX, CenterZ)
    private const int CobwebChamberHeight = 3;
    private const int DefaultChamberHeight = CobwebChamberHeight + 1; // Clears minimal observer/tripwire layer beneath the watered platform
    private const int AutoCrafterBasementHeight = 2;
    private const int PotionBrewerHeight = 7;
    private const int PotionBrewerStartX = CenterX - 8;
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
    /// Delay timer duration before the lower dispenser triggers once silverfish pass the sensor (default <c>45</c> seconds).
    /// Further sensor triggers are ignored until the timer cycle completes.
    /// </summary>
    public TimeSpan TimerDuration { get; set; } = TimeSpan.FromSeconds(45);

    /// <summary>
    /// Delay after starting Allay water damage before firing the Splash Potion of Infestation dispenser (default <c>15</c> seconds).
    /// </summary>
    public TimeSpan InfestationDelay { get; set; } = TimeSpan.FromSeconds(15);

    /// <summary>
    /// Duration of the Infestation status effect (default <c>3</c> minutes); the water-retraction clock runs for
    /// <see cref="InfestationEffectDuration"/> + <see cref="InfestationDelay"/> before retracting the water.
    /// </summary>
    public TimeSpan InfestationEffectDuration { get; set; } = TimeSpan.FromMinutes(3);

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
    /// Configures <see cref="InfestationDelay"/> and returns this creator instance.
    /// </summary>
    public SlimeLaboratorySchematicCreator WithInfestationDelay(TimeSpan infestationDelay)
    {
        InfestationDelay = infestationDelay;
        return this;
    }

    /// <summary>
    /// Configures <see cref="InfestationEffectDuration"/> and returns this creator instance.
    /// </summary>
    public SlimeLaboratorySchematicCreator WithInfestationEffectDuration(TimeSpan infestationEffectDuration)
    {
        InfestationEffectDuration = infestationEffectDuration;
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

        builder.SetBlock(CenterX, waterY, CenterZ, Minecraft.Blocks.OakFenceGate.WithFacing("north").WithOpen(true));

        var waterSource = Minecraft.Blocks.Water.WithLevel(0);
        (int X, int Z)[] waterCorners = [(minX, minZ), (maxX, minZ), (minX, maxZ), (maxX, maxZ)];
        foreach (var (cornerX, cornerZ) in waterCorners)
        {
            builder.SetBlock(cornerX, waterY, cornerZ, waterSource);
        }

        if (LightBlockId != null)
        {
            (int X, int Z)[] outerCorners = [(wallMinX, wallMinZ), (wallMaxX, wallMinZ), (wallMinX, wallMaxZ), (wallMaxX, wallMaxZ)];
            foreach (var (cornerX, cornerZ) in outerCorners)
            {
                builder.SetBlock(cornerX, platformY, cornerZ, LightBlockId);
            }
        }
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

        // Water bucket dispenser (west, facing east)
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

        // Dual-clock controller at west end of upper chamber: button triggers water immediately,
        // fires Splash Potion of Infestation after InfestationDelay (15s), and retracts water after InfestationEffectDuration + InfestationDelay (3m15s).
        PlaceAllayActivationWireline(builder, podY, podRoofY, podCeilingY);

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

    private void PlaceAllayActivationWireline(SchematicBuilder builder, int podY, int podRoofY, int podCeilingY)
    {
        BlockState topQuartzSlab = Minecraft.Blocks.QuartzSlab.WithSlabType(SlabType.Top);

        int potionClockItems = CalculateDurationItemCount(InfestationDelay, gameTicksPerItem: 8);
        int potionClockSignal = CalculateContainerComparatorSignal(potionClockItems);
        TimeSpan damageDuration = InfestationEffectDuration + InfestationDelay;
        int damageClockItems = CalculateDurationItemCount(damageDuration, gameTicksPerItem: 16);
        int damageClockSignal = CalculateContainerComparatorSignal(damageClockItems);

        // Support shelves outside CenterX - 4 wall (y = podY) and elevated interior supports at y = podRoofY (so no podY footholds let silverfish jump the wall)
        builder.Fill(CenterX - 11, podY, CenterZ + 2, CenterX - 8, podY, CenterZ + 2, Minecraft.Blocks.QuartzBlock);
        builder.Fill(CenterX - 12, podY, CenterZ - 2, CenterX - 12, podY, CenterZ + 1, Minecraft.Blocks.QuartzBlock);
        builder.Fill(CenterX - 11, podY, CenterZ - 2, CenterX - 9, podY, CenterZ - 2, Minecraft.Blocks.QuartzBlock);
        builder.SetBlock(CenterX - 9, podY, CenterZ - 1, Minecraft.Blocks.QuartzBlock);
        builder.Fill(CenterX - 9, podY, CenterZ - 7, CenterX - 9, podY, CenterZ - 3, Minecraft.Blocks.QuartzBlock);
        builder.Fill(CenterX - 8, podY, CenterZ - 7, CenterX - 7, podY, CenterZ - 7, Minecraft.Blocks.QuartzBlock);
        builder.SetBlock(CenterX - 5, podY, CenterZ + 2, Minecraft.Blocks.QuartzBlock);
        builder.Fill(CenterX - 10, podY, CenterZ, CenterX - 5, podY, CenterZ, Minecraft.Blocks.QuartzBlock);
        builder.Fill(CenterX - 6, podY, CenterZ - 6, CenterX - 6, podY, CenterZ - 3, Minecraft.Blocks.QuartzBlock);

        // Activation button + subtract-comparator lockout (blocks button signal whenever either clock's normal-piston hopper is non-empty)
        CircuitLayout.SetButton(builder, new BlockPosition(CenterX - 10, podRoofY, CenterZ), BlockFace.Floor, Direction.South);
        SetComparatorWithOutput(builder, new BlockPosition(CenterX - 9, podRoofY, CenterZ), Direction.East, outputSignal: 0, subtractMode: true);
        CircuitLayout.SetRepeater(builder, new BlockPosition(CenterX - 9, podRoofY, CenterZ - 1), Direction.South, delay: 1);
        builder.SetBlock(CenterX - 9, podRoofY, CenterZ - 2, Minecraft.Blocks.QuartzBlock);

        // Sensor line from potion clock's normal-piston hopper (CenterX - 12, CenterZ + 2) -> (CenterX - 9, CenterZ - 2)
        CircuitLayout.SetRepeater(builder, new BlockPosition(CenterX - 12, podRoofY, CenterZ + 1), Direction.North, delay: 1);
        builder.SetBlock(CenterX - 12, podRoofY, CenterZ, CircuitLayout.CreateAxisWire(Direction.East, alignedWithForwardAxis: false));
        builder.SetBlock(CenterX - 12, podRoofY, CenterZ - 1, CircuitLayout.CreateAxisWire(Direction.East, alignedWithForwardAxis: false));
        builder.SetBlock(CenterX - 12, podRoofY, CenterZ - 2, CircuitLayout.CreateWire(Direction.East, north: false, east: true, south: true, west: false));
        builder.SetBlock(CenterX - 11, podRoofY, CenterZ - 2, CircuitLayout.CreateAxisWire(Direction.East, alignedWithForwardAxis: true));
        CircuitLayout.SetRepeater(builder, new BlockPosition(CenterX - 10, podRoofY, CenterZ - 2), Direction.East, delay: 1);

        // Sensor line from water-retraction clock's normal-piston hopper (CenterX - 6, CenterZ - 7) -> (CenterX - 9, CenterZ - 2)
        CircuitLayout.SetRepeater(builder, new BlockPosition(CenterX - 7, podRoofY, CenterZ - 7), Direction.West, delay: 1);
        builder.SetBlock(CenterX - 8, podRoofY, CenterZ - 7, CircuitLayout.CreateAxisWire(Direction.East, alignedWithForwardAxis: true));
        builder.SetBlock(CenterX - 9, podRoofY, CenterZ - 7, CircuitLayout.CreateWire(Direction.East, north: false, east: true, south: true, west: false));
        for (int z = CenterZ - 6; z <= CenterZ - 4; z++)
        {
            builder.SetBlock(CenterX - 9, podRoofY, z, CircuitLayout.CreateAxisWire(Direction.East, alignedWithForwardAxis: false));
        }

        CircuitLayout.SetRepeater(builder, new BlockPosition(CenterX - 9, podRoofY, CenterZ - 3), Direction.South, delay: 1);

        builder.SetBlock(
            CenterX - 8,
            podRoofY,
            CenterZ,
            CircuitLayout.CreateWire(Direction.East, north: true, east: true, south: true, west: true)
                .WithProperty("north", "up")
                .WithProperty("south", "up"));
        CircuitLayout.SetRepeater(builder, new BlockPosition(CenterX - 7, podRoofY, CenterZ), Direction.East, delay: 1);
        builder.SetBlock(CenterX - 6, podRoofY, CenterZ, CircuitLayout.CreateWire(Direction.East, north: true, east: true, south: false, west: true));
        CircuitLayout.SetRepeater(builder, new BlockPosition(CenterX - 5, podRoofY, CenterZ), Direction.East, delay: 1);

        builder.SetBlock(CenterX - 4, podCeilingY, CenterZ, CircuitLayout.CreateAxisWire(Direction.East, alignedWithForwardAxis: true));
        builder.SetBlock(CenterX - 3, podRoofY, CenterZ, topQuartzSlab);
        builder.SetBlock(CenterX - 3, podCeilingY, CenterZ, CircuitLayout.CreateAxisWire(Direction.East, alignedWithForwardAxis: true));
        builder.SetBlock(CenterX - 2, podRoofY, CenterZ, Minecraft.Blocks.QuartzBlock);
        CircuitLayout.SetRepeater(builder, new BlockPosition(CenterX - 2, podCeilingY, CenterZ), Direction.East, delay: 1);
        builder.SetBlock(CenterX - 1, podCeilingY, CenterZ, Minecraft.Blocks.QuartzBlock);

        // 15-second Infestation potion clock (CenterX - 12 .. CenterX - 6, CenterZ + 2) + raised interior branch (CenterX - 4 .. CenterX - 1, podCeilingY)
        builder.SetBlock(CenterX - 8, podRoofY, CenterZ + 1, Minecraft.Blocks.QuartzBlock);
        builder.SetBlock(CenterX - 8, podCeilingY, CenterZ + 1, CircuitLayout.CreateAxisWire(Direction.East, alignedWithForwardAxis: false));
        PlaceSingleShotHopperClock(
            builder,
            new BlockPosition(CenterX - 12, podRoofY, CenterZ + 2),
            Direction.East,
            potionClockItems,
            potionClockSignal,
            Minecraft.Items.QuartzBlock);
        builder.SetBlock(CenterX - 6, podRoofY, CenterZ + 2, Minecraft.Blocks.RedstoneWallTorch.WithFacing(Direction.East).WithLit(false));
        CircuitLayout.SetRepeater(builder, new BlockPosition(CenterX - 5, podRoofY, CenterZ + 2), Direction.East, delay: 1);

        builder.SetBlock(CenterX - 4, podCeilingY, CenterZ + 2, CircuitLayout.CreateAxisWire(Direction.East, alignedWithForwardAxis: true));
        builder.SetBlock(CenterX - 3, podRoofY, CenterZ + 2, topQuartzSlab);
        builder.SetBlock(CenterX - 3, podCeilingY, CenterZ + 2, CircuitLayout.CreateAxisWire(Direction.East, alignedWithForwardAxis: true));
        builder.SetBlock(CenterX - 2, podRoofY, CenterZ + 2, topQuartzSlab);
        builder.SetBlock(CenterX - 2, podCeilingY, CenterZ + 2, CircuitLayout.CreateWire(Direction.East, north: true, east: false, south: false, west: true));
        builder.SetBlock(CenterX - 2, podRoofY, CenterZ + 1, topQuartzSlab);
        builder.SetBlock(CenterX - 2, podCeilingY, CenterZ + 1, CircuitLayout.CreateWire(Direction.East, north: false, east: true, south: true, west: false));
        builder.SetBlock(CenterX - 1, podRoofY, CenterZ + 1, Minecraft.Blocks.QuartzBlock);
        CircuitLayout.SetRepeater(builder, new BlockPosition(CenterX - 1, podCeilingY, CenterZ + 1), Direction.East, delay: 1);

        // Water-retraction clock (CenterX - 6, CenterZ - 7 .. CenterZ - 1):
        // runs for InfestationEffectDuration + InfestationDelay (180s + 15s = 195s -> 244 items) and retracts water via torch (CenterX - 6, podRoofY, CenterZ - 1)
        for (int z = CenterZ - 3; z <= CenterZ - 1; z++)
        {
            builder.SetBlock(CenterX - 8, podRoofY, z, Minecraft.Blocks.QuartzBlock);
            builder.SetBlock(
                CenterX - 8,
                podCeilingY,
                z,
                z == CenterZ - 3
                    ? CircuitLayout.CreateWire(Direction.East, north: false, east: true, south: true, west: false)
                    : CircuitLayout.CreateAxisWire(Direction.East, alignedWithForwardAxis: false));
        }

        builder.SetBlock(CenterX - 7, podRoofY, CenterZ - 3, Minecraft.Blocks.QuartzBlock);
        builder.SetBlock(CenterX - 7, podCeilingY, CenterZ - 3, CircuitLayout.CreateAxisWire(Direction.East, alignedWithForwardAxis: true));
        PlaceSingleShotHopperClock(
            builder,
            new BlockPosition(CenterX - 6, podRoofY, CenterZ - 7),
            Direction.South,
            damageClockItems,
            damageClockSignal,
            Minecraft.Items.QuartzBlock);
        builder.SetBlock(CenterX - 6, podRoofY, CenterZ - 1, Minecraft.Blocks.RedstoneWallTorch.WithFacing(Direction.South).WithLit(false));
    }

    private static void PlaceAutoCrafterBasement(SchematicBuilder builder)
    {
        builder.SetCircle(CenterX, 0, CenterZ, BaseWidth + Radius, Minecraft.Blocks.QuartzBlock);

        // Main crafter directly below the collecting hopper (CenterX, baseY = 2, CenterZ):
        // all 9 slots enabled so 9 slime balls compact into 1 slime block and eject west into the output barrel
        // (an unlocked hopper directly below a crafter would pull ingredients out before all 9 slots fill).
        SetConfiguredCrafter(builder, CenterX, 1, CenterZ, "west_up", Array.Empty<int>());
        builder.SetBlock(CenterX - 1, 1, CenterZ, Minecraft.Blocks.Barrel.WithFacing(Direction.Up).WithOpen(false));
        builder.SetContainer(Minecraft.Blocks.Barrel, Minecraft.BlockEntities.Barrel, CenterX - 1, 1, CenterZ);

        // Subtract comparator (output = 9 - 8 = 1 only when all 9 slots hold >= 1 slime ball)
        SetComparatorWithOutput(builder, new BlockPosition(CenterX + 1, 1, CenterZ), Direction.East, outputSignal: 0, subtractMode: true);
        SetComparatorWithOutput(builder, new BlockPosition(CenterX + 1, 1, CenterZ + 1), Direction.North, outputSignal: 8, subtractMode: false);
        SetConfiguredCrafter(builder, CenterX + 1, 1, CenterZ + 2, "north_up", ReferenceCrafterDisabledSlots);

        // Pulse-and-reset loop around the north-east side back into the main crafter
        CircuitLayout.SetRepeater(builder, new BlockPosition(CenterX + 2, 1, CenterZ), Direction.East, delay: 1);
        builder.SetBlock(CenterX + 3, 1, CenterZ, Minecraft.Blocks.QuartzBlock);
        builder.SetBlock(CenterX + 3, 1, CenterZ - 1, CircuitLayout.CreateWire(Direction.East, north: false, east: false, south: true, west: true));
        builder.SetBlock(CenterX + 2, 1, CenterZ - 1, CircuitLayout.CreateAxisWire(Direction.East, alignedWithForwardAxis: true));
        builder.SetBlock(CenterX + 1, 1, CenterZ - 1, CircuitLayout.CreateWire(Direction.East, north: true, east: true, south: true, west: false));
        builder.SetBlock(CenterX + 1, 1, CenterZ - 2, CircuitLayout.CreateWire(Direction.East, north: false, east: false, south: true, west: true));
        builder.SetBlock(CenterX, 1, CenterZ - 2, CircuitLayout.CreateWire(Direction.East, north: false, east: true, south: true, west: false));
        CircuitLayout.SetRepeater(builder, new BlockPosition(CenterX, 1, CenterZ - 1), Direction.South, delay: 1);

        // Output hopper line (y = 0) below the output barrel piping crafted slime blocks south into the front double chest
        for (int z = CenterZ; z <= 16; z++)
        {
            CircuitLayout.SetHopper(builder, new BlockPosition(CenterX - 1, 0, z), Direction.South);
        }

        builder.SetBlock(CenterX - 1, 0, 17, Minecraft.Blocks.Chest.FacingSouth().WithType("right"));
        builder.SetContainer(Minecraft.Blocks.Chest, Minecraft.BlockEntities.Chest, CenterX - 1, 0, 17);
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
        int timerItemCount = CalculateDurationItemCount(TimerDuration, gameTicksPerItem: 16);
        int compASignal = CalculateContainerComparatorSignal(timerItemCount);

        // Ensure solid quartz support beneath the hopper clock and dispenser output line at y = chamberBottomY
        builder.Fill(CenterX, y - 1, CenterZ + 2, CenterX + 7, y - 1, CenterZ + 4, Minecraft.Blocks.QuartzBlock);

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

        // Signal bridge underneath the observer output block -> top-slab wire -> sticky piston
        BlockState topSlab = Minecraft.Blocks.QuartzSlab.WithSlabType(SlabType.Top);
        int clockStickyPistonX = CenterX + 3;
        for (int x = CenterX; x <= clockStickyPistonX; x++)
        {
            builder.SetBlock(x, y + 1, CenterZ + 2, topSlab);
            builder.SetBlock(
                x,
                y + 2,
                CenterZ + 2,
                x < clockStickyPistonX
                    ? CircuitLayout.CreateAxisWire(Direction.East, alignedWithForwardAxis: true)
                    : CircuitLayout.CreateWire(Direction.East, north: false, east: false, south: true, west: true));
        }

        builder.SetBlock(clockStickyPistonX, y + 1, CenterZ + 3, topSlab);
        builder.SetBlock(clockStickyPistonX, y + 2, CenterZ + 3, CircuitLayout.CreateAxisWire(Direction.East, alignedWithForwardAxis: false));

        // Dispenser firing line from Hopper A empty torch -> Dispenser (CenterX, y, CenterZ + 1)
        builder.SetBlock(CenterX, y, CenterZ + 2, CircuitLayout.CreateAxisWire(Direction.East, alignedWithForwardAxis: false));
        builder.SetBlock(CenterX, y, CenterZ + 3, CircuitLayout.CreateAxisWire(Direction.East, alignedWithForwardAxis: false));
        builder.SetBlock(CenterX, y, CenterZ + 4, CircuitLayout.CreateWire(Direction.East, north: true, east: true, south: false, west: false));
        builder.SetBlock(CenterX + 1, y, CenterZ + 4, Minecraft.Blocks.RedstoneWallTorch.WithFacing(Direction.West).WithLit(false));

        // One-shot Etho hopper clock (CenterX + 2 .. CenterX + 7, Z = CenterZ + 4, Y = y..y+1)
        PlaceSingleShotHopperClock(
            builder,
            new BlockPosition(CenterX + 7, y, CenterZ + 4),
            Direction.West,
            timerItemCount,
            compASignal,
            Minecraft.Items.Cobblestone);
    }

    private static void PlaceSingleShotHopperClock(
        SchematicBuilder builder,
        BlockPosition emptyEndOrigin,
        Direction toHopperA,
        int itemCount,
        int compASignal,
        string itemId)
    {
        Direction toEmpty = CircuitLayout.GetOpposite(toHopperA);

        BlockPosition Pos(int index, int dy = 0) => OffsetAlong(emptyEndOrigin, toHopperA, index, dy);

        builder.SetBlock(Pos(0), Minecraft.Blocks.QuartzBlock);
        SetComparatorWithOutput(builder, Pos(1), toEmpty, outputSignal: 0);
        CircuitLayout.SetHopper(builder, Pos(2), toHopperA, enabled: true);
        CircuitLayout.SetHopper(
            builder,
            Pos(3),
            toEmpty,
            enabled: false,
            CircuitLayout.CreateItemStacks(itemId, itemCount, maxSlots: 5));
        SetComparatorWithOutput(builder, Pos(4), toHopperA, outputSignal: compASignal);
        builder.SetBlock(Pos(5), Minecraft.Blocks.QuartzBlock);

        // Sticky piston stays unextended in BUD state while idle; regular piston retracts without re-updating Hopper A's piston, keeping it single-shot.
        builder.SetBlock(Pos(0, 1), CircuitLayout.CreateWire(Direction.East, north: true, east: true, south: true, west: true));
        builder.SetPiston(Pos(1, 1), toHopperA, sticky: false);
        builder.SetBlock(Pos(3, 1), Minecraft.Blocks.RedstoneBlock);
        builder.SetPiston(Pos(4, 1), toEmpty, sticky: true);
        builder.SetBlock(Pos(5, 1), CircuitLayout.CreateWire(Direction.East, north: true, east: true, south: true, west: true, power: compASignal));
    }

    private static BlockPosition OffsetAlong(BlockPosition origin, Direction direction, int steps, int dy = 0) => direction switch
    {
        Direction.East => new BlockPosition(origin.X + steps, origin.Y + dy, origin.Z),
        Direction.West => new BlockPosition(origin.X - steps, origin.Y + dy, origin.Z),
        Direction.South => new BlockPosition(origin.X, origin.Y + dy, origin.Z + steps),
        Direction.North => new BlockPosition(origin.X, origin.Y + dy, origin.Z - steps),
        _ => throw new ArgumentOutOfRangeException(nameof(direction), direction, "Hopper clock direction must be horizontal.")
    };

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

    private static void SetComparatorWithOutput(
        SchematicBuilder builder,
        BlockPosition position,
        Direction signalDirection,
        int outputSignal,
        bool subtractMode = false)
    {
        CircuitLayout.SetComparator(builder, position, signalDirection, subtractMode: subtractMode, powered: outputSignal > 0);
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

    private static int CalculateDurationItemCount(TimeSpan duration, int gameTicksPerItem)
    {
        int ticks = CircuitLayout.ResolveGameTicks(duration, null, defaultGameTicks: 300, minGameTicks: gameTicksPerItem, stepGameTicks: gameTicksPerItem);
        return Math.Clamp((int)Math.Round((double)ticks / gameTicksPerItem), 1, 320);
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

        if (InfestationDelay <= TimeSpan.Zero || InfestationDelay > TimeSpan.FromSeconds(128))
        {
            throw new ArgumentOutOfRangeException(nameof(InfestationDelay), InfestationDelay, "InfestationDelay must be greater than 0 and at most 128 seconds.");
        }

        if (InfestationEffectDuration <= TimeSpan.Zero || InfestationEffectDuration + InfestationDelay > TimeSpan.FromSeconds(256))
        {
            throw new ArgumentOutOfRangeException(
                nameof(InfestationEffectDuration),
                InfestationEffectDuration,
                "InfestationEffectDuration must be positive and combined with InfestationDelay must be at most 256 seconds.");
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
