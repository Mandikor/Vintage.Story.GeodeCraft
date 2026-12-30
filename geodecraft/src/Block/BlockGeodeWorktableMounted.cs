using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;

namespace geodecraft.src
{
    public class BlockGeodeWorktableMounted : BlockGeodeWorktableBase
    {
        protected override string ComponentCode => "geodeworktableclamps";
        protected override string NextStageCode => "geodeworktableassembled";

        public override bool OnBlockInteractStart(IWorldAccessor world, IPlayer byPlayer, BlockSelection blockSel)
        {
            var slot = byPlayer.InventoryManager.ActiveHotbarSlot;
            var code = slot?.Itemstack?.Collectible.Code;
            if (blockSel == null) return false;
            if (code?.Domain != Code.Domain || code.Path != "geodefinishingassembly")
                return base.OnBlockInteractStart(world, byPlayer, blockSel);

            var root = blockSel.Position;
            var accessor = world.BlockAccessor;
            if (!Variant.TryGetValue("side", out var side) || !FinishingTableLayout.TryRightOffset(side, out int x, out int z) ||
                accessor.GetBlock(root).BlockId != BlockId || byPlayer.Entity?.Alive != true || byPlayer.Entity.Pos.Dimension != root.dimension)
                return true;
            var positions = FinishingTableLayout.Footprint(root, x, z);
            foreach (var pos in positions)
            {
                if (!accessor.IsValidPos(pos) || accessor.GetChunkAtBlockPos(pos) == null ||
                    !world.Claims.TryAccess(byPlayer, pos, EnumBlockAccessFlags.BuildOrBreak) ||
                    !world.Claims.TryAccess(byPlayer, pos, EnumBlockAccessFlags.Use)) return true;
            }
            var second = accessor.GetBlock(positions[1]);
            if (second.Code != new AssetLocation(Code.Domain, $"geodeworktablebaseoriented-{Variant["wood"]}-{side}"))
                return ShowError(world, "finishingtable-need-base");
            // No other blocks or fluids are consumed by the two-block assembly.
            if (accessor.GetBlock(positions[2], BlockLayersAccess.Default).BlockId != 0 ||
                accessor.GetBlock(positions[3], BlockLayersAccess.Default).BlockId != 0 ||
                accessor.GetBlock(root, BlockLayersAccess.Fluid).BlockId != 0 ||
                accessor.GetBlock(positions[1], BlockLayersAccess.Fluid).BlockId != 0)
                return ShowError(world, "finishingtable-need-clearance");

            var table = world.GetBlock(new AssetLocation(Code.Domain, $"geodefinishingtable-{Variant["wood"]}-{side}"));
            if (table == null || table.BlockId == 0) return true;
            if (world.Side == EnumAppSide.Server)
            {
                // The native Multiblock behavior places the dependent blocks
                // when the controller is set; it also removes them on break.
                accessor.SetBlock(table.BlockId, root);
                if (accessor.GetBlock(root).BlockId != table.BlockId) return true;
                if (byPlayer.WorldData.CurrentGameMode != EnumGameMode.Creative)
                {
                    slot!.TakeOut(1);
                    slot.MarkDirty();
                }
                world.PlaySoundAt(new AssetLocation("game:sounds/block/plate.ogg"), root, 0.3, null, true, 12, 0.85f);
            }
            return true;
        }

        private bool ShowError(IWorldAccessor world, string key)
        {
            if (world.Api is ICoreClientAPI capi) capi.TriggerIngameError(this, key, Lang.Get("geodecraft:" + key));
            return true;
        }
    }
}