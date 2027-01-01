using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace geodecraft.src;

public sealed class BlockGeodeFinishingTable : Block
{
    // The platter is the second collision/selection cuboid in every orientation.
    // Vanilla multiblock proxies forward the original selection index to the controller.
    public const int PlatterSelectionIndex = 1;
    public const int PostSelectionIndex = 2;
    public const int ArmSelectionIndex = 5;
    public const int ReservoirSelectionIndex = 3;
    public const int TapSelectionIndex = 6;
    public const int CrankSelectionIndex = 7;
    public const int HalfSelectionIndex = 8;

    public override void OnBlockPlaced(IWorldAccessor world, BlockPos pos, ItemStack byItemStack = null!)
    {
        base.OnBlockPlaced(world, pos, byItemStack);
        if (world.Side == EnumAppSide.Server && world.BlockAccessor.GetBlockEntity(pos) is BlockEntityGeodeFinishingTable table)
            table.EnsureMechanicalInput();
    }

    public override bool OnBlockInteractStart(IWorldAccessor world, IPlayer byPlayer, BlockSelection blockSel)
    {
        if (blockSel == null) return false;
        int index = blockSel.SelectionBoxIndex;
        bool armTarget = index == ArmSelectionIndex || index == PostSelectionIndex;
        bool reservoirTarget = index == ReservoirSelectionIndex, tapTarget = index == TapSelectionIndex;
        bool crankTarget = index == CrankSelectionIndex;
        if (!armTarget && !reservoirTarget && !tapTarget && !crankTarget && index != PlatterSelectionIndex && index != HalfSelectionIndex)
            return base.OnBlockInteractStart(world, byPlayer, blockSel);

        var slot = byPlayer.InventoryManager.ActiveHotbarSlot;
        if (slot == null || ((armTarget || tapTarget || crankTarget) && !slot.Empty) ||
            (reservoirTarget && !BlockEntityGeodeFinishingTable.IsWaterContainer(slot.Itemstack)) ||
            (!reservoirTarget && !slot.Empty && BlockEntityGeodeFinishingTable.PadGrade(slot.Itemstack) == null && !BlockEntityGeodeFinishingTable.IsHalf(slot.Itemstack)))
            return base.OnBlockInteractStart(world, byPlayer, blockSel);

        var pos = blockSel.Position;
        if (!CanUseStation(world, byPlayer, pos)) return false;
        var accessor = world.BlockAccessor;
        if (world.Side == EnumAppSide.Server)
        {
            var table = accessor.GetBlockEntity(pos) as BlockEntityGeodeFinishingTable;
            if (table == null && accessor.GetBlockEntity(pos) == null)
            {
                // A station placed before the pad system existed may have no BE.
                accessor.SpawnBlockEntity("GeodeCraftFinishingTableEntity", pos);
                table = accessor.GetBlockEntity(pos) as BlockEntityGeodeFinishingTable;
            }
            if (table != null)
            {
                if (crankTarget) return table.TryStartCrank(byPlayer);
                if (tapTarget) table.TryToggleTap();
                else if (reservoirTarget) table.TryFillWater(slot, byPlayer);
                else if (armTarget) table.TryToggleClamp();
                else if (slot.Empty)
                {
                    if (table.HasHalf) table.TryTakeHalf(slot);
                    else table.TryTake(slot);
                }
                else if (BlockEntityGeodeFinishingTable.IsHalf(slot.Itemstack)) table.TryInsertHalf(slot);
                else table.TryInsert(slot);
            }
        }
        return true;
    }

    private bool CanUseStation(IWorldAccessor world, IPlayer byPlayer, BlockPos pos)
    {
        var accessor = world.BlockAccessor;
        if (byPlayer.Entity?.Alive != true || byPlayer.Entity.Pos.Dimension != pos.dimension ||
            accessor.GetBlock(pos).BlockId != BlockId ||
            !Variant.TryGetValue("side", out var side) || !FinishingTableLayout.TryRightOffset(side, out int x, out int z)) return false;

        // The entire station occupies four cells. Respect protected cells instead
        // of letting interacting through a proxy bypass another player's claim.
        foreach (var cell in FinishingTableLayout.Footprint(pos, x, z))
            if (!accessor.IsValidPos(cell) || accessor.GetChunkAtBlockPos(cell) == null ||
                !world.Claims.TryAccess(byPlayer, cell, EnumBlockAccessFlags.Use)) return false;

        var playerPos = byPlayer.Entity.Pos;
        double dx = playerPos.X - (pos.X + 0.5), dy = playerPos.Y - (pos.Y + 1), dz = playerPos.Z - (pos.Z + 0.5);
        return dx * dx + dy * dy + dz * dz <= 36;
    }

    public override bool OnBlockInteractStep(float secondsUsed, IWorldAccessor world, IPlayer byPlayer, BlockSelection blockSel)
    {
        if (blockSel?.SelectionBoxIndex != CrankSelectionIndex)
            return base.OnBlockInteractStep(secondsUsed, world, byPlayer, blockSel);
        if (!CanUseStation(world, byPlayer, blockSel.Position) ||
            byPlayer.InventoryManager.ActiveHotbarSlot?.Empty != true) return false;
        if (world.BlockAccessor.GetBlockEntity(blockSel.Position) is not BlockEntityGeodeFinishingTable table) return false;
        return world.Side == EnumAppSide.Client ? table.CanTurn : table.TryContinueCrank(byPlayer);
    }

    public override void OnBlockInteractStop(float secondsUsed, IWorldAccessor world, IPlayer byPlayer, BlockSelection blockSel)
    {
        EndCrank(world, byPlayer, blockSel);
        base.OnBlockInteractStop(secondsUsed, world, byPlayer, blockSel);
    }

    public override bool OnBlockInteractCancel(float secondsUsed, IWorldAccessor world, IPlayer byPlayer, BlockSelection blockSel, EnumItemUseCancelReason cancelReason)
    {
        EndCrank(world, byPlayer, blockSel);
        return base.OnBlockInteractCancel(secondsUsed, world, byPlayer, blockSel, cancelReason);
    }

    private static void EndCrank(IWorldAccessor world, IPlayer byPlayer, BlockSelection? blockSel)
    {
        if (world.Side == EnumAppSide.Server && blockSel != null &&
            world.BlockAccessor.GetBlockEntity(blockSel.Position) is BlockEntityGeodeFinishingTable table)
            table.StopCrank(byPlayer.PlayerUID);
    }
    public override Cuboidf[] GetSelectionBoxes(IBlockAccessor accessor, BlockPos pos) =>
        AdjustBoxes(base.GetSelectionBoxes(accessor, pos), accessor, pos);

    public override Cuboidf[] GetCollisionBoxes(IBlockAccessor accessor, BlockPos pos) =>
        AdjustBoxes(base.GetCollisionBoxes(accessor, pos), accessor, pos);

    private Cuboidf[] AdjustBoxes(Cuboidf[] boxes, IBlockAccessor accessor, BlockPos pos)
    {
        if (boxes == null || boxes.Length <= ArmSelectionIndex ||
            accessor.GetBlockEntity(pos) is not BlockEntityGeodeFinishingTable table || !table.HasHalf) return boxes!;
        var result = new Cuboidf[boxes.Length + 1];
        boxes.CopyTo(result, 0);
        if (table.Clamped)
        {
            var closed = new Cuboidf(6.2f / 16, 23f / 16, 6.25f / 16, 19.85f / 16, 27f / 16, 9.75f / 16);
            string side = Variant["side"];
            result[ArmSelectionIndex] = side switch
            {
                "east" => new Cuboidf(1-closed.Z2, closed.Y1, closed.X1, 1-closed.Z1, closed.Y2, closed.X2),
                "south" => new Cuboidf(1-closed.X2, closed.Y1, 1-closed.Z2, 1-closed.X1, closed.Y2, 1-closed.Z1),
                "west" => new Cuboidf(closed.Z1, closed.Y1, 1-closed.X2, closed.Z2, closed.Y2, 1-closed.X1),
                _ => closed
            };
        }
        float radius = table.SmallHalf ? 2f/16 : 6f/16;
        float height = GeodeFinishingMotion.HalfHeight(table.SmallHalf);
        result[boxes.Length] = new Cuboidf(0.5f-radius, GeodeFinishingMotion.SurfaceY, 0.5f-radius,
            0.5f+radius, GeodeFinishingMotion.SurfaceY+height, 0.5f+radius);
        return result;
    }
}
