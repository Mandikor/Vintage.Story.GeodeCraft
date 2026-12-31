using System;
using System.Text;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;

namespace geodecraft.src;

public sealed partial class BlockEntityGeodeFinishingTable
{
    private const int CrankTimeoutMs = 900;
    private string? crankOwner;
    private long lastCrankHeartbeat;
    private long coastUntil;
    private bool driveRunning;
    private readonly FinishingDriveMotion driveMotion = new();
    public bool DriveRunning => driveRunning;
    public bool CanTurn => !Busy && (!HasHalf || Clamped);
    public bool DriveBusy => driveRunning || (Api?.Side == EnumAppSide.Server && Api.World.ElapsedMilliseconds < coastUntil);
    public bool WetGrinding => driveRunning && AbrasiveContact;
    private bool AbrasiveContact => GeodePadWear.IsUsable(pad) && HasHalf && Clamped && WaterFlowing && GeodeFinishProgress.CanWork(half, PadGrade(pad));

    private void InitializeDrive(ICoreAPI api)
    {
        if (api.Side == EnumAppSide.Server)
        {
            // Held interaction is never resumed automatically after save/load.
            driveRunning = false;
            crankOwner = null;
            RegisterGameTickListener(TickCrank, 150);
        }
        else
        {
            driveMotion.SetRunning(driveRunning, api.World.ElapsedMilliseconds);
            RegisterGameTickListener(EmitWetAbrasion, 120);
            RegisterGameTickListener(UpdateFinishingSound, 50);
        }
    }

    public bool TryStartCrank(IPlayer player)
    {
        if (!ValidCranker(player) || (crankOwner != null && crankOwner != player.PlayerUID)) return false;
        crankOwner = player.PlayerUID;
        lastCrankHeartbeat = Api!.World.ElapsedMilliseconds;
        SetCrankRunning(true);
        return true;
    }

    public bool TryContinueCrank(IPlayer player)
    {
        if (crankOwner != player.PlayerUID) return false;
        if (!ValidCranker(player))
        {
            StopCrank(player.PlayerUID);
            return false;
        }
        lastCrankHeartbeat = Api!.World.ElapsedMilliseconds;
        return true;
    }

    private bool ValidCranker(IPlayer player) =>
        Api?.Side == EnumAppSide.Server && CanTurn &&
        Api.World.BlockAccessor.GetBlockEntity(Pos) == this &&
        player.Entity?.Alive == true && player.Entity.Pos.Dimension == Pos.dimension &&
        player.InventoryManager.ActiveHotbarSlot?.Empty == true &&
        player.Entity.Pos.XYZ.DistanceTo(Pos.ToVec3d().Add(0.5, 1, 0.5)) <= 6;

    public void StopCrank(string uid)
    {
        if (Api?.Side != EnumAppSide.Server || crankOwner != uid) return;
        crankOwner = null;
        SetCrankRunning(false);
    }

    private void TickCrank(float dt)
    {
        if (crankOwner == null || Api?.Side != EnumAppSide.Server) return;
        var player = Api.World.PlayerByUid(crankOwner);
        if (player == null || !ValidCranker(player) ||
            Api.World.ElapsedMilliseconds - lastCrankHeartbeat > CrankTimeoutMs)
            StopCrank(crankOwner);
    }

    private void SetCrankRunning(bool running)
    {
        if (driveRunning == running || Api == null) return;
        UpdateWater(Api.World.ElapsedMilliseconds);
        driveRunning = running;
        if (!running) coastUntil = Api.World.ElapsedMilliseconds + FinishingDriveMotion.CoastMs;
        MarkDirty(false);
    }

    private void SaveDrive(ITreeAttribute tree) => tree.SetBool("finishingCrankRunning", driveRunning);

    private void LoadDrive(ITreeAttribute tree)
    {
        // The serialized flag is for client synchronization, not persistence
        // of a live player's held interaction across server restarts.
        if (Api?.Side == EnumAppSide.Server) return;
        driveRunning = tree.GetBool("finishingCrankRunning");
        if (Api != null) driveMotion.SetRunning(driveRunning, Api.World.ElapsedMilliseconds);
    }

    private void DescribeDrive(StringBuilder dsc)
    {
        dsc.AppendLine(Lang.Get(HasHalf && !Clamped ? "geodecraft:finishing-crank-unclamped" :
            driveRunning ? "geodecraft:finishing-crank-running" : "geodecraft:finishing-crank-start"));
        if (HasHalf && Clamped && !WaterFlowing) dsc.AppendLine(Lang.Get("geodecraft:finishing-crank-wet"));
    }

    private void EmitWetAbrasion(float dt)
    {
        if (!WetGrinding || Api is not ICoreClientAPI capi ||
            capi.World.Player?.Entity is not { } player || player.Pos.Dimension != Pos.dimension ||
            player.Pos.XYZ.DistanceTo(Pos.ToVec3d()) > 32 ||
            driveMotion.Sample(capi.World.ElapsedMilliseconds).speed < 0.04) return;
        var grade = PadGrade(pad);
        if (grade == null) return;
        string? rock = half?.Block?.Variant?["rock"];
        var material = rock == null ? null : capi.World.GetBlock(new AssetLocation("game", "rock-" + rock));
        if (material == null || material.BlockId == 0) material = half?.Block;
        int flakes = grade == "polish" ? 0 : grade == "sand" ? 5 : grade == "quartz" ? 3 : 1;
        int slurry = grade == "polish" ? 3 : grade == "sand" ? 2 : grade == "quartz" ? 4 : 7;
        float chipSize = grade == "sand" ? 0.20f : grade == "quartz" ? 0.12f : 0.075f;
        double radius = SmallHalf ? 0.14 : 0.36;
        for (int i = 0; i < 2; i++)
        {
            double theta = capi.World.Rand.NextDouble() * Math.PI * 2;
            float x = (float)Math.Cos(theta), z = (float)Math.Sin(theta);
            var p = Pos.ToVec3d().Add(0.5 + radius * x, GeodeFinishingMotion.SurfaceY + 0.045, 0.5 + radius * z);
            var min = p.AddCopy(-0.02, 0, -0.02);
            var max = p.AddCopy(0.02, 0.02, 0.02);
            float vx = x * 0.55f - z * 0.40f, vz = z * 0.55f + x * 0.40f;
            var chips = new SimpleParticleProperties(flakes, flakes + 1, ColorUtil.ToRgba(255, 130, 125, 115),
                min, max, new Vec3f(vx - 0.17f, 0.18f, vz - 0.17f),
                new Vec3f(vx + 0.17f, 0.65f, vz + 0.17f), 0.40f, 0.8f,
                chipSize * 0.65f, chipSize, EnumParticleModel.Cube)
            {
                ColorByBlock = material, Bounciness = 0.05f,
                SizeEvolve = EvolvingNatFloat.create(EnumTransformFunction.LINEAR, -0.14f)
            };
            if (flakes > 0) capi.World.SpawnParticles(chips);
            var mist = new SimpleParticleProperties(slurry, slurry + 1, ColorUtil.ToRgba(190, 160, 155, 145),
                min, max, new Vec3f(vx - 0.15f, 0.12f, vz - 0.15f),
                new Vec3f(vx + 0.15f, 0.45f, vz + 0.15f), 0.32f, 0.55f,
                0.07f, 0.13f, EnumParticleModel.Quad)
            {
                ColorByBlock = material, Bounciness = 0,
                OpacityEvolve = EvolvingNatFloat.create(EnumTransformFunction.LINEAR, -540f)
            };
            capi.World.SpawnParticles(mist);
        }
    }
}