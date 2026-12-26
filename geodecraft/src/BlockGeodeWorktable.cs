using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace geodecraft.src
{
    public class BlockGeodeWorktable : Block
    {
        public override bool OnBlockInteractStart(IWorldAccessor world, IPlayer byPlayer, BlockSelection blockSel)
        {
            if (blockSel == null || !world.Claims.TryAccess(byPlayer, blockSel.Position, EnumBlockAccessFlags.Use))
                return false;

            var table = world.BlockAccessor.GetBlockEntity(blockSel.Position) as BlockEntityGeodeWorktable;
            var slot = byPlayer.InventoryManager.ActiveHotbarSlot;
            if (table == null || slot == null) return false;

            // One stroke per deliberate click; the server commits progress at
            // the animation contact frame. The persisted progress drives the visible crack; split loot follows later.
            if (table.GeodeSize > 0 && BlockEntityGeodeWorktable.HasStrikeTools(byPlayer))
            {
                if (table.Progress.Complete ||
                    (world.Side == EnumAppSide.Server && !table.TryBeginStrike(byPlayer))) return true;
                const string animation = "geodecraft-strike";
                var manager = byPlayer.Entity.AnimManager;
                if (!manager.IsAnimationActive(animation))
                {
                    // The client also plays its generic right-click interaction. Keep
                    // that overlay out of this custom first-person strike only.
                    var fp = world.Side == EnumAppSide.Client ? byPlayer.Entity.SelfFpAnimManager : null;
                    if (fp != null) GeodeStrikeAnimation.Register(fp);

                    manager.ResetAnimation(animation);
                    if (manager.StartAnimation(animation))
                    {
                        fp?.StopSelfAnimation("interactstatic");
                        world.RegisterCallback(_ => manager.StopAnimation(animation), GeodeWorkProgress.StrikeDurationMs);
                    }
                }
                return true;
            }

            // Reserve interactions with a closed geode or an empty hand.
            // In particular, do not place a second geode against an occupied table.
            if (!slot.Empty && BlockEntityGeodeWorktable.GetGeodeSize(slot.Itemstack) == 0)
                return base.OnBlockInteractStart(world, byPlayer, blockSel);

            if (world.Side == EnumAppSide.Server)
            {
                if (slot.Empty) table.TryTake(slot);
                else table.TryInsert(slot);
            }
            return true;
        }

        public override bool OnBlockInteractStep(float secondsUsed, IWorldAccessor world, IPlayer byPlayer, BlockSelection blockSel)
        {
            // Keep the interaction alive while the button is held. This prevents
            // the engine from treating a held right-click as repeated new clicks.
            // The one reserved impact still completes after a short click.
            if (blockSel != null && BlockEntityGeodeWorktable.HasStrikeTools(byPlayer) &&
                world.BlockAccessor.GetBlockEntity(blockSel.Position) is BlockEntityGeodeWorktable table &&
                table.GeodeSize > 0) return true;
            return base.OnBlockInteractStep(secondsUsed, world, byPlayer, blockSel);
        }

        public override Cuboidf[] GetSelectionBoxes(IBlockAccessor accessor, BlockPos pos)
        {
            var boxes = base.GetSelectionBoxes(accessor, pos);
            var entity = accessor.GetBlockEntity(pos) as BlockEntityGeodeWorktable;
            int size = entity?.GeodeSize ?? 0;
            if (size == 0) return boxes;

            var all = new Cuboidf[boxes.Length + 1];
            boxes.CopyTo(all, 0);
            float baseHalf = size == 1 ? 2f / 16 : 6f / 16;
            float rad = (entity?.Progress.Angle ?? 0) * (float)System.Math.PI / 180f;
            float half = System.Math.Min(0.5f, baseHalf * (System.Math.Abs(System.MathF.Cos(rad)) + System.Math.Abs(System.MathF.Sin(rad))));
            float min = 0.5f - half;
            float max = 1 - min;
            float top = BlockEntityGeodeWorktable.GeodeBaseY + (size == 1 ? 4f : 12f) / 16;
            all[boxes.Length] = new Cuboidf(min, BlockEntityGeodeWorktable.GeodeBaseY, min, max, top, max);
            return all;
        }
    }
}
