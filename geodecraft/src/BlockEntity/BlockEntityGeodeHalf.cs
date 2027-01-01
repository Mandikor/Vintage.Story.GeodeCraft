using System.Collections.Generic;
using System.Text;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;

namespace geodecraft.src;

// The same half block code can be placed in the world with any surface
// state. Older placed halves without stored data still represent raw halves.
public sealed class BlockEntityGeodeHalf : BlockEntity
{
    private const string StackKey = "geodeHalf";
    private ItemStack? stored;
    private long? glintListener;
    private long nextGlintAt;

    public override void Initialize(ICoreAPI api)
    {
        base.Initialize(api);
        UpdateGlintListener();
    }

    private void UpdateGlintListener()
    {
        if (Api is not ICoreClientAPI capi) return;
        bool polished = GeodeFinishProgress.Read(stored).Stage == GeodeSurfaceStage.Polished;
        if (polished && !glintListener.HasValue)
        {
            nextGlintAt = capi.World.ElapsedMilliseconds + capi.World.Rand.Next(1000, 4000);
            glintListener = RegisterGameTickListener(TickGlint, 250);
        }
        else if (!polished && glintListener.HasValue)
        {
            UnregisterGameTickListener(glintListener.Value);
            glintListener = null;
        }
    }

    private void TickGlint(float dt)
    {
        if (Api is not ICoreClientAPI capi || Block is not BlockGeodeHalf block ||
            GeodeFinishProgress.Read(stored).Stage != GeodeSurfaceStage.Polished ||
            capi.World.ElapsedMilliseconds < nextGlintAt) return;

        bool small = block.Variant["size"] == "small";
        nextGlintAt = capi.World.ElapsedMilliseconds + (small
            ? capi.World.Rand.Next(4000, 8000) : capi.World.Rand.Next(2500, 5500));
        if (capi.World.Player?.Entity is not { } player ||
            player.Pos.Dimension != Pos.dimension ||
            player.Pos.XYZ.DistanceTo(Pos.ToVec3d()) > 16)
            return;

        if (GeodeSurfaceMeshes.GetShape(capi, block, GeodeSurfaceStage.Polished) is not { } shape) return;
        var point = GeodeSurfaceGlints.Sample(shape, capi.World.Rand.NextDouble(),
            capi.World.Rand.NextDouble(), capi.World.Rand.NextDouble());
        if (point == null) return;
        var position = Pos.ToVec3d().Add(point.X, point.Y, point.Z);
        if (!GeodeSurfaceGlints.HasIllumination(capi, Pos, position)) return;
        capi.World.SpawnParticles(GeodeSurfaceGlints.CreateParticle(position, small));
    }

    public override void OnBlockRemoved()
    {
        base.OnBlockRemoved();
        glintListener = null;
    }

    public override void OnBlockUnloaded()
    {
        base.OnBlockUnloaded();
        glintListener = null;
    }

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
        if (Api?.Side == EnumAppSide.Server) MarkDirty(true);
        UpdateGlintListener();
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
        var previousStage = GeodeFinishProgress.Read(stored).Stage;
        var next = tree.GetItemstack(StackKey);
        next?.ResolveBlockOrItem(resolver);
        stored = next?.Block?.Code == Block?.Code && next?.Block is BlockGeodeHalf ? next : null;
        if (stored != null) stored.StackSize = 1;
        UpdateGlintListener();
        if (Api?.Side == EnumAppSide.Client && previousStage != GeodeFinishProgress.Read(stored).Stage)
            Api.World.BlockAccessor.MarkBlockDirty(Pos);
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

    public override bool OnTesselation(ITerrainMeshPool pool, ITesselatorAPI tess)
    {
        if (Api is not ICoreClientAPI capi || Block is not BlockGeodeHalf)
            return base.OnTesselation(pool, tess);
        var mesh = GeodeSurfaceMeshes.Build(capi, tess, stored ?? new ItemStack(Block));
        if (mesh == null) return base.OnTesselation(pool, tess);
        pool.AddMeshData(mesh);
        base.OnTesselation(pool, tess);
        return true;
    }

    public override void GetBlockInfo(IPlayer forPlayer, StringBuilder dsc)
    {
        base.GetBlockInfo(forPlayer, dsc);
        GeodeFinishProgress.AppendInfo(dsc, GetStack());
    }
}