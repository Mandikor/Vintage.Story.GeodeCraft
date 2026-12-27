using Vintagestory.API.Common;

namespace geodecraft.src
{
    public class BlockGeodeWorktableBase : Block
    {
        protected virtual string ComponentCode => "geodeworktableturntable";
        protected virtual string NextStageCode => "geodeworktablemounted";

        public override bool OnBlockInteractStart(IWorldAccessor world, IPlayer byPlayer, BlockSelection blockSel)
        {
            var slot = byPlayer.InventoryManager.ActiveHotbarSlot;
            var code = slot?.Itemstack?.Collectible.Code;
            if (blockSel == null || code?.Domain != Code.Domain || code.Path != ComponentCode)
                return base.OnBlockInteractStart(world, byPlayer, blockSel);

            if (!world.Claims.TryAccess(byPlayer, blockSel.Position, EnumBlockAccessFlags.Use) ||
                !world.Claims.TryAccess(byPlayer, blockSel.Position, EnumBlockAccessFlags.BuildOrBreak))
                return true;

            // Legacy bases have no side variant and use the north-facing shape.
            string side = Variant.TryGetValue("side", out var facing) ? facing : "north";
            var mounted = world.GetBlock(new AssetLocation(Code.Domain,
                $"{NextStageCode}-{Variant["wood"]}-{side}"));
            if (mounted == null || world.BlockAccessor.GetBlock(blockSel.Position).BlockId != BlockId)
                return true;

            if (world.Side == EnumAppSide.Server)
            {
                world.BlockAccessor.SetBlock(mounted.BlockId, blockSel.Position);
                if (byPlayer.WorldData.CurrentGameMode != EnumGameMode.Creative)
                {
                    slot!.TakeOut(1);
                    slot.MarkDirty();
                }
                world.PlaySoundAt(new AssetLocation("game:sounds/block/plate.ogg"),
                    blockSel.Position, 0.3, null, true, 12, 0.85f);
            }
            return true;
        }
    }
    public class BlockGeodeWorktableMounted : BlockGeodeWorktableBase
    {
        protected override string ComponentCode => "geodeworktableclamps";
        protected override string NextStageCode => "geodeworktableassembled";
    }
}
