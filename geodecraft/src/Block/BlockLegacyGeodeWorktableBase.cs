using Vintagestory.API.Common;

namespace geodecraft.src
{
    // Keep previously crafted and placed bases valid in existing saves.
    // On the next placement, the native directional variant takes over.
    public class BlockLegacyGeodeWorktableBase : BlockGeodeWorktableBase
    {
        public override bool TryPlaceBlock(IWorldAccessor world, IPlayer byPlayer, ItemStack itemstack,
            BlockSelection blockSel, ref string failureCode)
        {
            var oriented = world.GetBlock(new AssetLocation(Code.Domain,
                $"geodeworktablebaseoriented-{Variant["wood"]}-north"));
            return oriented != null
                ? oriented.TryPlaceBlock(world, byPlayer, itemstack, blockSel, ref failureCode)
                : base.TryPlaceBlock(world, byPlayer, itemstack, blockSel, ref failureCode);
        }
    }
}
