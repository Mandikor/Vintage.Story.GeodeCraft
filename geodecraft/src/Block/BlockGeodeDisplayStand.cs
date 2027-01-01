using System;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace geodecraft.src;

// All three wooden designs share one display and persistence implementation.
public sealed class BlockGeodeDisplayStand : Block
{
    public override bool OnBlockInteractStart(IWorldAccessor world, IPlayer byPlayer, BlockSelection blockSel)
    {
        if (blockSel == null || byPlayer.Entity?.Alive != true) return false;
        var pos = blockSel.Position;
        var slot = byPlayer.InventoryManager.ActiveHotbarSlot;
        if (slot == null || (!slot.Empty && !BlockEntityGeodeDisplayStand.IsHalf(slot.Itemstack)))
            return base.OnBlockInteractStart(world, byPlayer, blockSel);
        var accessor = world.BlockAccessor;
        if (byPlayer.Entity.Pos.Dimension != pos.dimension || accessor.GetBlock(pos).BlockId != BlockId ||
            !world.Claims.TryAccess(byPlayer, pos, EnumBlockAccessFlags.Use) ||
            !world.Claims.TryAccess(byPlayer, pos.UpCopy(), EnumBlockAccessFlags.Use) ||
            byPlayer.Entity.Pos.XYZ.DistanceTo(pos.ToVec3d().Add(0.5, 0.8, 0.5)) > 6)
            return false;
        if (world.Side == EnumAppSide.Server && accessor.GetBlockEntity(pos) is BlockEntityGeodeDisplayStand stand)
        {
            if (slot.Empty) stand.TryTake(slot);
            else stand.TryInsert(slot);
        }
        return true;
    }

    private Cuboidf[] WithHolder(Cuboidf[] boxes, IBlockAccessor accessor, BlockPos pos)
    {
        if (boxes == null) return Array.Empty<Cuboidf>();
        var stand = accessor.GetBlockEntity(pos) as BlockEntityGeodeDisplayStand;
        var result = new Cuboidf[boxes.Length + 1];
        boxes.CopyTo(result, 0);
        result[boxes.Length] = GeodeDisplayMotion.HolderBounds(stand?.HasHalf == true, stand?.SmallHalf == true, stand?.TiltDegrees ?? GeodeDisplayMotion.DefaultAngle);
        // Rotate the horizontal extents with the visible model. Cuboid collision boxes
        // remain axis-aligned, so rotated corners are enclosed by their bounding box.
        float angle = Shape.rotateY * MathF.PI / 180f;
        if (Shape.rotateY != 0)
            for (int i = 0; i < result.Length; i++) result[i] = RotateBounds(result[i], angle);
        return result;
    }

    private static Cuboidf RotateBounds(Cuboidf box, float angle)
    {
        float c = MathF.Cos(angle), s = MathF.Sin(angle);
        float x = (box.X1 + box.X2) * .5f - .5f;
        float z = (box.Z1 + box.Z2) * .5f - .5f;
        float rx = .5f + c * x + s * z;
        float rz = .5f - s * x + c * z;
        float hx = (box.X2 - box.X1) * .5f;
        float hz = (box.Z2 - box.Z1) * .5f;
        float ex = MathF.Abs(c) * hx + MathF.Abs(s) * hz;
        float ez = MathF.Abs(s) * hx + MathF.Abs(c) * hz;
        return new Cuboidf(rx - ex, box.Y1, rz - ez, rx + ex, box.Y2, rz + ez);
    }

    public override Cuboidf[] GetSelectionBoxes(IBlockAccessor accessor, BlockPos pos) =>
        WithHolder(base.GetSelectionBoxes(accessor,pos),accessor,pos);
    public override Cuboidf[] GetCollisionBoxes(IBlockAccessor accessor, BlockPos pos) =>
        WithHolder(base.GetCollisionBoxes(accessor,pos),accessor,pos);
}
