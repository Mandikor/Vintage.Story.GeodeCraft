using System;
using System.Collections.Generic;
using System.Linq;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace geodecraft.src
{
    public partial class BlockEntityGeodeWorktable
    {
        private Shape? stationaryTableShape;
        private volatile bool hideMovingParts;
        private TurnRenderer? turnRenderer;

        private static Shape? SelectTablePart(ICoreClientAPI capi, Shape? source, bool moving)
        {
            if (source == null) return null;
            var shape = source.Clone();
            shape.Elements = shape.Elements.Where(e => (e.Name == "turntable") == moving).ToArray();
            if (shape.Elements.Length == 0) return null;
            shape.ResolveReferences(capi.Logger, moving ? "geodecraft:turntable-moving" : "geodecraft:turntable-stationary");
            return shape;
        }

        // Only a synchronized, newly committed strike triggers a turn.
        // Initial chunk loads, reinsertion and duplicate updates stay static.
        private void UpdateTurn(ICoreClientAPI capi, ItemStack? previous, GeodeWorkProgress before)
        {
            var after = Progress;
            bool same = previous != null && geode != null && previous.Id == geode.Id &&
                GetGeodeSize(previous) == GeodeSize && before.Total == after.Total;
            if (turnRenderer is TurnRenderer current)
            {
                if (same && before.Strikes == after.Strikes && !opened && openingStep == 0) return;
                FinishTurn(capi, current);
                return;
            }

            if (stationaryTableShape == null || !same || opened || openingStep != 0 ||
                after.Total == 0 || after.Strikes != before.Strikes + 1)
            {
                capi.World.BlockAccessor.MarkBlockDirty(Pos);
                return;
            }

            try
            {
                var parts = CreateTurnMeshes(capi, geode!, after);
                if (parts == null)
                {
                    capi.World.BlockAccessor.MarkBlockDirty(Pos);
                    return;
                }

                // Unwrapped end angle keeps the final turn moving forward,
                // e.g. 270 -> 360 rather than backwards to zero.
                var renderer = new TurnRenderer(capi, Pos.Copy(), parts, before.Angle,
                    before.Angle + after.TurnStepDegrees,
                    r => FinishTurn(capi, r));
                turnRenderer = renderer;
                hideMovingParts = true;
                // Switch to the GPU renderer only once the terrain mesh no
                // longer contains the platter; never draw both copies.
                capi.World.BlockAccessor.MarkBlockDirty(Pos, () =>
                {
                    if (ReferenceEquals(turnRenderer, renderer) && hideMovingParts)
                        renderer.Begin();
                });
            }
            catch (Exception ex)
            {
                DisposeTurn();
                capi.Logger.Warning("[Geode Craft] Turntable animation unavailable: {0}", ex.Message);
                capi.World.BlockAccessor.MarkBlockDirty(Pos);
            }
        }

        private List<MeshData>? CreateTurnMeshes(ICoreClientAPI capi, ItemStack stack, GeodeWorkProgress progress)
        {
            var size = GetGeodeSize(stack);
            var variants = GetTurnShapes(size, progress);
            var moving = SelectTablePart(capi, variants.Length > 0 ? variants[0] : null, true);
            if (moving == null || stack.Block is not Block geodeBlock) return null;
            var tess = capi.Tesselator;
            tess.TesselateShape(Block, moving, out var platter);
            var item = capi.TesselatorManager.GetDefaultBlockMesh(geodeBlock)?.Clone();
            if (item == null) tess.TesselateBlock(geodeBlock, out item);
            if (platter == null || item == null) return null;
            item.Translate(0, GeodeBaseY, 0);
            var meshes = new List<MeshData> { platter, item };

            float start = stack.Attributes.GetFloat(GeodeCrackGeometry.StartAngleAttribute, GeodeCrackGeometry.DefaultStart);
            var trace = GeodeCrackGeometry.Build(size, progress.Strikes, progress.Total, start);
            if (trace != null)
            {
                tess.TesselateShape(Block, trace, out var crack);
                if (crack != null)
                {
                    crack.Translate(0, GeodeBaseY, 0);
                    meshes.Add(crack);
                }
            }
            return meshes;
        }

        private void FinishTurn(ICoreClientAPI capi, TurnRenderer renderer)
        {
            if (!ReferenceEquals(turnRenderer, renderer)) return;
            hideMovingParts = false;
            renderer.FinishImmediately();
            // The renderer holds the final angle until the static mesh is back.
            capi.World.BlockAccessor.MarkBlockDirty(Pos, () =>
            {
                if (ReferenceEquals(turnRenderer, renderer)) DisposeTurn();
            });
        }

        private void DisposeTurn()
        {
            hideMovingParts = false;
            var renderer = turnRenderer;
            turnRenderer = null;
            renderer?.Dispose();
        }

        public override void OnBlockRemoved()
        {
            DisposeTurn();
            base.OnBlockRemoved();
        }

        public override void OnBlockUnloaded()
        {
            DisposeTurn();
            base.OnBlockUnloaded();
        }

        private sealed class TurnRenderer : IRenderer
        {
            private const int DurationMs = 360;
            private readonly ICoreClientAPI capi;
            private readonly BlockPos pos;
            private readonly List<MultiTextureMeshRef> meshes = new();
            private readonly Matrixf model = new();
            private readonly Matrixf shadow = new();
            private readonly float from, to;
            private readonly Action<TurnRenderer> onFinished;
            private long start = -1;
            private bool finishing, disposed;

            public double RenderOrder => 0.5;
            public int RenderRange => 32;

            public TurnRenderer(ICoreClientAPI capi, BlockPos pos, List<MeshData> data,
                float from, float to, Action<TurnRenderer> onFinished)
            {
                this.capi = capi;
                this.pos = pos;
                this.from = from;
                this.to = to;
                this.onFinished = onFinished;
                try
                {
                    foreach (var mesh in data) meshes.Add(capi.Render.UploadMultiTextureMesh(mesh));
                    capi.Event.RegisterRenderer(this, EnumRenderStage.Opaque, "geodecraft-turntable");
                    capi.Event.RegisterRenderer(this, EnumRenderStage.ShadowNear, "geodecraft-turntable");
                    capi.Event.RegisterRenderer(this, EnumRenderStage.ShadowFar, "geodecraft-turntable");
                }
                catch
                {
                    Dispose();
                    throw;
                }
            }

            public void Begin()
            {
                if (!disposed && !finishing && start < 0) start = capi.World.ElapsedMilliseconds;
            }

            public void FinishImmediately() => finishing = true;

            public void OnRenderFrame(float deltaTime, EnumRenderStage stage)
            {
                if (disposed || start < 0 || capi.World.Player?.Entity == null) return;
                float t = finishing ? 1f : Math.Clamp((capi.World.ElapsedMilliseconds - start) / (float)DurationMs, 0f, 1f);
                // Smooth acceleration and deceleration; all three meshes share
                // a single transform and pivot, with no intermediate retessellation.
                float eased = t * t * (3f - 2f * t);
                float angle = from + (to - from) * eased;
                var camera = capi.World.Player.Entity.CameraPos;
                var render = capi.Render;
                model.Identity().Translate(pos.X - camera.X, pos.Y - camera.Y, pos.Z - camera.Z)
                    .Translate(0.5f, 0, 0.5f).RotateYDeg(angle).Translate(-0.5f, 0, -0.5f);

                if (stage == EnumRenderStage.Opaque)
                {
                    var shader = render.PreparedStandardShader(pos.X, pos.Y + 1, pos.Z);
                    shader.ModelMatrix = model.Values;
                    shader.ViewMatrix = render.CameraMatrixOriginf;
                    shader.ProjectionMatrix = render.CurrentProjectionMatrix;
                    foreach (var mesh in meshes) render.RenderMultiTextureMesh(mesh, "tex", 0);
                    shader.Stop();
                    if (t >= 1f && !finishing)
                    {
                        finishing = true;
                        capi.Event.EnqueueMainThreadTask(() => onFinished(this), "geodecraft-turn-finished");
                    }
                }
                else
                {
                    shadow.Set(render.CurrentProjectionMatrix).Mul(render.CurrentModelviewMatrix).Mul(model.Values);
                    render.CurrentActiveShader.UniformMatrix("mvpMatrix", shadow.Values);
                    render.CurrentActiveShader.Uniform("origin", 0f, 0f, 0f);
                    foreach (var mesh in meshes) render.RenderMultiTextureMesh(mesh, "tex2d", 0);
                }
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
}
