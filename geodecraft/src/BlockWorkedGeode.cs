using System;
using System.Collections.Generic;
using System.Text;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;

namespace geodecraft.src
{
    // Only an already-worked geode uses this block. It references the original
    // asset domain and stores progress on the item, not on the original mod.
    public sealed class BlockWorkedGeode : Block
    {
        private ICoreAPI? loadedApi;
        private readonly Dictionary<(int hits, float angle, GeodeDamage damage), MultiTextureMeshRef> meshes = new();

        public int Size => Code.Path.StartsWith("workedgeode-small-", StringComparison.Ordinal) ? 1 : 2;

        public override void OnLoaded(ICoreAPI api)
        {
            base.OnLoaded(api);
            loadedApi = api;
        }

        public override void OnUnloaded(ICoreAPI api)
        {
            if (api.Side == EnumAppSide.Client)
            {
                foreach (var mesh in meshes.Values) mesh.Dispose();
                meshes.Clear();
            }
            loadedApi = null;
            base.OnUnloaded(api);
        }

        public static ItemStack AsWorked(IWorldAccessor world, ItemStack source)
        {
            if (source.Block is BlockWorkedGeode || source.Attributes.GetInt(GeodeWorkProgress.StrikeAttribute) <= 0) return source;
            int size = BlockEntityGeodeWorktable.GetGeodeSize(source);
            var variants = source.Block?.Variant;
            string? rock = variants?["rock"], mineral = variants?["type"];
            if (size == 0 || string.IsNullOrEmpty(rock) || string.IsNullOrEmpty(mineral)) return source;
            var target = world.GetBlock(new AssetLocation("geodecraft:workedgeode-" +
                (size == 1 ? "small" : "large") + "-" + rock + "-" + mineral));
            // Never lose a geode if another mod's variant is unavailable.
            if (target is not BlockWorkedGeode) return source;
            return new ItemStack(target, 1) { Attributes = source.Attributes.Clone() };
        }

        public static GeodeWorkProgress ReadProgress(ItemStack stack) => GeodeWorkProgress.From(
            BlockEntityGeodeWorktable.GetGeodeSize(stack), stack.Block?.Variant?["rock"],
            stack.Attributes.GetInt(GeodeWorkProgress.StrikeAttribute));

        public static float ReadAnchor(ItemStack stack)
        {
            float value = stack.Attributes.GetFloat(GeodeCrackGeometry.StartAngleAttribute, GeodeCrackGeometry.DefaultStart);
            return float.IsFinite(value) ? value % 360 : GeodeCrackGeometry.DefaultStart;
        }

        public static float CrackMidpoint(ItemStack stack)
        {
            var progress = ReadProgress(stack);
            var damage = GeodeDamage.Read(stack);
            int latest = Math.Max(damage.UpperStrike, damage.LowerStrike);
            if (latest > 0 && progress.Total > 0)
                return ReadAnchor(stack) + 360f * (Math.Min(latest, progress.Strikes) - 0.1f) / progress.Total;
            return ReadAnchor(stack) + (progress.Total == 0 ? 0 : 180f * progress.Strikes / progress.Total);
        }

        internal static MeshData? BuildMesh(ICoreClientAPI capi, ITesselatorAPI tess, ItemStack stack, float angle)
        {
            if (stack.Block is not BlockWorkedGeode block) return null;
            var mesh = capi.TesselatorManager.GetDefaultBlockMesh(block)?.Clone();
            if (mesh == null) tess.TesselateBlock(block, out mesh);
            if (mesh == null) return null;
            var p = ReadProgress(stack);
            var crack = GeodeCrackGeometry.Build(block.Size, p.Strikes, p.Total, ReadAnchor(stack), GeodeDamage.Read(stack));
            if (crack != null)
            {
                tess.TesselateShape(block, crack, out var crackMesh);
                if (crackMesh != null) mesh.AddMeshData(crackMesh);
            }
            if (angle != 0) mesh.Rotate(0, angle * (float)Math.PI / 180f, 0);
            return mesh;
        }

        public override void OnBeforeRender(ICoreClientAPI capi, ItemStack itemstack, EnumItemRenderTarget target, ref ItemRenderInfo renderinfo)
        {
            base.OnBeforeRender(capi, itemstack, target, ref renderinfo);
            var p = ReadProgress(itemstack);
            if (p.Strikes == 0) return;
            var key = (p.Strikes, ReadAnchor(itemstack), GeodeDamage.Read(itemstack));
            if (!meshes.TryGetValue(key, out var model) || model.Disposed)
            {
                // Rotate the whole specimen for an informative icon/hand view.
                // The crack itself remains in the same model-local position.
                var mesh = BuildMesh(capi, capi.Tesselator, itemstack, CrackMidpoint(itemstack) + 90f);
                if (mesh == null) return;
                model = capi.Render.UploadMultiTextureMesh(mesh);
                meshes[key] = model;
            }
            renderinfo.ModelRef = model;
        }

        public override string GetHeldItemName(ItemStack itemStack)
        {
            string? rock = Variant?["rock"], mineral = Variant?["type"];
            string code = Size == 1 ? $"smallgeode-{rock}-{mineral}-closed" : $"giantgeodeclosed-{rock}-{mineral}";
            var original = loadedApi?.World.GetBlock(new AssetLocation("geodesandgemstones", code));
            string name = original == null ? Lang.Get("geodecraft:workedgeode-generic") : original.GetHeldItemName(new ItemStack(original));
            return Lang.Get("geodecraft:workedgeode-name", name);
        }

        public override void GetHeldItemInfo(ItemSlot inSlot, StringBuilder dsc, IWorldAccessor world, bool withDebugInfo)
        {
            base.GetHeldItemInfo(inSlot, dsc, world, withDebugInfo);
            if (inSlot.Itemstack is ItemStack stack) AppendProgress(dsc, stack);
        }

        internal static void AppendProgress(StringBuilder dsc, ItemStack stack)
        {
            var p = ReadProgress(stack);
            dsc.AppendLine(Lang.Get("geodecraft:workedgeode-progress", p.Strikes, p.Total));
            if (p.Complete) dsc.AppendLine(Lang.Get("geodecraft:worktable-complete"));
            AppendDamage(dsc, stack);
        }

        internal static void AppendDamage(StringBuilder dsc, ItemStack stack)
        {
            int damage = GeodeDamage.Read(stack).Count;
            if (damage > 0) dsc.AppendLine(Lang.Get("geodecraft:geode-damage-" + damage));
        }

        public override bool DoPlaceBlock(IWorldAccessor world, IPlayer byPlayer, BlockSelection blockSel, ItemStack byItemStack)
        {
            bool placed = base.DoPlaceBlock(world, byPlayer, blockSel, byItemStack);
            if (placed && world.Side == EnumAppSide.Server && byPlayer?.Entity != null &&
                world.BlockAccessor.GetBlockEntity(blockSel.Position) is BlockEntityWorkedGeode entity)
            {
                var pos = byPlayer.Entity.Pos;
                float facing = GeodeCrackGeometry.AnchorForDirection(pos.X - (blockSel.Position.X + 0.5), pos.Z - (blockSel.Position.Z + 0.5));
                entity.FaceCrackTowards(facing);
            }
            return placed;
        }

        public override bool OnBlockInteractStart(IWorldAccessor world, IPlayer byPlayer, BlockSelection blockSel)
        {
            if (blockSel == null || !world.Claims.TryAccess(byPlayer, blockSel.Position, EnumBlockAccessFlags.BuildOrBreak))
                return false;
            var slot = byPlayer.InventoryManager.ActiveHotbarSlot;
            if (slot == null || !slot.Empty ||
                world.BlockAccessor.GetBlockEntity(blockSel.Position) is not BlockEntityWorkedGeode entity)
                return base.OnBlockInteractStart(world, byPlayer, blockSel);
            if (world.Side == EnumAppSide.Server)
            {
                var stack = entity.GetStack();
                if (stack == null) return false;
                world.BlockAccessor.SetBlock(0, blockSel.Position);
                slot.Itemstack = stack;
                slot.MarkDirty();
            }
            return true;
        }

        public override ItemStack[] GetDrops(IWorldAccessor world, BlockPos pos, IPlayer byPlayer, float multiplier = 1f)
        {
            var stack = (world.BlockAccessor.GetBlockEntity(pos) as BlockEntityWorkedGeode)?.GetStack();
            return stack == null ? new[] { new ItemStack(this) } : new[] { stack };
        }

        public override ItemStack OnPickBlock(IWorldAccessor world, BlockPos pos) =>
            (world.BlockAccessor.GetBlockEntity(pos) as BlockEntityWorkedGeode)?.GetStack() ?? new ItemStack(this);
    }
}
