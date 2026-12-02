using SchematicBuilderMC.Builder;
using SchematicBuilderMC.Enums;
using SchematicBuilderMC.Extensions;
using SchematicBuilderMC.Models;
using SchematicBuilderMC.Registries;
using SchematicBuilderMC.Schematics.Redstone.Internal;

namespace SchematicBuilderMC.Schematics.Contraptions;

/// <summary>
/// Generates a compact 7x7x2 automatic 5-ingredient potion brewer contraption with a brewing stand,
/// water-bottle dispenser with waterlogged trapdoor and water-retaining side trapdoor, 5 sequential
/// ingredient droppers, comparator-gated hopper filter, fuel hopper, double-chest input, output barrel,
/// and toggle lever.
/// </summary>
public sealed class PotionBrewerSchematicCreator : SchematicCreator
{
    private const int CanonicalWidth = 7;
    private const int CanonicalHeight = 7;
    private const int CanonicalLength = 2;
    private const int DropperCount = 5;

    /// <summary>
    /// Horizontal direction the front barrel, chest, and water-bottle dispenser face
    /// (<see cref="Direction.North"/>, <see cref="Direction.South"/>, <see cref="Direction.East"/>, or <see cref="Direction.West"/>).
    /// Defaults to <see cref="Direction.West"/>.
    /// </summary>
    public Direction Facing { get; set; } = Direction.West;

    /// <summary>
    /// Block identifier used for solid structural and redstone circuit blocks (default <see cref="Minecraft.Blocks.OxidizedCutCopper"/>).
    /// </summary>
    public string CircuitBlock { get; set; } = Minecraft.Blocks.OxidizedCutCopper;

    /// <summary>
    /// Stair block identifier used for the top-half stair signal bridge (default <see cref="Minecraft.Blocks.OxidizedCutCopperStairs"/>).
    /// </summary>
    public string StairBlock { get; set; } = Minecraft.Blocks.OxidizedCutCopperStairs;

    /// <summary>
    /// Trapdoor block identifier used for the waterlogged water source adjacent to the bottle dispenser
    /// (default <see cref="Minecraft.Blocks.OxidizedCopperTrapdoor"/>).
    /// </summary>
    public string TrapdoorBlock { get; set; } = Minecraft.Blocks.OxidizedCopperTrapdoor;

    /// <summary>
    /// Whether the control lever starts in the powered state (default <c>false</c>).
    /// </summary>
    public bool Powered { get; set; } = false;

    /// <summary>
    /// Item identifier used in slots 1..4 (counts 19, 1, 1, 1) of the top ingredient filter hopper
    /// so the comparator maintains signal strength 1 (default <see cref="Minecraft.Items.Paper"/>).
    /// </summary>
    public string FilterItemId { get; set; } = Minecraft.Items.Paper;

    /// <summary>
    /// Optional initial items placed in the top input double chest (slots 0..53, counts 1..64).
    /// </summary>
    public IReadOnlyList<ItemStack>? InputItems { get; set; }

    /// <summary>
    /// Optional initial items placed in the output barrel (slots 0..26, counts 1..64).
    /// </summary>
    public IReadOnlyList<ItemStack>? OutputItems { get; set; }

    /// <summary>
    /// Optional initial fuel items (such as <see cref="Minecraft.Items.BlazePowder"/>) placed in the fuel hopper
    /// feeding the brewing stand (slots 0..4, counts 1..64).
    /// </summary>
    public IReadOnlyList<ItemStack>? FuelItems { get; set; } = Minecraft.Items.BlazePowder.ToItemStacks(2, startSlot: 3);

    /// <summary>
    /// Optional initial items (such as <see cref="Minecraft.Items.GlassBottle"/>) placed in the bottle dispenser
    /// (slots 0..8, counts 1..64).
    /// </summary>
    public IReadOnlyList<ItemStack>? BottleItems { get; set; } = Minecraft.Items.GlassBottle.ToItemStacks(9);

    /// <summary>
    /// Optional initial items placed directly inside the brewing stand (slots 0..4, counts 1..64).
    /// </summary>
    public IReadOnlyList<ItemStack>? BrewingStandItems { get; set; }

    /// <summary>
    /// Optional target potion recipe to brew, resolved via <see cref="RecipeRegistry"/> into the 5 ingredient droppers
    /// when <see cref="DropperItems"/> is not explicitly set. Accepts either a brewing recipe identifier
    /// (e.g. <see cref="Minecraft.Recipes.Ids.BrewingPotionInfestedGunpowder"/>) or a target potion identifier
    /// (e.g. <c>minecraft:infested</c> or <c>long_weakness</c>).
    /// </summary>
    public string? Recipe { get; set; } = "infested";

    /// <summary>
    /// Optional target potion container item identifier used when resolving <see cref="Recipe"/>
    /// (e.g. <see cref="Minecraft.Items.Potion"/>, <see cref="Minecraft.Items.SplashPotion"/>, or
    /// <see cref="Minecraft.Items.LingeringPotion"/>). Defaults to <see cref="Minecraft.Items.Potion"/> when
    /// <see cref="Recipe"/> is specified as a potion effect identifier.
    /// </summary>
    public string? PotionItemId { get; set; } = Minecraft.Items.SplashPotion;

    /// <summary>
    /// Optional recipe registry used to resolve <see cref="Recipe"/>. Defaults to <see cref="Registries.RecipeRegistry.Default"/>.
    /// </summary>
    public RecipeRegistry? RecipeRegistry { get; set; }

    /// <summary>
    /// When <c>true</c> (default) and <see cref="Recipe"/> is specified, places item frames displaying each
    /// resolved ingredient on top of the corresponding top hoppers.
    /// </summary>
    public bool IncludeItemFrames { get; set; } = true;

    /// <summary>
    /// Optional per-dropper inventories for the 5 ingredient droppers (at most 5 entries; each dropper accepts slots 0..8, counts 1..64).
    /// </summary>
    public IReadOnlyList<IReadOnlyList<ItemStack>?>? DropperItems { get; set; }

    /// <summary>
    /// Total schematic width along the X axis.
    /// </summary>
    public int Width => Facing is Direction.East or Direction.West ? CanonicalWidth : CanonicalLength;

    /// <summary>
    /// Total schematic height along the Y axis (7 blocks).
    /// </summary>
    public int Height => CanonicalHeight;

    /// <summary>
    /// Total schematic length along the Z axis.
    /// </summary>
    public int Length => Facing is Direction.East or Direction.West ? CanonicalLength : CanonicalWidth;

    /// <summary>
    /// Configures the brewer to brew the specified brewing recipe ID or target potion ID using <see cref="RecipeRegistry"/>
    /// and returns this creator instance.
    /// </summary>
    public PotionBrewerSchematicCreator WithRecipe(string recipeIdOrPotionId, string? potionItemId = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(recipeIdOrPotionId);
        Recipe = recipeIdOrPotionId;
        PotionItemId = potionItemId;
        DropperItems = null;
        return this;
    }

    /// <summary>
    /// Configures the brewer to brew the specified <see cref="MinecraftRecipe"/> using <see cref="RecipeRegistry"/>
    /// and returns this creator instance.
    /// </summary>
    public PotionBrewerSchematicCreator WithRecipe(MinecraftRecipe recipe, string? potionItemId = null)
    {
        ArgumentNullException.ThrowIfNull(recipe);
        return WithRecipe(recipe.Id, potionItemId);
    }

    /// <summary>
    /// Resolves and returns the ordered ingredient item identifiers configured for the ingredient droppers
    /// (from <see cref="DropperItems"/> when explicitly set, otherwise from <see cref="Recipe"/> via <see cref="RecipeRegistry"/>
    /// with the initial brewing ingredient moved to the last dropper position).
    /// </summary>
    public IReadOnlyList<string> GetResolvedIngredients()
    {
        if (DropperItems != null)
        {
            var explicitIngredients = new List<string>();
            foreach (var inventory in DropperItems)
            {
                if (inventory is { Count: > 0 })
                {
                    explicitIngredients.Add(inventory[0].Id);
                }
            }

            return explicitIngredients.AsReadOnly();
        }

        return string.IsNullOrWhiteSpace(Recipe) ? [] : ResolveRecipeIngredients();
    }

    /// <summary>
    /// Populates up to 5 ingredient droppers with full stacks of the specified ingredient item identifiers
    /// and returns this creator instance.
    /// </summary>
    public PotionBrewerSchematicCreator WithIngredients(params string[] ingredientIds)
    {
        ArgumentNullException.ThrowIfNull(ingredientIds);
        if (ingredientIds.Length > DropperCount)
        {
            throw new ArgumentOutOfRangeException(nameof(ingredientIds), ingredientIds.Length, $"At most {DropperCount} ingredient droppers are supported.");
        }

        Recipe = null;
        PotionItemId = null;
        DropperItems = BuildIngredientInventories(ingredientIds);
        return this;
    }

    /// <summary>
    /// Populates the fuel hopper with <paramref name="stackCount"/> stacks of <paramref name="itemId"/>
    /// (default <see cref="Minecraft.Items.BlazePowder"/>) with <paramref name="count"/> items per stack
    /// and returns this creator instance.
    /// </summary>
    public PotionBrewerSchematicCreator WithFuel(
        int stackCount = 5,
        int count = 64,
        string itemId = Minecraft.Items.BlazePowder)
    {
        if (stackCount is < 1 or > 5)
        {
            throw new ArgumentOutOfRangeException(nameof(stackCount), stackCount, "Fuel hopper stack count must be between 1 and 5.");
        }

        FuelItems = itemId.ToItemStacks(stackCount, count);
        return this;
    }

    /// <summary>
    /// Populates the bottle dispenser with <paramref name="stackCount"/> stacks of <paramref name="itemId"/>
    /// (default <see cref="Minecraft.Items.GlassBottle"/>) with <paramref name="count"/> items per stack
    /// and returns this creator instance.
    /// </summary>
    public PotionBrewerSchematicCreator WithBottles(
        int stackCount = 9,
        int count = 64,
        string itemId = Minecraft.Items.GlassBottle)
    {
        if (stackCount is < 1 or > 9)
        {
            throw new ArgumentOutOfRangeException(nameof(stackCount), stackCount, "Bottle dispenser stack count must be between 1 and 9.");
        }

        BottleItems = itemId.ToItemStacks(stackCount, count);
        return this;
    }

    /// <summary>
    /// Places the potion brewer into an existing <see cref="SchematicBuilder"/> starting at (startX, startY, startZ),
    /// extending its dimensions automatically if needed.
    /// </summary>
    public override SchematicBuilder Place(SchematicBuilder builder, int startX = 0, int startY = 0, int startZ = 0)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ValidateConfiguration();
        EnsurePlacementBounds(builder, startX, startY, startZ, Width, Height, Length);

        Schematic oriented = BuildCanonical().Rotate(GetFacingRotation(Facing));
        return builder.Place(oriented, startX, startY, startZ);
    }

    /// <summary>
    /// Creates a new schematic containing this potion brewer.
    /// </summary>
    public override SchematicBuilder Create()
    {
        ValidateConfiguration();

        string description = string.IsNullOrWhiteSpace(Recipe)
            ? $"An automatic 5-ingredient potion brewer facing {Facing}."
            : $"An automatic potion brewer for '{Recipe}' facing {Facing}.";

        var builder = SchematicBuilder.Create(Width, Height, Length)
            .WithRotation(Rotation)
            .WithOffset(0, 0, 0)
            .WithName("Potion Brewer")
            .WithAuthor("SchematicBuilderMC")
            .WithDescription(description);

        return Place(builder, 0, 0, 0);
    }

    private Schematic BuildCanonical()
    {
        var canonical = SchematicBuilder.Create(CanonicalWidth, CanonicalHeight, CanonicalLength);

        PlaceStructureAndControl(canonical);
        PlaceBrewingAndOutput(canonical);
        PlaceIngredientDistribution(canonical);

        return canonical.Build();
    }

    private void PlaceStructureAndControl(SchematicBuilder builder)
    {
        // Base layer (y = 0)
        builder.Fill(1, 0, 0, 6, 0, 0, CircuitBlock);
        SetHopper(builder, 1, 0, 1, Direction.West);
        builder.Fill(2, 0, 1, 4, 0, 1, CircuitBlock);
        builder.SetLever(5, 0, 1, BlockFace.Wall, Direction.South, Powered);
        builder.SetBlock(6, 0, 1, CircuitBlock);

        // Layer y = 1: output comparator/repeater bus and torch inverter
        builder.SetComparator(2, 1, 0, Direction.West, subtractMode: false, powered: true);
        builder.SetBlock(3, 1, 0, CircuitBlock);
        builder.SetRepeater(4, 1, 0, Direction.West, delay: 4, locked: false, powered: true);
        builder.SetBlock(5, 1, 0, CreateWire(north: "none", east: "side", south: "none", west: "side", power: 15));
        builder.SetBlock(6, 1, 0, CircuitBlock);
        builder.SetBlock(2, 1, 1, CircuitBlock);
        builder.SetBlock(6, 1, 1, Minecraft.Blocks.RedstoneWallTorch.WithFacing(Direction.South).WithLit(false));

        // Layer y = 2: hopper lock repeater and torch tower
        builder.SetBlock(2, 2, 0, CircuitBlock);
        builder.SetRepeater(3, 2, 0, Direction.East, delay: 1, locked: false, powered: false);
        builder.Fill(4, 2, 0, 5, 2, 0, CircuitBlock);
        builder.SetBlock(6, 2, 0, Minecraft.Blocks.RedstoneWallTorch.WithFacing(Direction.North).WithLit(true));
        builder.SetBlock(2, 2, 1, CircuitBlock);
        builder.SetBlock(6, 2, 1, CircuitBlock);

        // Layer y = 3: observer pulse triggers and wire bridge
        builder.Fill(2, 3, 0, 3, 3, 0, CircuitBlock);
        builder.SetBlock(4, 3, 0, CreateWire(north: "none", east: "side", south: "none", west: "up"));
        builder.SetRepeater(5, 3, 0, Direction.West, delay: 1, locked: false, powered: false);
        builder.SetBlock(6, 3, 0, CircuitBlock);
        builder.SetBlock(2, 3, 1, CircuitBlock);
        builder.SetBlock(3, 3, 1, Minecraft.Blocks.Observer.WithFacing(Direction.East).WithPowered(false));
        SetHopper(builder, 4, 3, 1, Direction.East);
        builder.SetBlock(5, 3, 1, Minecraft.Blocks.Observer.WithFacing(Direction.East).WithPowered(false));
        builder.SetBlock(6, 3, 1, Minecraft.Blocks.RedstoneWallTorch.WithFacing(Direction.South).WithLit(false));

        // Layer y = 4: ingredient filter comparator, top-half stair bridge, and top torch
        builder.SetComparator(2, 4, 0, Direction.West, subtractMode: false, powered: true);
        builder.SetBlock(3, 4, 0, CreateWire(north: "none", east: "side", south: "none", west: "side", power: 1));
        builder.SetBlock(4, 4, 0, StairBlock.WithFacing(Direction.West).TopHalf().WithStairsShape(StairsShape.Straight).WithWaterlogged(false));
        builder.SetBlock(6, 4, 0, Minecraft.Blocks.RedstoneTorch.WithLit(false));
        builder.Fill(3, 4, 1, 4, 4, 1, CircuitBlock);
        builder.SetRepeater(5, 4, 1, Direction.East, delay: 4, locked: false, powered: false);
        builder.SetBlock(6, 4, 1, CircuitBlock);
    }

    private void PlaceBrewingAndOutput(SchematicBuilder builder)
    {
        // Output hopper chain & barrel (y = 1..2)
        SetHopper(builder, 1, 1, 0, Direction.South);
        builder.SetBlock(1, 1, 1, Minecraft.Blocks.Barrel.WithFacing(Direction.West).WithOpen(false));
        builder.SetContainer(Minecraft.Blocks.Barrel, Minecraft.BlockEntities.Barrel, 1, 1, 1, CloneItems(OutputItems));
        SetHopper(builder, 1, 2, 0, Direction.East);

        // Brewing stand & fuel hopper (y = 3)
        builder.SetBlock(
            1,
            3,
            0,
            Minecraft.Blocks.BrewingStand
                .WithProperty("has_bottle_0", "false")
                .WithProperty("has_bottle_1", "false")
                .WithProperty("has_bottle_2", "false"));
        IReadOnlyList<ItemStack>? effectiveBrewingStandItems = ResolveBrewingStandItems();
        builder.SetContainer(Minecraft.Blocks.BrewingStand, Minecraft.BlockEntities.BrewingStand, 1, 3, 0, CloneItems(effectiveBrewingStandItems));
        SetHopper(builder, 1, 3, 1, Direction.North, CloneItems(FuelItems));

        // Top ingredient filter hopper (y = 4, z = 0) with 22-item comparator threshold filter
        ItemStack[] filterItems =
        [
            new ItemStack(FilterItemId, count: 19, slot: 1),
            new ItemStack(FilterItemId, count: 1, slot: 2),
            new ItemStack(FilterItemId, count: 1, slot: 3),
            new ItemStack(FilterItemId, count: 1, slot: 4)
        ];
        SetHopper(builder, 1, 4, 0, Direction.Down, filterItems);

        // Water-retaining side trapdoor (0, 4, 1), waterlogged trapdoor (1, 4, 1), and glass bottle dispenser (2, 4, 1)
        builder.SetTrapdoor(0, 4, 1, TrapdoorBlock, Direction.West, bottom: true, open: true, powered: false, waterlogged: false);
        builder.SetTrapdoor(1, 4, 1, TrapdoorBlock, Direction.North, bottom: true, open: true, powered: false, waterlogged: true);
        builder.SetBlock(2, 4, 1, Minecraft.Blocks.Dispenser.WithFacing(Direction.West).WithProperty("triggered", "false"));
        builder.SetContainer(Minecraft.Blocks.Dispenser, Minecraft.BlockEntities.Dispenser, 2, 4, 1, CloneItems(BottleItems));
    }

    private void PlaceIngredientDistribution(SchematicBuilder builder)
    {
        // Top input double chest at (1, 5, 0..1)
        builder.SetDoubleChest(1, 5, 0, 1, 5, 1, Direction.West, CloneItems(InputItems));

        // 5 ingredient droppers (x = 2..6, y = 5, z = 0) and transport hoppers (x = 2..6, y = 5, z = 1)
        IReadOnlyList<string>? recipeIngredients = string.IsNullOrWhiteSpace(Recipe) ? null : ResolveRecipeIngredients();
        IReadOnlyList<IReadOnlyList<ItemStack>?>? effectiveDropperItems =
            DropperItems ?? (recipeIngredients != null ? BuildIngredientInventories(recipeIngredients) : null);

        BlockState southDropper = Minecraft.Blocks.Dropper.WithFacing(Direction.South).WithProperty("triggered", "false");
        for (int i = 0; i < DropperCount; i++)
        {
            int x = i + 2;
            IReadOnlyList<ItemStack>? items = effectiveDropperItems != null && i < effectiveDropperItems.Count ? effectiveDropperItems[i] : null;
            builder.SetBlock(x, 5, 0, southDropper);
            builder.SetContainer(Minecraft.Blocks.Dropper, Minecraft.BlockEntities.Dropper, x, 5, 0, CloneItems(items));

            SetHopper(builder, x, 5, 1, Direction.West);
        }

        if (recipeIngredients != null && IncludeItemFrames)
        {
            for (int i = 0; i < recipeIngredients.Count; i++)
            {
                int x = i + 2;
                builder.AddItemFrame(
                    x + 0.5,
                    6.03125,
                    1.5,
                    Direction.Up,
                    new ItemStack(recipeIngredients[i]));
            }
        }

        // Top redstone dust bus above droppers 2..5 (x = 3..6, y = 6, z = 0)
        builder.Fill(3, 6, 0, 6, 6, 0, CreateWire(north: "none", east: "side", south: "none", west: "side"));
    }

    private static void SetHopper(SchematicBuilder builder, int x, int y, int z, Direction facing, params ItemStack[] items)
    {
        builder.SetBlock(x, y, z, Minecraft.Blocks.Hopper.WithProperty("enabled", "true").WithFacing(facing));
        builder.SetContainer(Minecraft.Blocks.Hopper, Minecraft.BlockEntities.Hopper, x, y, z, items);
    }

    private static BlockState CreateWire(string north, string east, string south, string west, int power = 0) =>
        Minecraft.Blocks.RedstoneWire
            .WithProperty("north", north)
            .WithProperty("east", east)
            .WithProperty("south", south)
            .WithProperty("west", west)
            .WithPower(power);

    private static ItemStack[] CloneItems(IReadOnlyList<ItemStack>? items) =>
        items is { Count: > 0 }
            ? items.Select(item => item.Clone()).ToArray()
            : [];

    private void ValidateConfiguration()
    {
        CircuitLayout.ValidateHorizontalFacing(Facing);
        CircuitLayout.ValidateBlockId(CircuitBlock, nameof(CircuitBlock));
        CircuitLayout.ValidateBlockId(StairBlock, nameof(StairBlock));
        CircuitLayout.ValidateBlockId(TrapdoorBlock, nameof(TrapdoorBlock));
        CircuitLayout.ValidateBlockId(FilterItemId, nameof(FilterItemId));

        ValidateContainerItems(InputItems, maxSlot: 53, nameof(InputItems), "Double chest item slot must be between 0 and 53.");
        ValidateContainerItems(OutputItems, maxSlot: 26, nameof(OutputItems), "Barrel item slot must be between 0 and 26.");
        ValidateContainerItems(FuelItems, maxSlot: 4, nameof(FuelItems), "Hopper item slot must be between 0 and 4.");
        ValidateContainerItems(BottleItems, maxSlot: 8, nameof(BottleItems), "Dispenser item slot must be between 0 and 8.");
        ValidateContainerItems(BrewingStandItems, maxSlot: 4, nameof(BrewingStandItems), "Brewing stand item slot must be between 0 and 4.");

        if (PotionItemId != null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(PotionItemId);
        }

        if (Recipe != null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(Recipe);
            ResolveRecipeIngredients();
        }

        if (DropperItems != null)
        {
            if (DropperItems.Count > DropperCount)
            {
                throw new ArgumentOutOfRangeException(nameof(DropperItems), DropperItems.Count, $"At most {DropperCount} dropper inventories are supported.");
            }

            foreach (var dropperInventory in DropperItems)
            {
                ValidateContainerItems(dropperInventory, maxSlot: 8, nameof(DropperItems), "Dropper item slot must be between 0 and 8.");
            }
        }
    }

    private IReadOnlyList<ItemStack>? ResolveBrewingStandItems()
    {
        if (string.IsNullOrWhiteSpace(Recipe))
        {
            return BrewingStandItems;
        }

        (_, string? firstIngredient) = ResolveBrewingPlan();
        if (string.IsNullOrWhiteSpace(firstIngredient))
        {
            return BrewingStandItems;
        }

        if (BrewingStandItems == null)
        {
            return [new ItemStack(firstIngredient, count: 1, slot: 3)];
        }

        if (BrewingStandItems.Any(item => item.Slot == 3))
        {
            return BrewingStandItems;
        }

        var merged = new List<ItemStack>(BrewingStandItems.Count + 1);
        merged.AddRange(BrewingStandItems);
        merged.Add(new ItemStack(firstIngredient, count: 1, slot: 3));
        return merged;
    }

    private IReadOnlyList<string> ResolveRecipeIngredients() => ResolveBrewingPlan().DropperIngredients;

    private (IReadOnlyList<string> DropperIngredients, string? FirstIngredient) ResolveBrewingPlan()
    {
        var registry = RecipeRegistry ?? Minecraft.Recipes.Registry;
        string recipeValue = Recipe!;

        IReadOnlyList<MinecraftRecipe> chain;
        if (registry.TryGetById(recipeValue, out MinecraftRecipe? matchedRecipe) && matchedRecipe != null)
        {
            if (matchedRecipe.Type != RecipeType.Brewing)
            {
                throw new ArgumentException($"Recipe '{recipeValue}' is of type '{matchedRecipe.RawType}', not a brewing recipe.", nameof(Recipe));
            }

            if (!string.IsNullOrWhiteSpace(PotionItemId))
            {
                string normalizedPotionItem = RecipeRegistry.NormalizeItemOrTagIdentifier(PotionItemId);
                if (!string.Equals(matchedRecipe.ResultItemId, normalizedPotionItem, StringComparison.OrdinalIgnoreCase) &&
                    !string.IsNullOrWhiteSpace(matchedRecipe.ResultPotionId))
                {
                    chain = registry.GetBrewingChainForPotion(matchedRecipe.ResultPotionId, normalizedPotionItem);
                }
                else
                {
                    chain = registry.GetBrewingChain(matchedRecipe.Id);
                }
            }
            else
            {
                chain = registry.GetBrewingChain(matchedRecipe.Id);
            }
        }
        else
        {
            string targetItem = string.IsNullOrWhiteSpace(PotionItemId)
                ? Minecraft.Items.Potion
                : RecipeRegistry.NormalizeItemOrTagIdentifier(PotionItemId);
            chain = registry.GetBrewingChainForPotion(recipeValue, targetItem);
        }

        if (chain.Count > DropperCount)
        {
            throw new InvalidOperationException(
                $"Brewing recipe '{recipeValue}' requires {chain.Count} ingredient steps, which exceeds the {DropperCount} droppers supported by PotionBrewerSchematicCreator.");
        }

        if (chain.Count == 0)
        {
            return ([], null);
        }

        var rawIngredients = new List<string>(chain.Count);
        foreach (MinecraftRecipe step in chain)
        {
            if (string.IsNullOrWhiteSpace(step.BrewingReagentItemId))
            {
                throw new InvalidOperationException($"Brewing step '{step.Id}' does not specify a reagent item.");
            }

            rawIngredients.Add(step.BrewingReagentItemId);
        }

        string firstIngredient = rawIngredients[0];
        if (rawIngredients.Count == 1)
        {
            return (rawIngredients.AsReadOnly(), firstIngredient);
        }

        // Seed the first ingredient in the brewing stand and rotate it to the last dropper
        // so it reloads the brewing stand for the next cycle after the remaining steps complete.
        var dropperIngredients = new List<string>(rawIngredients.Count);
        for (int i = 1; i < rawIngredients.Count; i++)
        {
            dropperIngredients.Add(rawIngredients[i]);
        }

        dropperIngredients.Add(firstIngredient);
        return (dropperIngredients.AsReadOnly(), firstIngredient);
    }

    private static IReadOnlyList<ItemStack>?[] BuildIngredientInventories(IReadOnlyList<string> ingredientIds)
    {
        var inventories = new IReadOnlyList<ItemStack>?[ingredientIds.Count];
        for (int i = 0; i < ingredientIds.Count; i++)
        {
            string ingredientId = ingredientIds[i];
            ArgumentException.ThrowIfNullOrWhiteSpace(ingredientId, nameof(ingredientIds));
            inventories[i] = ingredientId.ToItemStacks(stackCount: 9, count: 64);
        }

        return inventories;
    }

    private static void ValidateContainerItems(IReadOnlyList<ItemStack>? items, int maxSlot, string paramName, string slotMessage)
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
                throw new ArgumentOutOfRangeException(paramName, item.Count, "Item count must be between 1 and 64.");
            }
        }
    }

    private static Rotation GetFacingRotation(Direction facing) => facing switch
    {
        Direction.West => Rotation.None,
        Direction.North => Rotation.Clockwise90,
        Direction.East => Rotation.Clockwise180,
        Direction.South => Rotation.Clockwise270,
        _ => throw new ArgumentOutOfRangeException(nameof(facing), facing, "Facing must be horizontal.")
    };
}
