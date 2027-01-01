using System.Text;
using System.Collections.Generic;
using Vintagestory.API.Client;
using Vintagestory.GameContent;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;

namespace geodecraft.src
{
    public sealed class BlockGeodeHalf : Block, IContainedMeshSource
    {
        private ICoreClientAPI? client;
        private readonly Dictionary<GeodeSurfaceStage, MultiTextureMeshRef> finishMeshes = new();

        public override void OnLoaded(ICoreAPI api)
        {
            base.OnLoaded(api);
            client = api as ICoreClientAPI;
        }

        public override void OnUnloaded(ICoreAPI api)
        {
            if (api.Side == EnumAppSide.Client)
            {
                foreach (var mesh in finishMeshes.Values) mesh.Dispose();
                finishMeshes.Clear();
            }
            client = null;
            base.OnUnloaded(api);
        }

        public override void OnBeforeRender(ICoreClientAPI capi, ItemStack itemstack,
            EnumItemRenderTarget target, ref ItemRenderInfo renderinfo)
        {
            base.OnBeforeRender(capi, itemstack, target, ref renderinfo);
            var stage = GeodeFinishProgress.Read(itemstack).Stage;

            if (!finishMeshes.TryGetValue(stage, out var model) || model.Disposed)
            {
                var mesh = GeodeSurfaceMeshes.Build(capi, capi.Tesselator, itemstack);
                if (mesh == null) return;
                finishMeshes[stage] = model = capi.Render.UploadMultiTextureMesh(mesh);
            }
            renderinfo.ModelRef = model;
        }

        // Shelves and display cases cache meshes independently of the held item renderer.
        // Include the completed stage in the key; partial progress intentionally shares it.
        public string GetMeshCacheKey(ItemSlot slot) =>
            Code + "-finish-" + (int)GeodeFinishProgress.Read(slot.Itemstack).Stage;

        public MeshData GenMesh(ItemSlot slot, ITextureAtlasAPI targetAtlas, BlockPos atBlockPos) =>
            client == null || slot.Itemstack == null || !ReferenceEquals(targetAtlas, client.BlockTextureAtlas)
                ? null! : GeodeSurfaceMeshes.Build(client, client.Tesselator, slot.Itemstack)!;

        // Only special trader offer stacks accept other host-rock variants.
        // Ordinary item matching remains unchanged, including crafting.
        public override bool Satisfies(ItemStack thisStack, ItemStack otherStack) =>
            GeodePolishedTrade.IsOffer(thisStack)
                ? GeodePolishedTrade.Matches(thisStack, otherStack)
                : base.Satisfies(thisStack, otherStack);

        private string DisplayName(ItemStack? stack = null) => Lang.Get("geodecraft:half-name",
            Lang.Get("geodecraft:size-" + Variant["size"]),
            Lang.Get("geodecraft:filling-" + Variant["filling"]),
            Lang.Get("geodecraft:mineral-" + Variant["type"]),
            GeodePolishedTrade.IsOffer(stack) ? Lang.Get("geodecraft:trade-any-rock") : Lang.Get("game:block-rock-" + Variant["rock"]));

        // Only intact, hollow large specimens share the geometry and cavity
        // of the original liquid container. Match the precise original rock
        // and mineral; never convert a solid or small specimen.
        public static AssetLocation? OriginalHalfCode(Block? block)
        {
            if (block is not BlockGeodeHalf || block.Code?.Domain != "geodecraft" ||
                block.Variant["size"] != "large" || block.Variant["filling"] != "hollow") return null;
            string? rock = block.Variant["rock"], mineral = block.Variant["type"];
            if (string.IsNullOrEmpty(rock) || string.IsNullOrEmpty(mineral)) return null;
            return new AssetLocation("geodesandgemstones", $"giantgeodeopentop-{rock}-{mineral}");
        }

        public override void GetHeldItemInfo(ItemSlot inSlot, StringBuilder dsc, IWorldAccessor world, bool withDebugInfo)
        {
            base.GetHeldItemInfo(inSlot, dsc, world, withDebugInfo);
            GeodeFinishProgress.AppendInfo(dsc, inSlot.Itemstack);
            if (GeodePolishedTrade.IsOffer(inSlot.Itemstack))
            {
                dsc.AppendLine(Lang.Get("geodecraft:trade-polished-demand"));
                return;
            }
            if (OriginalHalfCode(this) != null)
                dsc.AppendLine(Lang.Get(GeodeFinishProgress.Read(inSlot.Itemstack).HasWork
                    ? "geodecraft:half-convert-worked" : "geodecraft:half-convert-help"));
        }

        public override string GetHeldItemName(ItemStack itemStack) => DisplayName(itemStack);
        public override string GetPlacedBlockName(IWorldAccessor world, BlockPos pos) => DisplayName();

        private ItemStack StoredStack(IWorldAccessor world, BlockPos pos) =>
            (world.BlockAccessor.GetBlockEntity(pos) as BlockEntityGeodeHalf)?.GetStack() ?? new ItemStack(this);

        public override ItemStack[] GetDrops(IWorldAccessor world, BlockPos pos, IPlayer byPlayer, float multiplier = 1f) =>
            new[] { StoredStack(world, pos) };

        public override ItemStack OnPickBlock(IWorldAccessor world, BlockPos pos) => StoredStack(world, pos);
        public override bool OnBlockInteractStart(IWorldAccessor world, IPlayer byPlayer, BlockSelection blockSel)
        {
            var slot = byPlayer.InventoryManager.ActiveHotbarSlot;
            if (blockSel == null || slot == null || !slot.Empty ||
                !world.Claims.TryAccess(byPlayer, blockSel.Position, EnumBlockAccessFlags.BuildOrBreak))
                return base.OnBlockInteractStart(world, byPlayer, blockSel);
            if (world.Side == EnumAppSide.Server && world.BlockAccessor.GetBlock(blockSel.Position).BlockId == BlockId)
            {
                var recovered = StoredStack(world, blockSel.Position);
                world.BlockAccessor.SetBlock(0, blockSel.Position);
                slot.Itemstack = recovered;
                slot.MarkDirty();
            }
            return true;
        }
    }
}
