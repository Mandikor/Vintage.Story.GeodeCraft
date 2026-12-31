using System;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace geodecraft.src;

public sealed partial class BlockEntityGeodeFinishingTable
{
    // Use native loopable workshop and water sounds, layered independently.
    // No sound assets need to be copied from the base game.
    private sealed class FinishingSoundLayer
    {
        private readonly AssetLocation asset;
        private ILoadedSound? sound;
        private float gain;
        private bool failed;
        private bool reportedPlaying;

        public FinishingSoundLayer(string path) => asset = new AssetLocation("game", "sounds/" + path + ".ogg");

        public void Update(ICoreClientAPI capi, Vec3f position, float target, float pitch, float dt)
        {
            // A short exponential fade avoids clicks when drying out, stopping
            // the drive, or changing the abrasive. Pitch follows the actual speed.
            gain += (target - gain) * (1f - MathF.Exp(-Math.Clamp(dt, 0.01f, 0.25f) * 13f));
            if (target <= 0 && gain < 0.003f)
            {
                Dispose();
                return;
            }
            if (failed || gain < 0.003f) return;
            if (sound == null || sound.IsDisposed)
            {
                try
                {
                    sound = capi.World.LoadSound(new SoundParams
                    {
                        Location = asset,
                        Position = position,
                        RelativePosition = false,
                        ShouldLoop = true,
                        DisposeOnFinish = false,
                        SoundType = EnumSoundType.Sound,
                        Range = 15f,
                        ReferenceDistance = 3.5f,
                        Volume = gain,
                        Pitch = pitch,
                        LowPassFilter = 1f
                    });
                    if (sound == null) { failed = true; capi.Logger.Warning("[Geode Craft] Finishing audio returned no sound: {0}", asset); return; }
                    reportedPlaying = false;
                }
                catch (Exception ex)
                {
                    failed = true;
                    Dispose();
                    capi.Logger.Warning("[Geode Craft] Could not load finishing sound {0}: {1}", asset, ex.Message);
                    return;
                }
            }
            if (sound.IsDisposed || !sound.IsReady) return;
            sound.SetVolume(gain);
            sound.SetPitch(pitch);
            if (!sound.IsPlaying) sound.Start();
            if (sound.IsPlaying && !reportedPlaying)
            {
                reportedPlaying = true;
                capi.Logger.Debug("[Geode Craft] Finishing audio playing: {0}; channels={1}; gain={2:F2}; pitch={3:F2}", asset, sound.Channels, gain, pitch);
            }
        }

        public void Dispose()
        {
            gain = 0;
            reportedPlaying = false;
            if (sound == null) return;
            if (!sound.IsDisposed)
            {
                sound.Stop();
                sound.Dispose();
            }
            sound = null;
        }
    }

    private FinishingSoundLayer? crankSound, coarseSound, smoothSound, waterSound;

    private void UpdateFinishingSound(float dt)
    {
        if (Api is not ICoreClientAPI capi) return;
        var player = capi.World.Player?.Entity;
        if (player == null || player.Pos.Dimension != Pos.dimension || player.Pos.XYZ.DistanceTo(Pos.ToVec3d()) > 18)
        {
            DisposeFinishingSounds();
            return;
        }
        float speed = Math.Clamp((float)(driveMotion.Sample(capi.World.ElapsedMilliseconds).speed /
            FinishingDriveMotion.CrankDegreesPerMs), 0f, 1f);
        bool contact = AbrasiveContact;
        string? grade = PadGrade(pad);
        // Coarse sand is dominated by the heavy gritty stone-on-stone loop,
        // quartz blends it with the smoother turning wheel, and fine flint
        // has mostly a softer swishing wheel with little grit.
        (float gritty, float smooth) = grade switch
        {
            "sand" => (1.00f, 0.22f),
            "quartz" => (0.65f, 0.54f),
            "flint" => (0.16f, 0.86f),
            "polish" => (0f, 0.57f),
            _ => (0f, 0f)
        };
        float load = contact ? speed * (SmallHalf ? 0.85f : 1f) : 0f;
        var platter = Pos.ToVec3f().Add(0.5f, GeodeFinishingMotion.SurfaceY, 0.5f);
        float x = 1f, z = 0;
        (x, z) = Block.Variant["side"] switch
        {
            "east" => (0f, 1f),
            "south" => (-1f, 0f),
            "west" => (0f, -1f),
            _ => (1f, 0f)
        };
        var drive = Pos.ToVec3f().Add(0.5f + x, 0.5f, 0.5f + z);

        crankSound ??= new FinishingSoundLayer("block/waterwheel-wood");
        coarseSound ??= new FinishingSoundLayer("block/quern");
        smoothSound ??= new FinishingSoundLayer("block/grindingwheel");
        waterSound ??= new FinishingSoundLayer("effect/watering-loop");

        crankSound.Update(capi, drive, speed * 0.55f, 0.55f + 0.45f * speed, dt);
        coarseSound.Update(capi, platter, load * gritty, 0.55f + 0.45f * speed, dt);
        smoothSound.Update(capi, platter, load * smooth, 0.50f + 0.50f * speed, dt);
        waterSound.Update(capi, platter, WaterFlowing ? 0.32f + load * 0.15f : 0f, 1.05f, dt);
    }

    private void DisposeFinishingSounds()
    {
        crankSound?.Dispose();
        coarseSound?.Dispose();
        smoothSound?.Dispose();
        waterSound?.Dispose();
    }
}