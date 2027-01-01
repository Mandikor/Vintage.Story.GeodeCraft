using System;
using System.Collections.Generic;
using System.Linq;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace geodecraft.src;

public sealed partial class BlockEntityGeodeFinishingTable
{
    private DriveRenderer? driveRenderer;

    private static bool IsCrankElement(string? name) =>
        name is "crank" or "crank-shaft" or "drive-rear-axle-cube" or "drive-rear-axle-cube2";

    private static bool IsRearAxle(string? name) => name is "drive-rear-axle-cube" or "drive-rear-axle-cube2";

    private void PrepareDriveRenderer(ICoreClientAPI capi, Shape full)
    {
        DriveRenderer? renderer = null;
        try
        {
            MeshData Mesh(Shape shape)
            {
                shape.ResolveReferences(capi.Logger, "geodecraft:finishing-drive");
                capi.Tesselator.TesselateShape(Block, shape, out var mesh);
                return mesh ?? throw new InvalidOperationException("Missing finishing drive mesh");
            }
            Shape Part(System.Func<ShapeElement, bool> predicate)
            {
                var copy = full.Clone();
                copy.Elements = copy.Elements.Where(predicate).ToArray();
                return copy;
            }
            var platterMesh = Mesh(Part(e => e.Name == "turntable"));
            var crankMesh = Mesh(Part(e => IsCrankElement(e.Name) && !IsRearAxle(e.Name)));
            var axleMesh = Mesh(Part(e => IsRearAxle(e.Name)));
            var pads = new Dictionary<string, MeshData>();
            var inserts = new Dictionary<string, MeshData>();
            foreach (var (grade, shape) in padShapes) pads[grade] = Mesh(shape.Clone());
            foreach (var (grade, shape) in insertShapes) inserts[grade] = Mesh(shape.Clone());
            if (pads.Count != 4 || inserts.Count != 4) throw new InvalidOperationException("Missing abrasive meshes");
            renderer = new DriveRenderer(capi, this, platterMesh, crankMesh, axleMesh, pads, inserts);
            // Remove rotating elements only once, and only when a fully
            // initialized renderer can draw the entire set without flicker.
            stationaryShape!.Elements = stationaryShape.Elements.Where(e => e.Name != "turntable" && !IsCrankElement(e.Name)).ToArray();
            openTapShape!.Elements = openTapShape.Elements.Where(e => e.Name != "turntable" && !IsCrankElement(e.Name)).ToArray();
            driveRenderer = renderer;
        }
        catch (Exception ex)
        {
            renderer?.Dispose();
            capi.Logger.Warning("[Geode Craft] Finishing drive renderer unavailable: {0}", ex.Message);
        }
    }

    private void DisposeDriveRenderer()
    {
        var renderer = driveRenderer;
        driveRenderer = null;
        renderer?.Dispose();
    }

    private sealed class DriveRenderer : IRenderer
    {
        private readonly ICoreClientAPI capi;
        private readonly BlockEntityGeodeFinishingTable table;
        private MultiTextureMeshRef? platter, crank, axle;
        private readonly Dictionary<string, MultiTextureMeshRef> pads = new(), inserts = new();
        private readonly Matrixf frame = new(), platterModel = new(), crankModel = new(), axleModel = new(), shadow = new();
        private bool wasMechanical, sampled;
        private float platterOffset, lastPlatterPhase;
        private bool disposed;
        public double RenderOrder => 0.51;
        public int RenderRange => 32;

        public DriveRenderer(ICoreClientAPI capi, BlockEntityGeodeFinishingTable table,
            MeshData platterData, MeshData crankData, MeshData axleData, Dictionary<string, MeshData> padData, Dictionary<string, MeshData> insertData)
        {
            this.capi = capi; this.table = table;
            try
            {
                platter = capi.Render.UploadMultiTextureMesh(platterData);
                crank = capi.Render.UploadMultiTextureMesh(crankData);
                axle = capi.Render.UploadMultiTextureMesh(axleData);
                foreach (var (key, mesh) in padData) pads[key] = capi.Render.UploadMultiTextureMesh(mesh);
                foreach (var (key, mesh) in insertData) inserts[key] = capi.Render.UploadMultiTextureMesh(mesh);
                capi.Event.RegisterRenderer(this, EnumRenderStage.Opaque, "geodecraft-finishing-drive");
                capi.Event.RegisterRenderer(this, EnumRenderStage.ShadowNear, "geodecraft-finishing-drive");
                capi.Event.RegisterRenderer(this, EnumRenderStage.ShadowFar, "geodecraft-finishing-drive");
            }
            catch { Dispose(); throw; }
        }

        public void OnRenderFrame(float deltaTime, EnumRenderStage stage)
        {
            var player = capi.World.Player;
            var p = table.Pos;
            if (disposed || player?.Entity == null || player.Entity.Pos.Dimension != p.dimension) return;
            var camera = player.Entity.CameraPos;
            int viewDistance = Math.Max(player.WorldData.LastApprovedViewDistance, player.WorldData.DesiredViewDistance);
            if (viewDistance > 0 && (Math.Abs(p.X-camera.X) > viewDistance+32 || Math.Abs(p.Z-camera.Z) > viewDistance+32)) return;
            long now = capi.World.ElapsedMilliseconds;
            float crankPhase = (float)table.driveMotion.Sample(now).angle;
            float phase = (float)table.SampleDrive(now).angle;
            // Preserve the platter phase at a source change; the input cross
            // itself uses the actual native network angle, not a local clock.
            if (sampled && wasMechanical != table.MechanicalRunning) platterOffset = lastPlatterPhase - 2*phase;
            wasMechanical = table.MechanicalRunning;
            sampled = true;
            lastPlatterPhase = (2*phase + platterOffset) % 360;
            var render = capi.Render;
            frame.Identity().Translate(p.X-camera.X, p.Y-camera.Y, p.Z-camera.Z)
                .Translate(0.5f, 0, 0.5f).RotateYDeg(table.Block.Shape.rotateY).Translate(-0.5f, 0, -0.5f);
            platterModel.Set(frame.Values).Translate(0.5f, 13f/16, 0.5f)
                .RotateYDeg(lastPlatterPhase).Translate(-0.5f, -13f/16, -0.5f);
            crankModel.Set(frame.Values).Translate(24f/16, 8f/16, 16.1f/16)
                .RotateZ(crankPhase * MathF.PI / 180).Translate(-24f/16, -8f/16, -16.1f/16);
            axleModel.Set(frame.Values).Translate(24f/16, 8f/16, 0)
                .RotateZ((float)table.RearAxleAngle(now) * MathF.PI / 180).Translate(-24f/16, -8f/16, 0);
            var shader = stage == EnumRenderStage.Opaque ? render.PreparedStandardShader(p.X, p.Y+1, p.Z) : null;
            if (shader != null)
            {
                shader.ViewMatrix = render.CameraMatrixOriginf;
                shader.ProjectionMatrix = render.CurrentProjectionMatrix;
            }
            void Draw(MultiTextureMeshRef mesh, Matrixf matrix)
            {
                if (shader != null)
                {
                    shader.ModelMatrix = matrix.Values;
                    render.RenderMultiTextureMesh(mesh, "tex", 0);
                }
                else
                {
                    shadow.Set(render.CurrentProjectionMatrix).Mul(render.CurrentModelviewMatrix).Mul(matrix.Values);
                    render.CurrentActiveShader.UniformMatrix("mvpMatrix", shadow.Values);
                    render.CurrentActiveShader.Uniform("origin", 0f, 0f, 0f);
                    render.RenderMultiTextureMesh(mesh, "tex2d", 0);
                }
            }
            if (platter != null) Draw(platter, platterModel);
            if (crank != null) Draw(crank, crankModel);
            if (axle != null) Draw(axle, axleModel);
            string? grade = PadGrade(table.pad);
            if (grade != null && pads.TryGetValue(grade, out var pad)) Draw(pad, platterModel);
            if (table.SmallHalf && grade != null && inserts.TryGetValue(grade, out var insert)) Draw(insert, platterModel);
            shader?.Stop();
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            capi.Event.UnregisterRenderer(this, EnumRenderStage.Opaque);
            capi.Event.UnregisterRenderer(this, EnumRenderStage.ShadowNear);
            capi.Event.UnregisterRenderer(this, EnumRenderStage.ShadowFar);
            platter?.Dispose(); crank?.Dispose(); axle?.Dispose();
            foreach (var mesh in pads.Values) mesh.Dispose();
            foreach (var mesh in inserts.Values) mesh.Dispose();
            pads.Clear(); inserts.Clear();
        }
    }
}