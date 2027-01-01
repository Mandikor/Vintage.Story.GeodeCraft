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
    private const int CrankTimeoutMs = 900;
    private string? crankOwner;
    private long lastCrankHeartbeat;
    private long coastUntil;
    private bool driveRunning;
    private bool mechanicalRunning;
    private double mechanicalWorkMultiplier;
    private long nextMechanicalConnectAttempt;
    public bool MechanicalRunning => mechanicalRunning;
    public double WorkSpeedMultiplier => mechanicalRunning ? mechanicalWorkMultiplier : 1;

    private FinishingMechanicalConsumer? MechanicalInput()
    {
        if (Api == null || !FinishingTableLayout.TryRightOffset(Block.Variant["side"], out int x, out int z)) return null;
        var pos = Pos.AddCopy(x, 0, z);
        var accessor = Api.World.BlockAccessor;
        if (accessor.GetBlock(pos) is not BlockGeodeFinishingInput input || input.Offset.X != x || input.Offset.Z != z) return null;
        return accessor.GetBlockEntity(pos)?.GetBehavior<FinishingMechanicalConsumer>();
    }

    // Upgrade only this station's exact native proxy, never replace unrelated blocks.
    // Called after placement and periodically on the server for older saved tables.
    public void EnsureMechanicalInput()
    {
        if (Api?.Side != EnumAppSide.Server || Api.World.BlockAccessor.GetBlockEntity(Pos) != this ||
            !FinishingTableLayout.TryRightOffset(Block.Variant["side"], out int x, out int z)) return;
        var accessor = Api.World.BlockAccessor;
        var pos = Pos.AddCopy(x, 0, z);
        if (accessor.GetChunkAtBlockPos(pos) == null) return;
        if (accessor.GetBlock(pos) is BlockMultiblock proxy && proxy is not BlockGeodeFinishingInput &&
            proxy.Code.Domain == "game" && proxy.Code.Path.StartsWith("multiblock-monolithic-", StringComparison.Ordinal) &&
            proxy.Offset.X == x && proxy.Offset.Y == 0 && proxy.Offset.Z == z)
        {
            var replacement = Api.World.GetBlock(BlockGeodeFinishingInput.CodeFor(x, z));
            if (replacement is BlockGeodeFinishingInput) accessor.SetBlock(replacement.BlockId, pos);
        }
        var node = MechanicalInput();
        long now = Api.World.ElapsedMilliseconds;
        if (node != null && (node.Network == null || !node.Network.Valid) && now >= nextMechanicalConnectAttempt)
        {
            nextMechanicalConnectAttempt = now + 1000;
            node.TryConnectRear();
        }
    }

    private double ReadMechanicalSpeed()
    {
        var node = MechanicalInput();
        if (node?.Network is not { Valid: true } network || (Api?.Side == EnumAppSide.Server && !network.fullyLoaded)) return 0;
        double speed = node.TrueSpeed;
        // Vanilla network speed 1 corresponds to 5 radians/second. Compare
        // to the existing manual crank's 45 rpm rather than counting ticks.
        return double.IsFinite(speed) && speed >= 0.001 ? speed * 5 / (FinishingDriveMotion.CrankDegreesPerMs * 1000 * Math.PI / 180) : 0;
    }

    private (double angle, double speed) SampleDrive(long now)
    {
        if (mechanicalRunning && MechanicalInput() is { } input)
        {
            // Native axle axes are -Z (NS) and -X (WE). Convert to local +Z.
            double sign = Block.Variant["side"] is "north" or "west" ? -1 : 1;
            return (sign * input.AngleRad * 180 / Math.PI, ReadMechanicalSpeed() * FinishingDriveMotion.CrankDegreesPerMs);
        }
        return driveMotion.Sample(now);
    }

    private double RearAxleAngle(long now)
    {
        if (MechanicalInput() is { Network: not null } input)
        {
            double sign = Block.Variant["side"] is "north" or "west" ? -1 : 1;
            return sign * input.AngleRad * 180 / Math.PI;
        }
        return driveMotion.Sample(now).angle;
    }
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
            mechanicalRunning = false;
            mechanicalWorkMultiplier = 0;
            crankOwner = null;
            RegisterGameTickListener(TickCrank, 150);
        }
        else
        {
            driveMotion.SetRunning(driveRunning && !mechanicalRunning, api.World.ElapsedMilliseconds);
            RegisterGameTickListener(EmitWetAbrasion, 120);
            RegisterGameTickListener(UpdateFinishingSound, 50);
        }
    }

    public bool TryStartCrank(IPlayer player)
    {
        if (ReadMechanicalSpeed() > 0 || !ValidCranker(player) || (crankOwner != null && crankOwner != player.PlayerUID)) return false;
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
        Api?.Side == EnumAppSide.Server && CanTurn && ReadMechanicalSpeed() <= 0 &&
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
        if (Api?.Side != EnumAppSide.Server) return;
        EnsureMechanicalInput();
        double speed = ReadMechanicalSpeed();
        bool automatic = speed > 0 && CanTurn;
        if (automatic)
        {
            crankOwner = null;
            SetDriveState(true, true, speed);
            return;
        }
        if (mechanicalRunning) SetDriveState(false, false, 0);
        if (crankOwner == null) return;
        var player = Api.World.PlayerByUid(crankOwner);
        if (player == null || !ValidCranker(player) ||
            Api.World.ElapsedMilliseconds - lastCrankHeartbeat > CrankTimeoutMs)
            StopCrank(crankOwner);
    }

    private void SetCrankRunning(bool running) => SetDriveState(running, false, 0);

    private void SetDriveState(bool running, bool mechanical, double multiplier)
    {
        if (Api == null) return;
        bool changed = driveRunning != running || mechanicalRunning != mechanical;
        if (!changed && Math.Abs(mechanicalWorkMultiplier - multiplier) < 0.001) return;
        UpdateWater(Api.World.ElapsedMilliseconds);
        if (driveRunning && !running) coastUntil = Api.World.ElapsedMilliseconds + FinishingDriveMotion.CoastMs;
        driveRunning = running;
        mechanicalRunning = mechanical;
        mechanicalWorkMultiplier = multiplier;
        if (changed) MarkDirty(false);
    }

    private void SaveDrive(ITreeAttribute tree)
    {
        tree.SetBool("finishingCrankRunning", driveRunning);
        tree.SetBool("finishingMechanicalRunning", mechanicalRunning);
    }

    private void LoadDrive(ITreeAttribute tree)
    {
        // Live drive state is synchronized, but never resumed from disk.
        if (Api?.Side == EnumAppSide.Server) return;
        driveRunning = tree.GetBool("finishingCrankRunning");
        mechanicalRunning = tree.GetBool("finishingMechanicalRunning");
        if (Api != null) driveMotion.SetRunning(driveRunning && !mechanicalRunning, Api.World.ElapsedMilliseconds);
    }

    private void DescribeDrive(StringBuilder dsc)
    {
        dsc.AppendLine(Lang.Get(HasHalf && !Clamped ? "geodecraft:finishing-crank-unclamped" :
            mechanicalRunning ? "geodecraft:finishing-mechanical-running" :
            driveRunning ? "geodecraft:finishing-crank-running" : "geodecraft:finishing-crank-start"));
        if (MechanicalInput()?.Network != null) dsc.AppendLine(Lang.Get("geodecraft:finishing-mechanical-connected"));
        if (HasHalf && Clamped && !WaterFlowing) dsc.AppendLine(Lang.Get("geodecraft:finishing-crank-wet"));
    }
    private void EmitWetAbrasion(float dt)
    {
        if (!WetGrinding || Api is not ICoreClientAPI capi ||
            capi.World.Player?.Entity is not { } player || player.Pos.Dimension != Pos.dimension ||
            player.Pos.XYZ.DistanceTo(Pos.ToVec3d()) > 32 ||
            SampleDrive(capi.World.ElapsedMilliseconds).speed < 0.04) return;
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