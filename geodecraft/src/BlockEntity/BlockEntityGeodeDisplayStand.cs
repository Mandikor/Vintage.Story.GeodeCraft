using System;
using System.Collections.Generic;
using System.Text;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;

namespace geodecraft.src;

public sealed class BlockEntityGeodeDisplayStand : BlockEntity
{
    private const string StackKey = "displayedGeode";
    private const string TiltKey = "displayTiltDegrees";
    private int tiltDegrees = GeodeDisplayMotion.DefaultAngle;
    public int TiltDegrees => tiltDegrees;
    private ItemStack? half;
    private sealed record Cradle(Shape Fixed, Shape Moving);
    private Cradle? largeCradle, smallCradle;
    private long? glintListener;
    private long nextGlintAt;
    public static bool IsHalf(ItemStack? stack) => stack?.Block is BlockGeodeHalf && stack.Block.Code.Domain == "geodecraft";
    public bool HasHalf => IsHalf(half);
    public bool SmallHalf => HasHalf && half!.Block.Variant["size"] == "small";

    public override void Initialize(ICoreAPI api)
    {
        base.Initialize(api);
        if (api is not ICoreClientAPI capi) return;
        largeCradle = LoadCradle(capi, "large");
        smallCradle = LoadCradle(capi, "small");
        UpdateGlints();
    }

    private static Cradle? LoadCradle(ICoreClientAPI api, string size)
    {
        string key = "geodecraft:display-cradle-tilt-" + size;
        if (api.ObjectCache.TryGetValue(key, out var cached) && cached is Cradle cradle) return cradle;
        var location = new AssetLocation("geodecraft:shapes/block/geodedisplaystand-cradle-" + size + ".json");
        var fixedShape = Shape.TryGet(api, location);
        var movingShape = Shape.TryGet(api, location);
        if (fixedShape == null || movingShape == null) return null;
        static bool IsFixed(ShapeElement e) => e.Name != null && (e.Name.StartsWith("mount-", StringComparison.Ordinal) || e.Name.StartsWith("hinge-", StringComparison.Ordinal));
        fixedShape.Elements = Array.FindAll(fixedShape.Elements, IsFixed);
        movingShape.Elements = Array.FindAll(movingShape.Elements, e => !IsFixed(e));
        fixedShape.ResolveReferences(api.Logger, key + "-fixed");
        movingShape.ResolveReferences(api.Logger, key + "-moving");
        cradle = new Cradle(fixedShape, movingShape);
        api.ObjectCache[key] = cradle;
        return cradle;
    }

    public bool TryStepTilt()
    {
        if (Api?.Side != EnumAppSide.Server || Api.World.BlockAccessor.GetBlockEntity(Pos) != this) return false;
        tiltDegrees = GeodeDisplayMotion.Next(tiltDegrees);
        MarkDirty(true);
        return true;
    }

    public bool TryInsert(ItemSlot slot)
    {
        if (Api?.Side != EnumAppSide.Server || half != null || !IsHalf(slot.Itemstack) ||
            Api.World.BlockAccessor.GetBlockEntity(Pos) != this) return false;
        half = slot.TakeOut(1);
        if (half == null) return false;
        slot.MarkDirty();
        MarkDirty(true);
        return true;
    }

    public bool TryTake(ItemSlot slot)
    {
        if (Api?.Side != EnumAppSide.Server || !slot.Empty || !HasHalf ||
            Api.World.BlockAccessor.GetBlockEntity(Pos) != this) return false;
        slot.Itemstack = half;
        half = null;
        slot.MarkDirty();
        MarkDirty(true);
        return true;
    }

    public override void OnBlockBroken(IPlayer byPlayer = null!)
    {
        if (Api?.Side == EnumAppSide.Server && half != null)
        {
            var drop = half;
            half = null;
            if (drop.Collectible != null) Api.World.SpawnItemEntity(drop, Pos.ToVec3d().Add(.5, 1, .5));
        }
        base.OnBlockBroken(byPlayer);
    }

    public override void ToTreeAttributes(ITreeAttribute tree)
    {
        base.ToTreeAttributes(tree);
        tree.SetInt(TiltKey, tiltDegrees);
        if (half != null) tree.SetItemstack(StackKey, half);
        else tree.RemoveAttribute(StackKey);
    }

    public override void FromTreeAttributes(ITreeAttribute tree, IWorldAccessor resolver)
    {
        base.FromTreeAttributes(tree, resolver);
        tiltDegrees = GeodeDisplayMotion.Normalize(tree.GetInt(TiltKey, GeodeDisplayMotion.DefaultAngle));
        var loaded = tree.GetItemstack(StackKey);
        loaded?.ResolveBlockOrItem(resolver);
        half = IsHalf(loaded) ? loaded : null;
        if (half != null) half.StackSize = 1;
        UpdateGlints();
        if (Api?.Side == EnumAppSide.Client) Api.World.BlockAccessor.MarkBlockDirty(Pos);
    }

    public override void OnStoreCollectibleMappings(Dictionary<int, AssetLocation> blockIds, Dictionary<int, AssetLocation> itemIds)
    {
        base.OnStoreCollectibleMappings(blockIds, itemIds);
        if (half?.Block?.Code is AssetLocation code) blockIds[half.Id] = code;
    }

    public override void OnLoadCollectibleMappings(IWorldAccessor resolver, Dictionary<int, AssetLocation> blockIds,
        Dictionary<int, AssetLocation> itemIds, int schematicSeed, bool resolveImports)
    {
        base.OnLoadCollectibleMappings(resolver, blockIds, itemIds, schematicSeed, resolveImports);
        if (half != null && !half.FixMapping(blockIds,itemIds,resolver)) half=null;
    }

    // Same actual surface mesh as a hand-held/placed half, including polish.
    public override bool OnTesselation(ITerrainMeshPool pool, ITesselatorAPI tess)
    {
        if (Api is ICoreClientAPI capi)
        {
            var stored = half;
            bool small = stored?.Block?.Variant["size"] == "small";
            var cradle = small ? smallCradle : largeCradle;
            int angle = tiltDegrees;
            float yaw = Block.Shape.rotateY * MathF.PI / 180f;
            if (cradle != null)
            {
                tess.TesselateShape(Block, cradle.Fixed, out var fixedHolder, Block.Shape.RotateXYZCopy);
                if (fixedHolder != null) pool.AddMeshData(fixedHolder);
                tess.TesselateShape(Block, cradle.Moving, out var movingHolder, new Vec3f(0,0,0));
                if (movingHolder != null)
                {
                    GeodeDisplayMotion.TransformCradle(movingHolder, small, angle, yaw);
                    pool.AddMeshData(movingHolder);
                }
            }
            if (IsHalf(stored))
            {
                var mesh=GeodeSurfaceMeshes.Build(capi,tess,stored!);
                if (mesh!=null)
                {
                    GeodeDisplayMotion.TransformSpecimen(mesh, small, angle, yaw);
                    pool.AddMeshData(mesh);
                }
            }
        }
        return base.OnTesselation(pool,tess);
    }

    private void UpdateGlints()
    {
        if (Api is not ICoreClientAPI capi) return;
        bool polished=HasHalf && GeodeFinishProgress.Read(half).Stage==GeodeSurfaceStage.Polished;
        if (polished && glintListener==null)
        {
            nextGlintAt=capi.World.ElapsedMilliseconds+capi.World.Rand.Next(1000,4000);
            glintListener=RegisterGameTickListener(TickGlint,250);
        }
        else if (!polished && glintListener.HasValue)
        {
            UnregisterGameTickListener(glintListener.Value);
            glintListener=null;
        }
    }

    private void TickGlint(float dt)
    {
        if (Api is not ICoreClientAPI capi || half?.Block is not BlockGeodeHalf block ||
            GeodeFinishProgress.Read(half).Stage!=GeodeSurfaceStage.Polished ||
            capi.World.ElapsedMilliseconds<nextGlintAt) return;
        bool small=SmallHalf;
        nextGlintAt=capi.World.ElapsedMilliseconds+(small?capi.World.Rand.Next(4000,8000):capi.World.Rand.Next(2500,5500));
        if (capi.World.Player?.Entity is not {} player || player.Pos.Dimension!=Pos.dimension ||
            player.Pos.XYZ.DistanceTo(Pos.ToVec3d())>16) return;
        if (GeodeSurfaceMeshes.GetShape(capi,block,GeodeSurfaceStage.Polished) is not {} shape) return;
        var p=GeodeSurfaceGlints.Sample(shape,capi.World.Rand.NextDouble(),capi.World.Rand.NextDouble(),capi.World.Rand.NextDouble());
        if (p==null) return;
        var local=GeodeDisplayMotion.TransformPoint(p, small, tiltDegrees, Block.Shape.rotateY*MathF.PI/180f);
        var position=Pos.ToVec3d().Add(local.X,local.Y,local.Z);
        if (GeodeSurfaceGlints.HasIllumination(capi,Pos,position))
            capi.World.SpawnParticles(GeodeSurfaceGlints.CreateParticle(position,small));
    }

    public override void OnBlockRemoved(){base.OnBlockRemoved();glintListener=null;}
    public override void OnBlockUnloaded(){base.OnBlockUnloaded();glintListener=null;}

    public override void GetBlockInfo(IPlayer forPlayer, StringBuilder dsc)
    {
        base.GetBlockInfo(forPlayer,dsc);
        dsc.AppendLine(Lang.Get("geodecraft:displaystand-angle", tiltDegrees));
        dsc.AppendLine(Lang.Get("geodecraft:displaystand-wrench"));
        if (!HasHalf) { dsc.AppendLine(Lang.Get("geodecraft:displaystand-empty")); return; }
        dsc.AppendLine(Lang.Get("geodecraft:displaystand-mounted",half!.GetName()));
        GeodeFinishProgress.AppendInfo(dsc,half);
        dsc.AppendLine(Lang.Get("geodecraft:displaystand-take"));
    }
}
