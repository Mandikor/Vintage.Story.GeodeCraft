using System.Text;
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

        // Only intact, hollow large specimens share the geometry and cavity
        // of the original liquid container. Match the precise original rock
        // and mineral; never convert a solid or small specimen.
        public static AssetLocation? OriginalHalfCode(Block? block)
        {
            if (block is not BlockGeodeHalf || block.Code?.Domain != "geodecraft" ||
                block.Variant["size"] != "large" || block.Variant["filling"] != "hollow") return null;
            string? rock = block.Variant["rock"], mineral = block.Variant["type"];
            if (string.IsNullOrEmpty(rock) || string.IsNullOrEmpty(mineral)) return null;
            return new AssetLocation("geodesandgemstones", $"giantgeodeopentop-{rock}-{mineral}");
        }

        public override void GetHeldItemInfo(ItemSlot inSlot, StringBuilder dsc, IWorldAccessor world, bool withDebugInfo)
        {
            base.GetHeldItemInfo(inSlot, dsc, world, withDebugInfo);
            if (OriginalHalfCode(this) != null)
                dsc.AppendLine(Lang.Get("geodecraft:half-convert-help"));
        }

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
