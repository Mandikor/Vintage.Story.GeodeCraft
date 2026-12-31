using System;
using System.Collections.Generic;
using System.Text;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Datastructures;

namespace geodecraft.src;

public sealed partial class BlockEntityGeodeFinishingTable : BlockEntity
{
    private const string PadKey = "grindingPad";
    private const string PadPrefix = "geodegrindingpad-";
    private ItemStack? pad;
    private readonly Dictionary<string, Shape> padShapes = new(StringComparer.Ordinal);

    public bool HasPad => PadGrade(pad) != null;

    public static string? PadGrade(ItemStack? stack)
    {
        var code = stack?.Item?.Code;
        if (code?.Domain != "geodecraft" || !code.Path.StartsWith(PadPrefix, StringComparison.Ordinal)) return null;
        string grade = code.Path[PadPrefix.Length..];
        return grade is "sand" or "quartz" or "flint" or "polish" ? grade : null;
    }

    public override void Initialize(ICoreAPI api)
    {
        base.Initialize(api);
        InitializeWater(api);
        InitializeDrive(api);
        if (api is not ICoreClientAPI capi) return;
        foreach (string grade in new[] { "sand", "quartz", "flint", "polish" })
        {
            string key = "geodecraft:mounted-grinding-pad-" + grade;
            if (!capi.ObjectCache.TryGetValue(key, out var cached) || cached is not Shape shape)
            {
                var loaded = Shape.TryGet(capi, new AssetLocation("geodecraft:shapes/block/geodefinishingpad-" + grade + ".json"));
                if (loaded == null) continue;
                loaded.ResolveReferences(capi.Logger, key);
                capi.ObjectCache[key] = shape = loaded;
            }
            padShapes[grade] = shape;
            var insert = Shape.TryGet(capi, new AssetLocation("geodecraft:shapes/block/geodefinishinginsert-" + grade + ".json"));
            if (insert != null) { insert.ResolveReferences(capi.Logger, "geodecraft:small-insert-" + grade); insertShapes[grade] = insert; }
        }
        PrepareArm(capi);
    }

    public bool TryInsert(ItemSlot slot)
    {
        if (Api?.Side != EnumAppSide.Server || pad != null || HasHalf || clamped || Busy || DriveBusy || slot.Empty || PadGrade(slot.Itemstack) == null ||
            Api.World.BlockAccessor.GetBlockEntity(Pos) != this) return false;
        // Take exactly one sheet assembly, preserving all item attributes for future wear.
        var taken = slot.TakeOut(1);
        if (taken == null) return false;
        pad = taken;
        slot.MarkDirty();
        MarkDirty(true);
        return true;
    }

    public bool TryTake(ItemSlot slot)
    {
        if (Api?.Side != EnumAppSide.Server || !slot.Empty || HasHalf || clamped || Busy || DriveBusy || PadGrade(pad) == null ||
            Api.World.BlockAccessor.GetBlockEntity(Pos) != this) return false;
        var taken = pad;
        pad = null;
        // A completely worn pad remains visible until deliberately removed.
        // Pulling it off destroys the spent backing instead of making trash.
        if (GeodePadWear.IsUsable(taken)) slot.Itemstack = taken;
        else Api.World.PlaySoundAt(new AssetLocation("game:sounds/effect/clothrip.ogg"),
            Pos, 0.5, null, true, 12, 1.7f);
        slot.MarkDirty();
        MarkDirty(true);
        return true;
    }

    public override void ToTreeAttributes(ITreeAttribute tree)
    {
        base.ToTreeAttributes(tree);
        if (pad != null) tree.SetItemstack(PadKey, pad);
        else tree.RemoveAttribute(PadKey);
        SaveHalf(tree);
        SaveWater(tree);
        SaveDrive(tree);
    }

    public override void FromTreeAttributes(ITreeAttribute tree, IWorldAccessor resolver)
    {
        base.FromTreeAttributes(tree, resolver);
        var loaded = tree.GetItemstack(PadKey);
        loaded?.ResolveBlockOrItem(resolver);
        pad = PadGrade(loaded) != null ? loaded : null;
        if (pad != null) pad.StackSize = 1;
        LoadHalf(tree, resolver);
        LoadWater(tree);
        LoadDrive(tree);
    }

    public override void OnStoreCollectibleMappings(Dictionary<int, AssetLocation> blockIds, Dictionary<int, AssetLocation> itemIds)
    {
        base.OnStoreCollectibleMappings(blockIds, itemIds);
        if (pad?.Item?.Code is AssetLocation code) itemIds[pad.Id] = code;
        if (half?.Block?.Code is AssetLocation halfCode) blockIds[half.Id] = halfCode;
    }

    public override void OnLoadCollectibleMappings(IWorldAccessor resolver, Dictionary<int, AssetLocation> blockIds,
        Dictionary<int, AssetLocation> itemIds, int schematicSeed, bool resolveImports)
    {
        base.OnLoadCollectibleMappings(resolver, blockIds, itemIds, schematicSeed, resolveImports);
        if (pad != null && !pad.FixMapping(blockIds, itemIds, resolver)) pad = null;
        if (half != null && !half.FixMapping(blockIds, itemIds, resolver)) { half = null; clamped = false; }
    }

    public override void OnBlockBroken(IPlayer byPlayer = null!)
    {
        if (Api?.Side == EnumAppSide.Server && pad != null)
        {
            var drop = pad;
            pad = null;
            if (drop.Collectible != null && GeodePadWear.IsUsable(drop)) Api.World.SpawnItemEntity(drop, Pos.ToVec3d().Add(0.5, 1, 0.5));
        }
        DropHalf();
        base.OnBlockBroken(byPlayer);
    }

    public override void GetBlockInfo(IPlayer forPlayer, StringBuilder dsc)
    {
        base.GetBlockInfo(forPlayer, dsc);
        DescribeWater(dsc);
        DescribeDrive(dsc);
        var mounted = pad;
        if (PadGrade(mounted) == null)
        {
            dsc.AppendLine(Lang.Get("geodecraft:finishing-pad-empty"));
            dsc.AppendLine(Lang.Get("geodecraft:finishing-pad-place"));
        }
        else
        {
            dsc.AppendLine(Lang.Get("geodecraft:finishing-pad-mounted", mounted!.GetName()));
            GeodePadWear.AppendInfo(dsc, mounted);
            if (!HasHalf)
            {
                dsc.AppendLine(Lang.Get("geodecraft:finishing-pad-remove"));
                dsc.AppendLine(Lang.Get("geodecraft:finishing-half-empty"));
            }
            else
            {
                dsc.AppendLine(Lang.Get("geodecraft:finishing-half-mounted", half!.GetName()));
                GeodeFinishProgress.AppendInfo(dsc, half, PadGrade(pad));
                dsc.AppendLine(Lang.Get(clamped ? "geodecraft:finishing-arm-unlock" : "geodecraft:finishing-arm-lock"));
                if (!clamped) dsc.AppendLine(Lang.Get("geodecraft:finishing-half-remove"));
            }
        }
    }

    public override bool OnTesselation(ITerrainMeshPool pool, ITesselatorAPI tess)
    {
        string? grade = PadGrade(pad);
        if (driveRenderer == null && grade != null && padShapes.TryGetValue(grade, out var shape))
        {
            // Use the station's block atlas textures: terrain meshes never use the item atlas.
            tess.TesselateShape(Block, shape, out var mesh, Block.Shape.RotateXYZCopy);
            if (mesh != null) pool.AddMeshData(mesh);
        }
        TesselateHalf(pool, tess);
        TesselateWater(pool, tess);
        bool custom = TesselateStationWithoutArm(pool, tess);
        return base.OnTesselation(pool, tess) || custom;
    }
}
