using SchematicBuilderMC.Models;

namespace SchematicBuilderMC.Extensions;

/// <summary>
/// Extension methods for creating sequences of <see cref="ItemStack"/> instances for container inventories.
/// </summary>
public static class ItemStackExtensions
{
    /// <summary>
    /// Creates an array containing <paramref name="stackCount"/> <see cref="ItemStack"/> instances of
    /// <paramref name="itemId"/>, each with <paramref name="count"/> items, assigned sequentially starting at <paramref name="startSlot"/>.
    /// </summary>
    public static ItemStack[] ToItemStacks(this string itemId, int stackCount = 1, int count = 64, byte startSlot = 0)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(itemId);
        ValidateStackParameters(stackCount, count, startSlot);

        if (stackCount == 0)
        {
            return [];
        }

        var stacks = new ItemStack[stackCount];
        for (int i = 0; i < stackCount; i++)
        {
            stacks[i] = new ItemStack(itemId, count, (byte)(startSlot + i));
        }

        return stacks;
    }

    /// <summary>
    /// Creates an array containing <paramref name="stackCount"/> cloned <see cref="ItemStack"/> instances based on
    /// <paramref name="item"/>, each with <paramref name="count"/> items, assigned sequentially starting at <paramref name="startSlot"/>.
    /// </summary>
    public static ItemStack[] ToItemStacks(this ItemStack item, int stackCount = 1, int count = 64, byte startSlot = 0)
    {
        ArgumentNullException.ThrowIfNull(item);
        ValidateStackParameters(stackCount, count, startSlot);

        if (stackCount == 0)
        {
            return [];
        }

        var stacks = new ItemStack[stackCount];
        for (int i = 0; i < stackCount; i++)
        {
            var clone = item.Clone();
            clone.Count = count;
            clone.Slot = (byte)(startSlot + i);
            stacks[i] = clone;
        }

        return stacks;
    }

    private static void ValidateStackParameters(int stackCount, int count, byte startSlot)
    {
        if (stackCount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(stackCount), stackCount, "Stack count must be zero or greater.");
        }

        if (count is < 1 or > 64)
        {
            throw new ArgumentOutOfRangeException(nameof(count), count, "Item count must be between 1 and 64.");
        }

        if (stackCount > 0 && startSlot + stackCount - 1 > byte.MaxValue)
        {
            throw new ArgumentOutOfRangeException(nameof(stackCount), stackCount, "Assigned slots exceed maximum slot index 255.");
        }
    }
}
