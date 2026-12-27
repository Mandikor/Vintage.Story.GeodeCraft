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

        // Keep the entire moving assembly in the same renderer while a closed
        // geode is mounted. A strike changes only its angle and crack mesh.
        // Switching terrain meshes on every impact can expose a blank frame
        // or a lighting discontinuity during the asynchronous chunk rebuild.
        private void UpdateTurn(ICoreClientAPI capi, ItemStack? previous, GeodeWorkProgress before, bool initialLoad = false)
        {
            var stack = geode;
            var after = GetProgress(stack);
            bool mounted = stationaryTableShape != null && stack?.Block != null &&
                after.Total > 0 && !opened && openingStep == 0;
            bool same = previous != null && stack != null && previous.Id == stack.Id &&
                GetGeodeSize(previous) == GetGeodeSize(stack) && before.Total == after.Total;

            if (turnRenderer is TurnRenderer current)
            {
                if (current.Retiring)
                {
                    // The pending terrain callback owns the hand-off. A new
                    // state (e.g. canceled opening) is handled after it.
                    capi.World.BlockAccessor.MarkBlockDirty(Pos);
                    return;
                }

                if (!mounted || !same)
                {
                    FinishTurn(capi, current);
                    return;
                }

                if (before.Strikes == after.Strikes && GeodeDamage.Read(previous) == GeodeDamage.Read(stack)) return;
                try
                {
                    current.UpdateCrack(CreateCrackMesh(capi, stack!, after));
                    if (before.Strikes != after.Strikes)
                        current.SetAngle(after.Angle, after.Strikes == before.Strikes + 1);
                    return;
                }
                catch (Exception ex)
                {
                    capi.Logger.Warning("[Geode Craft] Could not update rotating geode: {0}", ex.Message);
                    FinishTurn(capi, current);
                    return;
                }
            }

            if (!mounted)
            {
                capi.World.BlockAccessor.MarkBlockDirty(Pos);
                return;
            }

            try
            {
                var parts = CreateTurnMeshes(capi, stack!, after);
                if (parts == null)
                {
                    capi.World.BlockAccessor.MarkBlockDirty(Pos);
                    return;
                }

                // Switch once on mounting/loading, not at every strike.
                var renderer = new TurnRenderer(capi, Pos.Copy(), parts, after.Angle);
                turnRenderer = renderer;
                hideMovingParts = true;
                if (initialLoad)
                {
                    renderer.Begin();
                    return;
                }
                capi.World.BlockAccessor.MarkBlockDirty(Pos, () =>
                {
                    if (ReferenceEquals(turnRenderer, renderer) && hideMovingParts)
                        renderer.Begin();
                });
            }
            catch (Exception ex)
            {
                DisposeTurn();
                capi.Logger.Warning("[Geode Craft] Turntable renderer unavailable: {0}", ex.Message);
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
            tess.TesselateShape(Block, moving, out var platter, Block.Shape.RotateXYZCopy);
            var item = capi.TesselatorManager.GetDefaultBlockMesh(geodeBlock)?.Clone();
            if (item == null) tess.TesselateBlock(geodeBlock, out item);
            if (platter == null || item == null) return null;
            item.Translate(0, GeodeBaseY, 0);
            var meshes = new List<MeshData> { platter, item };
            var crack = CreateCrackMesh(capi, stack, progress);
            if (crack != null) meshes.Add(crack);
            return meshes;
        }

        private MeshData? CreateCrackMesh(ICoreClientAPI capi, ItemStack stack, GeodeWorkProgress progress)
        {
            float anchor = stack.Attributes.GetFloat(GeodeCrackGeometry.StartAngleAttribute, GeodeCrackGeometry.DefaultStart);
            var trace = GeodeCrackGeometry.Build(GetGeodeSize(stack), progress.Strikes, progress.Total, anchor, GeodeDamage.Read(stack));
            if (trace == null) return null;
            capi.Tesselator.TesselateShape(Block, trace, out var mesh);
            mesh?.Translate(0, GeodeBaseY, 0);
            return mesh;
        }

        private void FinishTurn(ICoreClientAPI capi, TurnRenderer renderer)
        {
            if (!ReferenceEquals(turnRenderer, renderer) || renderer.Retiring) return;
            hideMovingParts = false;
            renderer.Retire();
            // The stationary/half models replace the last closed scene when
            // the geode is taken or opened. Keep that scene until they exist.
            capi.World.BlockAccessor.MarkBlockDirty(Pos, () =>
            {
                if (!ReferenceEquals(turnRenderer, renderer)) return;
                DisposeTurn();
                // A canceled pry or a new geode may have arrived in the
                // meantime. Re-establish the renderer using its current state.
                if (geode?.Block != null && !opened && openingStep == 0)
                    UpdateTurn(capi, null, default);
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
            private float from, to;
            private long start;
            private bool visible, disposed;
            public bool Retiring { get; private set; }

            public double RenderOrder => 0.5;
            public int RenderRange => 32;

            public TurnRenderer(ICoreClientAPI capi, BlockPos pos, List<MeshData> data, float angle)
            {
                this.capi = capi;
                this.pos = pos;
                from = to = angle;
                start = capi.World.ElapsedMilliseconds;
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
                if (!disposed && !Retiring) visible = true;
            }

            public void UpdateCrack(MeshData? data)
            {
                // Upload before replacing the old trace. The platter, jaws
                // and shell keep their GPU buffers for the entire session.
                var replacement = data == null ? null : capi.Render.UploadMultiTextureMesh(data);
                if (meshes.Count > 2)
                {
                    var previous = meshes[2];
                    if (replacement != null) meshes[2] = replacement;
                    else meshes.RemoveAt(2);
                    previous.Dispose();
                }
                else if (replacement != null) meshes.Add(replacement);
            }

            private float AngleAt(long now)
            {
                float t = Math.Clamp((now - start) / (float)DurationMs, 0f, 1f);
                return from + (to - from) * (t * t * (3f - 2f * t));
            }

            public void SetAngle(float angle, bool animate)
            {
                var now = capi.World.ElapsedMilliseconds;
                if (animate)
                {
                    from = AngleAt(now) % 360f;
                    // Keep the final 270 -> 360 or 345 -> 360 turn forward.
                    float delta = (angle - from + 360f) % 360f;
                    to = from + delta;
                }
                else from = to = angle;
                start = now;
            }

            public void Retire()
            {
                Retiring = true;
                from = to;
            }

            public void OnRenderFrame(float deltaTime, EnumRenderStage stage)
            {
                var player = capi.World.Player;
                if (disposed || !visible || player?.Entity == null || player.Entity.Pos.Dimension != pos.dimension) return;
                var camera = player.Entity.CameraPos;
                int viewDistance = Math.Max(player.WorldData.LastApprovedViewDistance, player.WorldData.DesiredViewDistance);
                int range = viewDistance + 32;
                if (viewDistance > 0 && (Math.Abs(pos.X - camera.X) > range || Math.Abs(pos.Z - camera.Z) > range)) return;

                float angle = AngleAt(capi.World.ElapsedMilliseconds);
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
