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
/// an observer above the top cobweb that starts a one-shot 15-second hopper clock timer to fire the dispenser,
/// and configurable Splash Potion of Oozing supply.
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
    /// Delay timer duration before the dispenser triggers once silverfish pass the sensor (default <c>15</c> seconds).
    /// Further sensor triggers are ignored until the timer cycle completes.
    /// </summary>
    public TimeSpan TimerDuration { get; set; } = TimeSpan.FromSeconds(15);

    /// <summary>
    /// Number of persistent Allays placed inside the waterlogged slab contraption above the center fence gate
    /// (optional; default <c>24</c>, valid range <c>0</c>..<c>24</c> to prevent entity cramming in one block).
    /// </summary>
    public int AllayCount { get; set; } = DefaultAllayCount;

    /// <summary>
    /// Configures <see cref="PotionMode"/> and returns this creator instance.
    /// </summary>
    public SlimeLaboratorySchematicCreator WithPotionMode(SlimeLaboratoryPotionMode potionMode)
    {
        PotionMode = potionMode;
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

    public override SchematicBuilder Create()
    {
        ValidateConfiguration();

        int topLayerY = CylinderHeight + 1;
        int chamberBottomY = topLayerY + 1;
        int observerY = chamberBottomY + CobwebChamberHeight;
        int cobwebTopY = observerY - 1;
        int chamberHeight = PotionMode == SlimeLaboratoryPotionMode.PotionBrewer ? PotionBrewerHeight : DefaultChamberHeight;
        int chamberTopY = chamberBottomY + chamberHeight - 1;
        int platformY = chamberTopY + 1;
        int height = platformY + 8;

        var builder = SchematicBuilder.Create(Width, height, Length, Rotation)
            .WithOffset(0, 0, 0)
            .WithName($"Slime Laboratory with {LaboratoryType.Value()}")
            .WithAuthor("Dirk Helbig")
            .WithDescription("A slime laboratory schematic to produce slimes");

        PlaceBaseAndCylinder(builder, topLayerY);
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
        builder.SetBlock(CenterX, 0, CenterZ, Minecraft.Blocks.Hopper.FacingDown());

        return builder;
    }

    private static void PlaceUpperQuartzPlatform(SchematicBuilder builder, int platformY)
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

        builder.Fill(wallMinX, platformY, wallMinZ, wallMaxX, wallTopY, wallMinZ, Minecraft.Blocks.QuartzBlock);
        builder.Fill(wallMinX, platformY, wallMaxZ, wallMaxX, wallTopY, wallMaxZ, Minecraft.Blocks.QuartzBlock);
        builder.Fill(wallMinX, platformY, wallMinZ, wallMinX, wallTopY, wallMaxZ, Minecraft.Blocks.QuartzBlock);
        builder.Fill(wallMaxX, platformY, wallMinZ, wallMaxX, wallTopY, wallMaxZ, Minecraft.Blocks.QuartzBlock);

        int waterY = platformY + 1;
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

        // Waterlogged bottom and top slabs keep Allay eyes fully submerged at all Y positions (drowning damage -> Infested spawns)
        // while surrounding top slabs (at podY) and open fence gates (at podRoofY) contain water and 0.6-tall Allays inside the
        // 0.5-block side gaps, allowing 0.3-tall silverfish to exit into the water pool.
        builder.SetBlock(
            CenterX,
            podY,
            CenterZ,
            Minecraft.Blocks.QuartzSlab.WithSlabType(SlabType.Bottom).WithWaterlogged(true));

        BlockState topQuartzSlab = Minecraft.Blocks.QuartzSlab.WithSlabType(SlabType.Top);
        BlockState openFenceGate = Minecraft.Blocks.OakFenceGate.WithFacing("north").WithOpen(true);
        foreach (var (dx, dz) in ChamberWallOffsets)
        {
            builder.SetBlock(CenterX + dx, podY, CenterZ + dz, topQuartzSlab);
            builder.SetBlock(CenterX + dx, podRoofY, CenterZ + dz, openFenceGate);
        }

        builder.SetBlock(CenterX, podRoofY, CenterZ, topQuartzSlab.WithWaterlogged(true));

        for (int i = 0; i < AllayCount; i++)
        {
            builder.AddEntity(
                new Entity(Minecraft.Entities.Allay, CenterX + 0.5, podY + 0.5, CenterZ + 0.5)
                    .WithPersistenceRequired());
        }
    }

    private void PlaceBaseAndCylinder(SchematicBuilder builder, int topLayerY)
    {
        builder.SetCircle(CenterX, 0, CenterZ, BaseWidth + Radius, Minecraft.Blocks.QuartzBlock);

        var gradient = new BlockGradient(
            [Minecraft.Blocks.LimeStainedGlass, Minecraft.Blocks.GreenStainedGlass],
            GradientTransition.Fuzzy,
            [35],
            true,
            42);

        builder.SetCylinder(CenterX, 1, CenterZ, Radius, CylinderHeight, gradient, filled: false);
        builder.SetCylinderWater(CenterX, 1, CenterZ, Radius);
        builder.SetCylinderBase(CenterX, 1, CenterZ, Radius, 2, 2, Minecraft.Blocks.DeepslateBricks);
        builder.SetCylinderTop(CenterX, 1 + CylinderHeight - 2, CenterZ, Radius, 2, 2, Minecraft.Blocks.DeepslateBricks);

        if (LaboratoryType == SlimeLaboratoryType.Magma)
        {
            builder.SetCircle(CenterX, 0, CenterZ, Radius, Minecraft.Blocks.MagmaBlock);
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
                ItemStack[] potions = CreateSplashPotionOfOozing().ToItemStacks(DispenserSlotCount, count: 1);
                builder.SetContainer(Minecraft.Blocks.Dispenser, Minecraft.BlockEntities.Dispenser, CenterX, chamberBottomY, dispenserZ, potions);
                break;

            case SlimeLaboratoryPotionMode.PotionBrewer:
                var potionBrewer = new PotionBrewerSchematicCreator
                {
                    Facing = Direction.East,
                    Recipe = "oozing",
                    PotionItemId = Minecraft.Items.SplashPotion
                };
                builder.Create(potionBrewer, PotionBrewerStartX, chamberBottomY, dispenserZ);

                BlockState eastHopper = Minecraft.Blocks.Hopper.WithProperty("enabled", "true").FacingEast();
                for (int x = PotionBrewerOutputHopperX + 1; x < CenterX; x++)
                {
                    builder.SetBlock(x, chamberBottomY, dispenserZ, eastHopper);
                    builder.SetContainer(Minecraft.Blocks.Hopper, Minecraft.BlockEntities.Hopper, x, chamberBottomY, dispenserZ);
                }
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(PotionMode), PotionMode, null);
        }
    }

    /// <summary>
    /// Places a tripwire + north-facing observer at the minimal height above the cobwebs, two RS-NOR latches,
    /// and a one-shot Etho hopper clock on the upper quartz deck so passing silverfish start a single timer cycle
    /// that fires the dispenser upon completion and ignores further triggers until finished.
    /// </summary>
    private void PlaceSilverfishTimerCircuit(SchematicBuilder builder, int y, int observerY)
    {
        int timerItemCount = GetTimerItemCount();

        // Ensure solid quartz support beneath the hopper clock, latches, and interlock bridges at y = chamberBottomY
        builder.Fill(4, y - 1, 13, 17, y - 1, 18, Minecraft.Blocks.QuartzBlock);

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

        // Signal bridge underneath the observer block (9, observerY, 11) -> (9..14, 20, 11) -> 3-tick pulse stretcher (15, 20, 11) -> (16, 20, 11) -> (17, 19, 11) -> Latch1 SET (17, y, 10)
        BlockState topSlab = Minecraft.Blocks.QuartzSlab.WithSlabType("top");
        for (int x = CenterX; x <= 14; x++)
        {
            builder.SetBlock(x, y + 1, CenterZ + 2, topSlab);
            builder.SetBlock(x, y + 2, CenterZ + 2, CircuitLayout.CreateAxisWire(Direction.East, alignedWithForwardAxis: true));
        }

        builder.SetBlock(15, y + 1, CenterZ + 2, Minecraft.Blocks.QuartzBlock);
        CircuitLayout.SetRepeater(builder, new BlockPosition(15, y + 2, CenterZ + 2), Direction.East, delay: 3);
        builder.SetBlock(16, y + 1, CenterZ + 2, Minecraft.Blocks.QuartzBlock);
        builder.SetBlock(16, y + 2, CenterZ + 2, CircuitLayout.CreateAxisWire(Direction.East, alignedWithForwardAxis: true));
        builder.SetBlock(17, y, CenterZ + 2, Minecraft.Blocks.QuartzBlock);
        builder.SetBlock(17, y + 1, CenterZ + 2, CircuitLayout.CreateWire(Direction.East, north: true, east: false, south: false, west: true));

        // Latch1 (X = 14..17, Z = 9..10): ignores re-triggers while running and unlocks Hopper A when set
        PlaceRsNorLatch(
            builder,
            startX: 14,
            y: y,
            startZ: 9,
            litTorchOnMaxZ: false,
            wireSet: CircuitLayout.CreateWire(Direction.East, north: true, east: false, south: true, west: true).WithProperty("south", "up"),
            wireReset: CircuitLayout.CreateWire(Direction.East, north: true, east: true, south: true, west: true, power: 14));
        builder.SetBlock(14, y, 11, CircuitLayout.CreateAxisWire(Direction.East, alignedWithForwardAxis: false, power: 13));
        builder.SetBlock(14, y, 12, CircuitLayout.CreateAxisWire(Direction.East, alignedWithForwardAxis: false, power: 12));

        // 15-second one-shot hopper clock (X = 10..17, Z = 13..18): Hopper A at x = 14 holds timerItemCount items, Hopper B at x = 13.
        // Subtract-mode comparators at (11, y, 15) and (16, y, 15) guarantee Piston B extends iff (Comp B && !Comp A) and Piston A extends iff (Comp A && !Comp B),
        // so the clock toggles cleanly even for 1..22 items (signal strength 1) without stalling on extended piston heads.
        builder.SetBlock(11, y, 13, Minecraft.Blocks.QuartzBlock);
        CircuitLayout.SetComparator(builder, new BlockPosition(12, y, 13), Direction.West);
        CircuitLayout.SetHopper(builder, new BlockPosition(13, y, 13), Direction.East, enabled: false);
        CircuitLayout.SetHopper(
            builder,
            new BlockPosition(14, y, 13),
            Direction.West,
            enabled: false,
            CircuitLayout.CreateItemStacks(Minecraft.Items.Cobblestone, timerItemCount, maxSlots: 5));
        CircuitLayout.SetComparator(builder, new BlockPosition(15, y, 13), Direction.East, powered: true);
        builder.SetBlock(16, y, 13, Minecraft.Blocks.QuartzBlock);
        builder.SetBlock(17, y, 13, CircuitLayout.CreateWire(Direction.East, north: false, east: false, south: true, west: true));

        builder.SetBlock(10, y, 13, CircuitLayout.CreateWire(Direction.East, north: false, east: true, south: true, west: true));
        CircuitLayout.SetRepeater(builder, new BlockPosition(10, y, 14), Direction.South, delay: 3);
        builder.SetPiston(12, y, 14, Direction.East, sticky: false);
        builder.SetBlock(13, y, 14, Minecraft.Blocks.RedstoneBlock);
        builder.SetPiston(15, y, 14, Direction.West, sticky: false);
        CircuitLayout.SetRepeater(builder, new BlockPosition(17, y, 14), Direction.South, powered: true);

        builder.SetBlock(10, y, 15, Minecraft.Blocks.QuartzBlock);
        CircuitLayout.SetComparator(builder, new BlockPosition(11, y, 15), Direction.East, subtractMode: true);
        builder.SetBlock(12, y, 15, Minecraft.Blocks.QuartzBlock);
        CircuitLayout.SetRepeater(builder, new BlockPosition(14, y, 15), Direction.South);
        builder.SetBlock(15, y, 15, Minecraft.Blocks.QuartzBlock);
        CircuitLayout.SetComparator(builder, new BlockPosition(16, y, 15), Direction.West, subtractMode: true, powered: true);
        builder.SetBlock(17, y, 15, Minecraft.Blocks.QuartzBlock);

        // Comp A interlock -> side of Piston B subtract comparator (11, y, 16) via Y = 19..20 bridge
        builder.SetBlock(17, y + 1, 15, CircuitLayout.CreateWire(Direction.East, north: false, east: false, south: false, west: true));
        builder.SetBlock(16, y + 1, 15, Minecraft.Blocks.QuartzBlock);
        builder.SetBlock(16, y + 2, 15, CircuitLayout.CreateAxisWire(Direction.East, alignedWithForwardAxis: true));
        for (int x = 14; x <= 15; x++)
        {
            builder.SetBlock(x, y + 1, 15, topSlab);
            builder.SetBlock(x, y + 2, 15, CircuitLayout.CreateAxisWire(Direction.East, alignedWithForwardAxis: true));
        }
        builder.SetBlock(13, y + 1, 15, Minecraft.Blocks.QuartzBlock);
        builder.SetBlock(13, y + 2, 15, CircuitLayout.CreateWire(Direction.East, north: false, east: true, south: true, west: false));
        builder.SetBlock(13, y, 16, Minecraft.Blocks.QuartzBlock);
        builder.SetBlock(13, y + 1, 16, CircuitLayout.CreateWire(Direction.East, north: true, east: false, south: false, west: true));
        builder.SetBlock(12, y, 16, Minecraft.Blocks.QuartzBlock);
        CircuitLayout.SetRepeater(builder, new BlockPosition(12, y + 1, 16), Direction.West, powered: true);
        builder.SetBlock(11, y + 1, 16, Minecraft.Blocks.QuartzBlock);
        builder.SetBlock(11, y, 16, CircuitLayout.CreateWire(Direction.East, north: true, east: false, south: false, west: false, power: 15));

        // Comp B interlock -> side of Piston A subtract comparator (16, y, 16) via Z = 18 bridge
        builder.SetBlock(10, y + 1, 15, CircuitLayout.CreateWire(Direction.East, north: false, east: false, south: true, west: false));
        builder.SetBlock(10, y + 1, 16, Minecraft.Blocks.QuartzBlock);
        builder.SetBlock(10, y + 2, 16, CircuitLayout.CreateAxisWire(Direction.East, alignedWithForwardAxis: false));
        builder.SetBlock(10, y + 1, 17, topSlab);
        builder.SetBlock(10, y + 2, 17, CircuitLayout.CreateAxisWire(Direction.East, alignedWithForwardAxis: false));
        builder.SetBlock(10, y + 1, 18, Minecraft.Blocks.QuartzBlock);
        builder.SetBlock(10, y + 2, 18, CircuitLayout.CreateWire(Direction.East, north: true, east: true, south: false, west: false));
        builder.SetBlock(11, y, 18, Minecraft.Blocks.QuartzBlock);
        builder.SetBlock(11, y + 1, 18, CircuitLayout.CreateAxisWire(Direction.East, alignedWithForwardAxis: true));
        for (int x = 12; x <= 15; x++)
        {
            builder.SetBlock(x, y, 18, topSlab);
            builder.SetBlock(x, y + 1, 18, CircuitLayout.CreateAxisWire(Direction.East, alignedWithForwardAxis: true));
        }
        builder.SetBlock(16, y, 18, Minecraft.Blocks.QuartzBlock);
        builder.SetBlock(16, y + 1, 18, CircuitLayout.CreateWire(Direction.East, north: true, east: false, south: false, west: true));
        builder.SetBlock(16, y, 17, topSlab);
        CircuitLayout.SetRepeater(builder, new BlockPosition(16, y + 1, 17), Direction.North);
        builder.SetBlock(16, y + 1, 16, Minecraft.Blocks.QuartzBlock);
        builder.SetBlock(16, y, 16, CircuitLayout.CreateWire(Direction.East, north: true, east: false, south: false, west: false));

        // Latch2 (X = 6..9, Z = 16..17): records arrival of redstone block at x = 14 during the return half-cycle
        builder.SetBlock(14, y, 16, CircuitLayout.CreateWire(Direction.East, north: true, east: false, south: true, west: false));
        builder.SetBlock(14, y, 17, CircuitLayout.CreateWire(Direction.East, north: true, east: false, south: false, west: true));
        builder.SetBlock(13, y, 17, CircuitLayout.CreateAxisWire(Direction.East, alignedWithForwardAxis: true));
        builder.SetBlock(12, y, 17, CircuitLayout.CreateWire(Direction.East, north: false, east: true, south: false, west: false).WithProperty("west", "up"));
        builder.SetBlock(11, y, 17, Minecraft.Blocks.QuartzBlock);
        builder.SetBlock(11, y + 1, 17, CircuitLayout.CreateAxisWire(Direction.East, alignedWithForwardAxis: true));
        builder.SetBlock(10, y, 17, CircuitLayout.CreateWire(Direction.East, north: false, east: false, south: false, west: true).WithProperty("east", "up"));
        PlaceRsNorLatch(
            builder,
            startX: 6,
            y: y,
            startZ: 16,
            litTorchOnMaxZ: false,
            wireSet: CircuitLayout.CreateWire(Direction.East, north: true, east: true, south: false, west: true),
            wireReset: CircuitLayout.CreateWire(Direction.East, north: false, east: true, south: true, west: true, power: 15));
        builder.SetBlock(6, y, 15, CircuitLayout.CreateWire(Direction.East, north: false, east: true, south: true, west: false, power: 14));
        builder.SetBlock(7, y, 15, CircuitLayout.CreateAxisWire(Direction.East, alignedWithForwardAxis: true, power: 13));
        builder.SetBlock(8, y, 15, CircuitLayout.CreateWire(Direction.East, north: true, east: false, south: false, west: true, power: 12));
        CircuitLayout.SetRepeater(builder, new BlockPosition(8, y, 14), Direction.North, powered: true);

        // Finish NOR gate (8, y, 13) + west torch (7, y, 13) -> pulses when Comparator B drops after second half-cycle
        CircuitLayout.SetRepeater(builder, new BlockPosition(9, y, 13), Direction.West);
        builder.SetBlock(8, y, 13, Minecraft.Blocks.QuartzBlock);
        builder.SetBlock(7, y, 13, Minecraft.Blocks.RedstoneWallTorch.WithFacing(Direction.West).WithLit(false));

        // Finish branch 1: triggers dispenser (9, y, 10) and resets Latch1 via diode repeaters (10, y, 12) and (13, y, 10)
        builder.SetBlock(7, y, 12, CircuitLayout.CreateWire(Direction.East, north: false, east: true, south: true, west: false));
        builder.SetBlock(8, y, 12, CircuitLayout.CreateAxisWire(Direction.East, alignedWithForwardAxis: true));
        builder.SetBlock(9, y, 12, CircuitLayout.CreateWire(Direction.East, north: true, east: true, south: false, west: true));
        CircuitLayout.SetRepeater(builder, new BlockPosition(9, y, 11), Direction.North);
        CircuitLayout.SetRepeater(builder, new BlockPosition(10, y, 12), Direction.East);
        builder.SetBlock(11, y, 12, Minecraft.Blocks.QuartzBlock);
        builder.SetBlock(11, y, 11, CircuitLayout.CreateAxisWire(Direction.East, alignedWithForwardAxis: false));
        builder.SetBlock(11, y, 10, CircuitLayout.CreateWire(Direction.East, north: false, east: true, south: true, west: false));
        builder.SetBlock(12, y, 10, CircuitLayout.CreateAxisWire(Direction.East, alignedWithForwardAxis: true));
        CircuitLayout.SetRepeater(builder, new BlockPosition(13, y, 10), Direction.East);

        // Finish branch 2: resets Latch2 via diode repeater (5, y, 17)
        builder.SetBlock(6, y, 13, CircuitLayout.CreateWire(Direction.East, north: false, east: true, south: false, west: true));
        builder.SetBlock(5, y, 13, CircuitLayout.CreateAxisWire(Direction.East, alignedWithForwardAxis: true));
        builder.SetBlock(4, y, 13, CircuitLayout.CreateWire(Direction.East, north: false, east: true, south: true, west: false));
        for (int z = 14; z <= 16; z++)
        {
            builder.SetBlock(4, y, z, CircuitLayout.CreateAxisWire(Direction.East, alignedWithForwardAxis: false));
        }
        builder.SetBlock(4, y, 17, CircuitLayout.CreateWire(Direction.East, north: true, east: true, south: false, west: false));
        CircuitLayout.SetRepeater(builder, new BlockPosition(5, y, 17), Direction.East);
    }

    private static void PlaceRsNorLatch(
        SchematicBuilder builder,
        int startX,
        int y,
        int startZ,
        bool litTorchOnMaxZ,
        BlockState wireSet,
        BlockState wireReset)
    {
        int idleRowZ = litTorchOnMaxZ ? startZ + 1 : startZ;
        int activeRowZ = litTorchOnMaxZ ? startZ : startZ + 1;

        bool linkNorth = litTorchOnMaxZ;
        bool linkSouth = !litTorchOnMaxZ;

        builder.SetBlock(startX, y, idleRowZ, CircuitLayout.CreateWire(Direction.East, north: linkNorth, east: true, south: linkSouth, west: false, power: 15));
        builder.SetBlock(startX + 1, y, idleRowZ, Minecraft.Blocks.RedstoneWallTorch.WithFacing(Direction.West).WithLit(true));
        builder.SetBlock(startX + 2, y, idleRowZ, Minecraft.Blocks.QuartzBlock);
        builder.SetBlock(startX + 3, y, idleRowZ, CircuitLayout.CreateWire(Direction.East, north: linkNorth, east: false, south: linkSouth, west: true));

        builder.SetBlock(startX, y, activeRowZ, wireReset);
        builder.SetBlock(startX + 1, y, activeRowZ, Minecraft.Blocks.QuartzBlock);
        builder.SetBlock(startX + 2, y, activeRowZ, Minecraft.Blocks.RedstoneWallTorch.WithFacing(Direction.East).WithLit(false));
        builder.SetBlock(startX + 3, y, activeRowZ, wireSet);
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

    private static ItemStack CreateSplashPotionOfOozing() =>
        new(
            Minecraft.Items.SplashPotion,
            count: 1,
            slot: 0,
            customData: new NbtCompound("tag")
            {
                new NbtString("Potion", "minecraft:oozing")
            });
}
