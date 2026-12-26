using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;

namespace geodecraft.src
{
    public sealed class BlockGeodeHalf : Block
    {
        private string DisplayName() => Lang.Get("geodecraft:half-name",
            Lang.Get("geodecraft:size-" + Variant["size"]),
            Lang.Get("geodecraft:filling-" + Variant["filling"]),
            Lang.Get("geodecraft:mineral-" + Variant["type"]),
            Lang.Get("game:block-rock-" + Variant["rock"]));

        public override string GetHeldItemName(ItemStack itemStack) => DisplayName();
        public override string GetPlacedBlockName(IWorldAccessor world, BlockPos pos) => DisplayName();

        public override bool OnBlockInteractStart(IWorldAccessor world, IPlayer byPlayer, BlockSelection blockSel)
        {
            var slot = byPlayer.InventoryManager.ActiveHotbarSlot;
            if (blockSel == null || slot == null || !slot.Empty ||
                !world.Claims.TryAccess(byPlayer, blockSel.Position, EnumBlockAccessFlags.BuildOrBreak))
                return base.OnBlockInteractStart(world, byPlayer, blockSel);
            if (world.Side == EnumAppSide.Server && world.BlockAccessor.GetBlock(blockSel.Position).BlockId == BlockId)
            {
                world.BlockAccessor.SetBlock(0, blockSel.Position);
                slot.Itemstack = new ItemStack(this, 1);
                slot.MarkDirty();
            }
            return true;
        }
    }

    public sealed class ItemGeodeFind : Item
    {
        public override string GetHeldItemName(ItemStack itemStack) =>
            Lang.Get("geodecraft:find-" + Variant["kind"], Lang.Get("geodecraft:mineral-" + Variant["type"]));
    }
}
