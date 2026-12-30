using System;
using System.Collections.Generic;
using System.Linq;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace geodecraft.src;

public sealed partial class BlockEntityGeodeFinishingTable
{
    private Shape? stationaryShape;
    private Shape? openTapShape;
    private ArmRenderer? armRenderer;

    private void PrepareArm(ICoreClientAPI capi)
    {
        try
        {
            var full = Shape.TryGet(capi, new AssetLocation("geodecraft:shapes/block/geodefinishingtable.json"));
            if (full == null) return;
            var staticPart = full.Clone();
            staticPart.Elements = staticPart.Elements.Where(e => e.Name != "swivel-arm").ToArray();
            staticPart.ResolveReferences(capi.Logger, "geodecraft:finishing-stationary");
            var meshes = new List<MeshData>();
            System.Func<string, bool>[] filters = {
                name => name.StartsWith("swivel-arm-axle-", StringComparison.Ordinal) || name == "pressure-screw-housing",
                name => name == "pressure-screw",
                name => name.StartsWith("pressure-thread-", StringComparison.Ordinal) || name == "pressure-screw-knob",
                name => name == "pressure-pad-holder" || name == "pressure-leather-pad"
            };
            foreach (var filter in filters)
            {
                var part = full.Clone();
                part.Elements = part.Elements.Where(e => e.Name == "swivel-arm").ToArray();
                if (part.Elements.Length != 1) return;
                var arm = part.Elements[0];
                arm.RotationY = 0;
                arm.Children = (arm.Children ?? Array.Empty<ShapeElement>()).Where(e => e.Name != null && filter(e.Name)).ToArray();
                if (arm.Children.Length == 0) return;
                part.ResolveReferences(capi.Logger, "geodecraft:finishing-arm-part");
                capi.Tesselator.TesselateShape(Block, part, out var mesh);
                if (mesh == null) return;
                meshes.Add(mesh);
            }
            stationaryShape = staticPart;
            openTapShape = staticPart.Clone();
            var tap = openTapShape.Elements.FirstOrDefault(e => e.Name == "water-tap-lever");
            if (tap != null)
            {
                tap.RotationOrigin = new double[] { 22.7, 17.9, 6.35 };
                tap.RotationY = 90;
            }
            openTapShape.ResolveReferences(capi.Logger, "geodecraft:finishing-open-tap");
            armRenderer = new ArmRenderer(capi, Pos.Copy(), Block.Shape.rotateY, meshes, clamped, SmallHalf);
            PrepareDriveRenderer(capi, full);
        }
        catch (Exception ex)
        {
            DisposeArm();
            capi.Logger.Warning("[Geode Craft] Finishing arm renderer unavailable: {0}", ex.Message);
        }
    }

    private bool TesselateStationWithoutArm(ITerrainMeshPool pool, ITesselatorAPI tess)
    {
        if (armRenderer == null || stationaryShape == null) return false;
        tess.TesselateShape(Block, TapOpen && openTapShape != null ? openTapShape : stationaryShape, out var mesh, Block.Shape.RotateXYZCopy);
        if (mesh == null) return false;
        pool.AddMeshData(mesh);
        return true;
    }

    private void DisposeArm()
    {
        var renderer = armRenderer;
        armRenderer = null;
        renderer?.Dispose();
    }

    public override void OnBlockRemoved()
    {
        DisposeFinishingSounds();
        DisposeDriveRenderer();
        DisposeArm();
        base.OnBlockRemoved();
    }

    public override void OnBlockUnloaded()
    {
        DisposeFinishingSounds();
        DisposeDriveRenderer();
        DisposeArm();
        base.OnBlockUnloaded();
    }

    private sealed class ArmRenderer : IRenderer
    {
        private readonly ICoreClientAPI capi;
        private readonly BlockPos pos;
        private readonly float orientation;
        private readonly List<MultiTextureMeshRef> meshes = new();
        private readonly Matrixf frame = new();
        private readonly Matrixf model = new();
        private readonly Matrixf shadow = new();
        private float from, to;
        private long start;
        private bool small, disposed;
        public double RenderOrder => 0.5;
        public int RenderRange => 32;

        public ArmRenderer(ICoreClientAPI capi, BlockPos pos, float orientation, List<MeshData> data, bool locked, bool small)
        {
            this.capi = capi; this.pos = pos; this.orientation = orientation; this.small = small;
            from = to = locked ? 1f : 0f;
            start = capi.World.ElapsedMilliseconds;
            try
            {
                foreach (var mesh in data) meshes.Add(capi.Render.UploadMultiTextureMesh(mesh));
                capi.Event.RegisterRenderer(this, EnumRenderStage.Opaque, "geodecraft-finishing-arm");
                capi.Event.RegisterRenderer(this, EnumRenderStage.ShadowNear, "geodecraft-finishing-arm");
                capi.Event.RegisterRenderer(this, EnumRenderStage.ShadowFar, "geodecraft-finishing-arm");
            }
            catch { Dispose(); throw; }
        }

        private float Progress(long time)
        {
            float t = Math.Clamp((time - start) / (float)GeodeFinishingMotion.DurationMs, 0f, 1f);
            return from + (to - from) * t;
        }

        public void SetState(bool locked, bool isSmall, bool animate, bool onlyIfSizeChanged = false)
        {
            if (onlyIfSizeChanged && small == isSmall) return;
            small = isSmall;
            long now = capi.World.ElapsedMilliseconds;
            float target = locked ? 1f : 0f;
            if (animate) { from = Progress(now); to = target; }
            else from = to = target;
            start = now;
        }

        public void OnRenderFrame(float deltaTime, EnumRenderStage stage)
        {
            var player = capi.World.Player;
            if (disposed || player?.Entity == null || player.Entity.Pos.Dimension != pos.dimension) return;
            var camera = player.Entity.CameraPos;
            int viewDistance = Math.Max(player.WorldData.LastApprovedViewDistance, player.WorldData.DesiredViewDistance);
            int range = viewDistance + 32;
            if (viewDistance > 0 && (Math.Abs(pos.X - camera.X) > range || Math.Abs(pos.Z - camera.Z) > range)) return;
            var (swing, travel, twist) = GeodeFinishingMotion.Pose(Progress(capi.World.ElapsedMilliseconds), small);
            const float hingeX = 18.8f / 16f, hingeY = 24.6f / 16f;
            const float shaftTop = 26.15f / 16f, shaftLength = 2.85f / 16f;
            var render = capi.Render;
            frame.Identity().Translate(pos.X - camera.X, pos.Y - camera.Y, pos.Z - camera.Z)
                .Translate(0.5f, 0, 0.5f).RotateYDeg(orientation).Translate(-0.5f, 0, -0.5f)
                .Translate(hingeX, hingeY, 0.5f).RotateYDeg(swing).Translate(-hingeX, -hingeY, -0.5f);
            var shader = stage == EnumRenderStage.Opaque ? render.PreparedStandardShader(pos.X, pos.Y + 1, pos.Z) : null;
            if (shader != null)
            {
                shader.ViewMatrix = render.CameraMatrixOriginf;
                shader.ProjectionMatrix = render.CurrentProjectionMatrix;
            }
            for (int i = 0; i < meshes.Count; i++)
            {
                model.Set(frame.Values);
                if (i > 0)
                {
                    model.Translate(0.5f, 0, 0.5f).RotateYDeg(twist).Translate(-0.5f, 0, -0.5f);
                    if (i == 1) model.Translate(0, shaftTop, 0).Scale(1, 1 + travel / shaftLength, 1).Translate(0, -shaftTop, 0);
                    else if (i == 3) model.Translate(0, -travel, 0);
                }
                if (shader != null)
                {
                    shader.ModelMatrix = model.Values;
                    render.RenderMultiTextureMesh(meshes[i], "tex", 0);
                }
                else
                {
                    shadow.Set(render.CurrentProjectionMatrix).Mul(render.CurrentModelviewMatrix).Mul(model.Values);
                    render.CurrentActiveShader.UniformMatrix("mvpMatrix", shadow.Values);
                    render.CurrentActiveShader.Uniform("origin", 0f, 0f, 0f);
                    render.RenderMultiTextureMesh(meshes[i], "tex2d", 0);
                }
            }
            shader?.Stop();
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            capi.Event.UnregisterRenderer(this, EnumRenderStage.Opaque);
            capi.Event.UnregisterRenderer(this, EnumRenderStage.ShadowNear);
            capi.Event.UnregisterRenderer(this, EnumRenderStage.ShadowFar);
            foreach (var mesh in meshes) mesh.Dispose();
            meshes.Clear();
        }
    }
}
