using System.Text;
using Vintagestory.API.Common;
using Vintagestory.API.Config;

namespace geodecraft.src;

public sealed class ItemGeodeGrindingPad : Item
{
    // Expose the saved fractional wear through the normal durability bar.
    public override int GetMaxDurability(ItemStack itemstack) => 100;
    public override int GetRemainingDurability(ItemStack itemstack) => GeodePadWear.RemainingPercent(itemstack);

    public override int GetMergableQuantity(ItemStack sinkStack, ItemStack sourceStack, EnumMergePriority priority)
    {
        if (GeodePadWear.Read(sinkStack) > 0 || GeodePadWear.Read(sourceStack) > 0) return 0;
        return base.GetMergableQuantity(sinkStack, sourceStack, priority);
    }

    public override void GetHeldItemInfo(ItemSlot inSlot, StringBuilder dsc, IWorldAccessor world, bool withDebugInfo)
    {
        base.GetHeldItemInfo(inSlot, dsc, world, withDebugInfo);
        if (!GeodePadWear.IsUsable(inSlot.Itemstack)) dsc.AppendLine(Lang.Get("geodecraft:pad-exhausted"));
    }
}