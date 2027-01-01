using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace geodecraft.src
{
    public class BlockGeodeWorktable : Block
    {
        private const string PryAnimation = "geodecraft-pry";

        public override bool OnBlockInteractStart(IWorldAccessor world, IPlayer byPlayer, BlockSelection blockSel)
        {
            if (blockSel == null || !world.Claims.TryAccess(byPlayer, blockSel.Position, EnumBlockAccessFlags.Use))
                return false;

            var table = world.BlockAccessor.GetBlockEntity(blockSel.Position) as BlockEntityGeodeWorktable;
            var slot = byPlayer.InventoryManager.ActiveHotbarSlot;
            if (table == null || slot == null) return false;

            // Explicit sneak-right-click avoids converting a specimen during
            // ordinary placement. Both worktable variants prioritize this
            // block interaction over held-block placement while sneaking.
            if (byPlayer.Entity.Controls.Sneak && BlockGeodeHalf.OriginalHalfCode(slot.Itemstack?.Block) != null)
            {
                if (GeodeFinishProgress.Read(slot.Itemstack).HasWork)
                {
                    if (world.Api is Vintagestory.API.Client.ICoreClientAPI capi)
                        capi.TriggerIngameError(this, "half-convert-worked", Vintagestory.API.Config.Lang.Get("geodecraft:half-convert-worked"));
                    return true;
                }
                if (world.Side == EnumAppSide.Server) table.TryConvertHalf(byPlayer, slot);
                return true;
            }

            if (table.Opened && slot.Empty)
            {
                if (world.Side == EnumAppSide.Server) table.CollectResults(byPlayer, slot);
                return true;
            }

            // Only a fully scored, mounted and unopened geode accepts the
            // dedicated right-hand chisel interaction. All other chisel use
            // remains under vanilla control.
            if (table.CanPry && BlockEntityGeodeWorktable.HasPryTools(byPlayer))
            {
                if (world.Side == EnumAppSide.Server && !table.TryBeginPry(byPlayer)) return true;
                var manager = byPlayer.Entity.AnimManager;
                if (!manager.IsAnimationActive(PryAnimation))
                {
                    manager.ResetAnimation(PryAnimation);
                    if (manager.StartAnimation(PryAnimation))
                        world.RegisterCallback(_ => manager.StopAnimation(PryAnimation), BlockEntityGeodeWorktable.PryDurationMs);
                }
                return true;
            }

            // One stroke per deliberate click; the server commits progress at
            // the animation contact frame. The persisted progress drives the visible crack; split loot follows later.
            if (!table.Opened && table.GeodeSize > 0 && BlockEntityGeodeWorktable.HasStrikeTools(byPlayer))
            {
                if (table.BeginStrikeHold(byPlayer) && !table.Progress.Complete)
                    PlayStrikeAnimation(world, byPlayer);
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
            if (blockSel != null &&
                world.BlockAccessor.GetBlockEntity(blockSel.Position) is BlockEntityGeodeWorktable pryTable &&
                (pryTable.CanPry || pryTable.Opened) && BlockEntityGeodeWorktable.HasPryTools(byPlayer) &&
                (world.Side == EnumAppSide.Server ? pryTable.Prying : byPlayer.Entity.AnimManager.IsAnimationActive(PryAnimation)))
            {
                if (world.Side == EnumAppSide.Server) return pryTable.ContinuePry(byPlayer);
                return secondsUsed < BlockEntityGeodeWorktable.PryDurationMs / 1000f;
            }

            // Keep the interaction alive while the button is held. Reserve at
            // most one harmful follow-up strike until the button is released.
            if (blockSel != null && BlockEntityGeodeWorktable.HasStrikeTools(byPlayer) &&
                world.BlockAccessor.GetBlockEntity(blockSel.Position) is BlockEntityGeodeWorktable table &&
                table.GeodeSize > 0)
            {
                if (table.TryBeginHeldStrike(byPlayer, secondsUsed)) PlayStrikeAnimation(world, byPlayer);
                return true;
            }
            return base.OnBlockInteractStep(secondsUsed, world, byPlayer, blockSel);
        }

        public override void OnBlockInteractStop(float secondsUsed, IWorldAccessor world, IPlayer byPlayer, BlockSelection blockSel)
        {
            FinishPryInteraction(world, byPlayer, blockSel);
            base.OnBlockInteractStop(secondsUsed, world, byPlayer, blockSel);
        }

        public override bool OnBlockInteractCancel(float secondsUsed, IWorldAccessor world, IPlayer byPlayer,
            BlockSelection blockSel, EnumItemUseCancelReason cancelReason)
        {
            FinishPryInteraction(world, byPlayer, blockSel);
            return base.OnBlockInteractCancel(secondsUsed, world, byPlayer, blockSel, cancelReason);
        }

        private static void PlayStrikeAnimation(IWorldAccessor world, IPlayer byPlayer)
        {
            const string animation = "geodecraft-strike";
            var manager = byPlayer.Entity.AnimManager;
            if (manager.IsAnimationActive(animation)) return;
            var fp = world.Side == EnumAppSide.Client ? byPlayer.Entity.SelfFpAnimManager : null;
            if (fp != null) GeodeStrikeAnimation.Register(fp);
            manager.ResetAnimation(animation);
            if (manager.StartAnimation(animation))
            {
                fp?.StopSelfAnimation("interactstatic");
                world.RegisterCallback(_ => manager.StopAnimation(animation), GeodeWorkProgress.StrikeDurationMs);
            }
        }

        private static void FinishPryInteraction(IWorldAccessor world, IPlayer player, BlockSelection? selection)
        {
            if (selection != null &&
                world.BlockAccessor.GetBlockEntity(selection.Position) is BlockEntityGeodeWorktable table)
            {
                table.EndPry(player);
                table.EndStrikeHold(player);
            }
            if (player.Entity.AnimManager.IsAnimationActive(PryAnimation))
                player.Entity.AnimManager.StopAnimation(PryAnimation);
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
            if (entity?.ShowingOpenGeode == true) top += size == 1 ? 0.12f : 0.25f;
            all[boxes.Length] = new Cuboidf(min, BlockEntityGeodeWorktable.GeodeBaseY, min, max, top, max);
            return all;
        }
    }
}
