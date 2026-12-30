using System;
using System.Collections.Generic;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;

namespace geodecraft.src;

public sealed partial class BlockEntityGeodeFinishingTable
{
    private const string HalfKey = "finishingHalf";
    private const string ClampKey = "finishingClamped";
    private ItemStack? half;
    private bool clamped;
    private long busyUntil;
    private readonly Dictionary<string, Shape> insertShapes = new(StringComparer.Ordinal);

    public bool HasHalf => IsHalf(half);
    public bool SmallHalf => half?.Block?.Variant["size"] == "small";
    public bool Clamped => clamped;
    public bool Busy => Api?.Side == EnumAppSide.Server && Api.World.ElapsedMilliseconds < busyUntil;
    public static bool IsHalf(ItemStack? value) => value?.Block is BlockGeodeHalf && value.Block.Code.Domain == "geodecraft";

    public bool TryInsertHalf(ItemSlot slot)
    {
        if (Api?.Side != EnumAppSide.Server || !HasPad || half != null || clamped || Busy || DriveBusy || slot.Empty || !IsHalf(slot.Itemstack) ||
            Api.World.BlockAccessor.GetBlockEntity(Pos) != this) return false;
        var taken = slot.TakeOut(1);
        if (taken == null) return false;
        half = taken;
        slot.MarkDirty();
        MarkDirty(true);
        return true;
    }

    public bool TryTakeHalf(ItemSlot slot)
    {
        if (Api?.Side != EnumAppSide.Server || !slot.Empty || !HasHalf || clamped || Busy || DriveBusy ||
            Api.World.BlockAccessor.GetBlockEntity(Pos) != this) return false;
        var taken = half;
        half = null;
        slot.Itemstack = taken;
        slot.MarkDirty();
        MarkDirty(true);
        return true;
    }

    public bool TryToggleClamp()
    {
        if (Api?.Side != EnumAppSide.Server || !HasPad || !HasHalf || Busy || DriveBusy ||
            Api.World.BlockAccessor.GetBlockEntity(Pos) != this) return false;
        clamped = !clamped;
        busyUntil = Api.World.ElapsedMilliseconds + GeodeFinishingMotion.DurationMs;
        MarkDirty(true);
        return true;
    }

    private void SaveHalf(ITreeAttribute tree)
    {
        if (half != null) tree.SetItemstack(HalfKey, half);
        else tree.RemoveAttribute(HalfKey);
        tree.SetBool(ClampKey, clamped);
    }

    private void LoadHalf(ITreeAttribute tree, IWorldAccessor world)
    {
        bool oldTarget = clamped;
        var loaded = tree.GetItemstack(HalfKey);
        loaded?.ResolveBlockOrItem(world);
        half = IsHalf(loaded) ? loaded : null;
        if (half != null) half.StackSize = 1;
        clamped = HasHalf && HasPad && tree.GetBool(ClampKey);
        if (oldTarget != clamped) armRenderer?.SetState(clamped, SmallHalf, true);
        else armRenderer?.SetState(clamped, SmallHalf, false, onlyIfSizeChanged: true);
    }

    private void DropHalf()
    {
        if (Api?.Side != EnumAppSide.Server || half == null) return;
        var drop = half;
        half = null;
        clamped = false;
        busyUntil = 0;
        if (drop.Collectible != null) Api.World.SpawnItemEntity(drop, Pos.ToVec3d().Add(0.5, 1, 0.5));
    }

    private void TesselateHalf(ITerrainMeshPool pool, ITesselatorAPI tess)
    {
        var stack = half;
        if (Api is not ICoreClientAPI capi || !IsHalf(stack) || stack?.Block is not Block block) return;
        bool small = block.Variant["size"] == "small";
        string? grade = PadGrade(pad);
        if (driveRenderer == null && small && grade != null && insertShapes.TryGetValue(grade, out var insert))
        {
            tess.TesselateShape(Block, insert, out var insertMesh, Block.Shape.RotateXYZCopy);
            if (insertMesh != null) pool.AddMeshData(insertMesh);
        }
        var mesh = capi.TesselatorManager.GetDefaultBlockMesh(block)?.Clone();
        if (mesh == null) tess.TesselateBlock(block, out mesh);
        if (mesh == null) return;
        // Half meshes stand cut-face up at their native height. Rotate them about
        // that height's midpoint, then set the fracture face on the abrasive.
        float height = GeodeFinishingMotion.HalfHeight(small);
        mesh.Rotate(new Vec3f(0.5f, height / 2f, 0.5f), MathF.PI, 0, 0);
        mesh.Rotate(0, Block.Shape.rotateY * MathF.PI / 180f, 0);
        mesh.Translate(0, GeodeFinishingMotion.SurfaceY, 0);
        pool.AddMeshData(mesh);
    }
}
