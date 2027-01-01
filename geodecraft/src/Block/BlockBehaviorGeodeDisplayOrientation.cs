using System;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;

namespace geodecraft.src;

// Keep the four existing cardinal block codes and add twelve intermediate directions.
public sealed class BlockBehaviorGeodeDisplayOrientation : BlockBehaviorHorizontalOrientable, ILookAwarePlacement
{
    private static readonly string[] Directions =
    {
        "south", "sse", "se", "ese", "east", "ene", "ne", "nne",
        "north", "nnw", "nw", "wnw", "west", "wsw", "sw", "ssw"
    };

    private static int Wrap(int step) => (step % 16 + 16) % 16;
    private static int Snap(double degrees) => Wrap((int)Math.Round(degrees / 22.5, MidpointRounding.AwayFromZero));
    public static string SideForPlayerOffset(double dx, double dz) =>
        Directions[Snap(Math.Atan2(-dx, -dz) * 180 / Math.PI)];

    public BlockBehaviorGeodeDisplayOrientation(Block block) : base(block) { }

    public new Block GetLookAwareBlockVariant(IPlayer byPlayer, ItemStack itemstack, BlockSelection blockSel)
    {
        if (byPlayer?.Entity == null || blockSel == null) return block;
        // Match native HorizontalOrientable's eye-to-hit calculation, but snap to 22.5 degrees.
        BlockPos hit = blockSel.DidOffset ? blockSel.Position.AddCopy(blockSel.Face.Opposite) : blockSel.Position;
        double dx = byPlayer.Entity.Pos.X + byPlayer.Entity.LocalEyePos.X - (hit.X + blockSel.HitPosition.X);
        double dz = byPlayer.Entity.Pos.Z + byPlayer.Entity.LocalEyePos.Z - (hit.Z + blockSel.HitPosition.Z);
        return byPlayer.Entity.World.BlockAccessor.GetBlock(block.CodeWithVariant("side", SideForPlayerOffset(dx, dz))) ?? block;
    }

    public override bool TryPlaceBlock(IWorldAccessor world, IPlayer byPlayer, ItemStack itemstack, BlockSelection blockSel,
        ref EnumHandling handling, ref string failureCode)
    {
        handling = EnumHandling.PreventSubsequent;
        Block variant = GetLookAwareBlockVariant(byPlayer, itemstack, blockSel);
        // Keep native multiblock, entity collision and land-claim placement checks.
        return variant.CanPlaceBlock(world, byPlayer, blockSel, ref failureCode)
            && variant.DoPlaceBlock(world, byPlayer, blockSel, itemstack);
    }

    public override AssetLocation GetRotatedBlockCode(int angle, ref EnumHandling handling)
    {
        handling = EnumHandling.PreventSubsequent;
        int step = Array.IndexOf(Directions, block.Variant["side"]);
        return block.CodeWithVariant("side", Directions[Wrap(step - Snap(angle))]);
    }

    public override AssetLocation GetHorizontallyFlippedBlockCode(EnumAxis axis, ref EnumHandling handling)
    {
        handling = EnumHandling.PreventSubsequent;
        int step = Array.IndexOf(Directions, block.Variant["side"]);
        return block.CodeWithVariant("side", Directions[Wrap(axis == EnumAxis.X ? -step : axis == EnumAxis.Z ? 8 - step : step)]);
    }
}
