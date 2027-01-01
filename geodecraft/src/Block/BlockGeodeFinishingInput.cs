using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;
using Vintagestory.GameContent.Mechanics;

namespace geodecraft.src;

// The actual mechanical node is in the right-hand base cell. Retain the
// native multiblock proxy so interactions, hitboxes and drops still forward
// to the left-hand controller, including for previously placed stations.
public sealed class BlockGeodeFinishingInput : BlockMultiblock, IMechanicalPowerBlock
{
    public BlockFacing? Rear => Offset.X switch
    {
        1 when Offset.Z == 0 => BlockFacing.NORTH,
        -1 when Offset.Z == 0 => BlockFacing.SOUTH,
        0 when Offset.Z == 1 => BlockFacing.EAST,
        0 when Offset.Z == -1 => BlockFacing.WEST,
        _ => null
    };

    public static AssetLocation CodeFor(int x, int z) => new("geodecraft", $"geodefinishinginput-{Part(x)}-0-{Part(z)}");
    private static string Part(int value) => value < 0 ? $"n{-value}" : value > 0 ? $"p{value}" : "0";

    public bool HasMechPowerConnectorAt(IWorldAccessor world, BlockPos pos, BlockFacing face, BlockMPBase forBlock) => face == Rear;
    public MechanicalNetwork? GetNetwork(IWorldAccessor world, BlockPos pos) =>
        world.BlockAccessor.GetBlockEntity(pos)?.GetBehavior<FinishingMechanicalConsumer>()?.Network;
    public void DidConnectAt(IWorldAccessor world, BlockPos pos, BlockFacing face) { }

    public override AssetLocation GetRotatedBlockCode(int angle)
    {
        var (x, z) = ((angle / 90 % 4 + 4) % 4) switch
        {
            1 => (-Offset.Z, Offset.X), 2 => (-Offset.X, -Offset.Z), 3 => (Offset.Z, -Offset.X), _ => (Offset.X, Offset.Z)
        };
        return CodeFor(x, z);
    }
}