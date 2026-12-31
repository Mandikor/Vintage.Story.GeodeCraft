using System.Collections.Generic;
using System.Text;
using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;

namespace geodecraft.src;

// The same half block code can be placed in the world with any surface
// state. Older placed halves without stored data still represent raw halves.
public sealed class BlockEntityGeodeHalf : BlockEntity
{
    private const string StackKey = "geodeHalf";
    private ItemStack? stored;

    public ItemStack GetStack()
    {
        var result = stored?.Clone() ?? new ItemStack(Block);
        result.StackSize = 1;
        return result;
    }

    public override void OnBlockPlaced(ItemStack byItemStack = null!)
    {
        base.OnBlockPlaced(byItemStack);
        stored = byItemStack?.Block?.Code == Block.Code ? byItemStack.Clone() : new ItemStack(Block);
        stored.StackSize = 1;
        if (Api?.Side == EnumAppSide.Server) MarkDirty(false);
    }

    public override void ToTreeAttributes(ITreeAttribute tree)
    {
        base.ToTreeAttributes(tree);
        if (stored != null) tree.SetItemstack(StackKey, stored);
        else tree.RemoveAttribute(StackKey);
    }

    public override void FromTreeAttributes(ITreeAttribute tree, IWorldAccessor resolver)
    {
        base.FromTreeAttributes(tree, resolver);
        var next = tree.GetItemstack(StackKey);
        next?.ResolveBlockOrItem(resolver);
        stored = next?.Block?.Code == Block?.Code && next?.Block is BlockGeodeHalf ? next : null;
        if (stored != null) stored.StackSize = 1;
    }

    public override void OnStoreCollectibleMappings(Dictionary<int, AssetLocation> blockIds, Dictionary<int, AssetLocation> itemIds)
    {
        base.OnStoreCollectibleMappings(blockIds, itemIds);
        if (stored?.Block?.Code is AssetLocation code) blockIds[stored.Id] = code;
    }

    public override void OnLoadCollectibleMappings(IWorldAccessor resolver, Dictionary<int, AssetLocation> blockIds,
        Dictionary<int, AssetLocation> itemIds, int schematicSeed, bool resolveImports)
    {
        base.OnLoadCollectibleMappings(resolver, blockIds, itemIds, schematicSeed, resolveImports);
        if (stored != null && !stored.FixMapping(blockIds, itemIds, resolver)) stored = null;
    }

    public override void GetBlockInfo(IPlayer forPlayer, StringBuilder dsc)
    {
        base.GetBlockInfo(forPlayer, dsc);
        GeodeFinishProgress.AppendInfo(dsc, GetStack());
    }
}