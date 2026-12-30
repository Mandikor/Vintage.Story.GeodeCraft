using Vintagestory.API.MathTools;

namespace geodecraft.src;

public static class FinishingTableLayout
{
    public static bool TryRightOffset(string? side, out int x, out int z)
    {
        (x, z) = side switch
        {
            "north" => (1, 0), "east" => (0, 1),
            "south" => (-1, 0), "west" => (0, -1), _ => (0, 0)
        };
        return x != 0 || z != 0;
    }

    public static BlockPos[] Footprint(BlockPos controller, int x, int z) => new[]
    {
        controller.Copy(), controller.AddCopy(x, 0, z),
        controller.AddCopy(0, 1, 0), controller.AddCopy(x, 1, z)
    };
}