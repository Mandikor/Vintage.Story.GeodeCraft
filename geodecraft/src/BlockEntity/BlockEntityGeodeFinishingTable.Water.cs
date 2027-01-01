using System;
using System.Text;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;

namespace geodecraft.src;

public sealed partial class BlockEntityGeodeFinishingTable
{
    public const double WaterCapacityLitres = 10.0;
    public const double WaterFlowLitresPerSecond = 0.025;
    private double waterLitres;
    private bool tapOpen;
    private long waterTickAt;
    private Shape? waterSurface;

    public double WaterLitres => waterLitres;
    public bool TapOpen => tapOpen;
    public bool WaterFlowing => tapOpen && waterLitres > 0;
    private int WaterLevel => Math.Clamp((int)Math.Ceiling(waterLitres * 2 - 1e-8), 0, 20);

    public static bool IsWaterContainer(ItemStack? stack) =>
        stack?.Collectible is ILiquidSource source && source.AllowHeldLiquidTransfer;

    private static bool IsWater(ItemStack? content)
    {
        var code = content?.Collectible?.Code;
        return code?.Domain == "game" && code.Path is "waterportion" or "saltwaterportion" or "boilingwaterportion";
    }

    private void InitializeWater(ICoreAPI api)
    {
        waterTickAt = api.World.ElapsedMilliseconds;
        if (api.Side == EnumAppSide.Server)
        {
            RegisterGameTickListener(TickWater, 1000);
            return;
        }
        if (api is not ICoreClientAPI capi) return;
        const string key = "geodecraft:finishing-reservoir-water";
        if (!capi.ObjectCache.TryGetValue(key, out var cached) || cached is not Shape shape)
        {
            var loaded = Shape.TryGet(capi, new AssetLocation("geodecraft:shapes/block/geodefinishingwater.json"));
            if (loaded != null)
            {
                loaded.ResolveReferences(capi.Logger, key);
                capi.ObjectCache[key] = loaded;
                waterSurface = loaded;
            }
        }
        else waterSurface = shape;
        RegisterGameTickListener(EmitWaterDrops, 100);
    }

    // One container is changed, not the entire stack. Water is removed before
    // crediting the reservoir, and only whole source-liquid portions transfer.
    public bool TryFillWater(ItemSlot slot, IPlayer? player)
    {
        if (Api?.Side != EnumAppSide.Server || slot.Empty ||
            Api.World.BlockAccessor.GetBlockEntity(Pos) != this ||
            slot.Itemstack.Collectible is not ILiquidSource source || !source.AllowHeldLiquidTransfer ||
            (slot.StackSize > 1 && player?.Entity == null)) return false;

        UpdateWater(Api.World.ElapsedMilliseconds);
        var original = slot.Itemstack;
        var working = original.Clone();
        working.StackSize = 1;
        var content = source.GetContent(working);
        if (!IsWater(content) || content!.StackSize <= 0) return false;
        var props = BlockLiquidContainerBase.GetContainableProps(content);
        if (props == null || props.ItemsPerLitre <= 0) return false;

        int requested = Math.Min(content.StackSize,
            (int)Math.Floor((WaterCapacityLitres - waterLitres) * props.ItemsPerLitre + 1e-7));
        if (requested <= 0) return false;
        var moved = source.TryTakeContent(working, requested);
        if (moved == null || !IsWater(moved) || moved.StackSize <= 0 || moved.StackSize > requested) return false;

        if (original.StackSize == 1) slot.Itemstack = working;
        else
        {
            slot.TakeOut(1);
            if (!player!.InventoryManager.TryGiveItemstack(working, true) && working.StackSize > 0)
                Api.World.SpawnItemEntity(working, player.Entity.Pos.XYZ);
        }
        slot.MarkDirty();
        waterLitres = Math.Min(WaterCapacityLitres, waterLitres + moved.StackSize / (double)props.ItemsPerLitre);
        MarkDirty(true);
        return true;
    }

    public bool TryToggleTap()
    {
        if (Api?.Side != EnumAppSide.Server || Api.World.BlockAccessor.GetBlockEntity(Pos) != this) return false;
        UpdateWater(Api.World.ElapsedMilliseconds);
        tapOpen = !tapOpen;
        MarkDirty(true);
        return true;
    }

    private void TickWater(float dt) => UpdateWater(Api.World.ElapsedMilliseconds);

    private void UpdateWater(long now)
    {
        long elapsed = Math.Max(0, now - waterTickAt);
        waterTickAt = now;
        if (!WaterFlowing || elapsed == 0) return;
        var previousStage = GeodeFinishProgress.Read(half).Stage;
        // Work only during the part of this interval when water was available.
        if (WetGrinding && Api?.Side == EnumAppSide.Server)
            GeodePadWear.Work(pad, half, Math.Min(elapsed / 1000.0, waterLitres / WaterFlowLitresPerSecond) * WorkSpeedMultiplier);
        int previousLevel = WaterLevel;
        waterLitres = Math.Max(0, waterLitres - elapsed * WaterFlowLitresPerSecond / 1000.0);
        if (waterLitres < 1e-8) waterLitres = 0;
        // Update the amount for the tooltip, but only rebuild terrain mesh
        // at half-litre boundaries, including empty.
        MarkDirty(previousLevel != WaterLevel || previousStage != GeodeFinishProgress.Read(half).Stage);
    }

    private void SaveWater(ITreeAttribute tree)
    {
        tree.SetDouble("finishingWaterLitres", waterLitres);
        tree.SetBool("finishingTapOpen", tapOpen);
    }

    private void LoadWater(ITreeAttribute tree)
    {
        double saved = tree.GetDouble("finishingWaterLitres");
        waterLitres = double.IsFinite(saved) ? Math.Clamp(saved, 0, WaterCapacityLitres) : 0;
        tapOpen = tree.GetBool("finishingTapOpen");
        waterTickAt = Api?.World.ElapsedMilliseconds ?? 0;
    }

    private void DescribeWater(StringBuilder dsc)
    {
        dsc.AppendLine(Lang.Get("geodecraft:finishing-water-level", waterLitres.ToString("0.00")));
        dsc.AppendLine(Lang.Get(tapOpen ? "geodecraft:finishing-tap-open" : "geodecraft:finishing-tap-closed"));
        if (waterLitres < WaterCapacityLitres) dsc.AppendLine(Lang.Get("geodecraft:finishing-water-fill"));
    }

    private void TesselateWater(ITerrainMeshPool pool, ITesselatorAPI tess)
    {
        int level = WaterLevel;
        if (level == 0 || waterSurface == null) return;
        tess.TesselateShape(Block, waterSurface, out var mesh, Block.Shape.RotateXYZCopy);
        if (mesh == null) return;
        // Full water surface in the bucket sits at 21.3 model units.
        // Empty floor is at 16.564. The three strips fit the octagonal interior.
        mesh.Translate(0, (float)((level / 20.0 - 1) * 4.65 / 16), 0);
        pool.AddMeshData(mesh);
    }

    private void EmitWaterDrops(float dt)
    {
        if (!WaterFlowing || Api is not ICoreClientAPI capi ||
            capi.World.Player?.Entity is not { } player || player.Pos.Dimension != Pos.dimension ||
            player.Pos.XYZ.DistanceTo(Pos.ToVec3d()) > 32) return;

        // Transform the outlet from the model's north orientation to the
        // actual table orientation, just as the arm and platter are transformed.
        double x = 14.45 / 16 - 0.5, z = 6.35 / 16 - 0.5;
        (x, z) = Block.Variant["side"] switch
        {
            "east" => (-z, x),
            "south" => (-x, -z),
            "west" => (z, -x),
            _ => (x, z)
        };
        var outlet = Pos.ToVec3d().Add(0.5 + x, 16.15 / 16, 0.5 + z);
        var drops = new SimpleParticleProperties(2, 3,
            ColorUtil.ToRgba(205, 115, 165, 215),
            outlet.AddCopy(-0.011, -0.003, -0.011), outlet.AddCopy(0.011, 0.002, 0.011),
            new Vec3f(-0.035f, -0.6f, -0.035f), new Vec3f(0.035f, -0.3f, 0.035f),
            0.18f, 1f, 0.10f, 0.16f, EnumParticleModel.Cube)
        {
            Bounciness = 0,
            OpacityEvolve = EvolvingNatFloat.create(EnumTransformFunction.LINEAR, -180f)
        };
        capi.World.SpawnParticles(drops);
    }
}