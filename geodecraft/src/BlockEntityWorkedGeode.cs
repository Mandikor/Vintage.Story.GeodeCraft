using System;
using System.Collections.Generic;
using System.Text;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Datastructures;

namespace geodecraft.src
{
    public sealed class BlockEntityWorkedGeode : BlockEntity
    {
        private ItemStack? stored;
        private float rotation;

        public ItemStack? GetStack() => stored?.Clone() ?? (Block is BlockWorkedGeode ? new ItemStack(Block) : null);

        public override void OnBlockPlaced(ItemStack byItemStack = null!)
        {
            base.OnBlockPlaced(byItemStack);
            if (byItemStack?.Block is BlockWorkedGeode)
            {
                var copy = byItemStack.Clone();
                copy.StackSize = 1;
                stored = copy;
            }
            else if (Block is BlockWorkedGeode) stored = new ItemStack(Block);
            if (stored != null) rotation = BlockWorkedGeode.CrackMidpoint(stored) + 90f;
            if (Api?.Side == EnumAppSide.Server) MarkDirty(true);
        }

        public void FaceCrackTowards(float worldDegrees)
        {
            if (Api?.Side != EnumAppSide.Server || stored == null) return;
            rotation = BlockWorkedGeode.CrackMidpoint(stored) - worldDegrees;
            MarkDirty(true);
        }

        public override void ToTreeAttributes(ITreeAttribute tree)
        {
            base.ToTreeAttributes(tree);
            if (stored != null) tree.SetItemstack("workedGeode", stored);
            else tree.RemoveAttribute("workedGeode");
            tree.SetFloat("rotation", rotation);
        }

        public override void FromTreeAttributes(ITreeAttribute tree, IWorldAccessor resolver)
        {
            base.FromTreeAttributes(tree, resolver);
            var next = tree.GetItemstack("workedGeode");
            next?.ResolveBlockOrItem(resolver);
            stored = next;
            rotation = tree.GetFloat("rotation");
            if (!float.IsFinite(rotation)) rotation = 0;
            if (Api?.Side == EnumAppSide.Client) Api.World.BlockAccessor.MarkBlockDirty(Pos);
        }

        public override void OnStoreCollectibleMappings(Dictionary<int, AssetLocation> blockIds, Dictionary<int, AssetLocation> itemIds)
        {
            base.OnStoreCollectibleMappings(blockIds, itemIds);
            if (stored?.Block?.Code is AssetLocation code) blockIds[stored.Id] = code;
        }

        public override void OnLoadCollectibleMappings(IWorldAccessor resolver, Dictionary<int, AssetLocation> blockIds,
            Dictionary<int, AssetLocation> itemIds, int schematicSeed, bool resolveImports)
        {
            base.OnLoadCollectibleMappings(resolver, blockIds, itemIds, schematicSeed, resolveImports);
            if (stored != null && !stored.FixMapping(blockIds, itemIds, resolver)) stored = null;
        }

        public override bool OnTesselation(ITerrainMeshPool pool, ITesselatorAPI tess)
        {
            if (Api is not ICoreClientAPI capi) return base.OnTesselation(pool, tess);
            var stack = stored ?? (Block is BlockWorkedGeode ? new ItemStack(Block) : null);
            if (stack == null || BlockWorkedGeode.ReadProgress(stack).Strikes <= 0)
                return base.OnTesselation(pool, tess);
            var mesh = BlockWorkedGeode.BuildMesh(capi, tess, stack, rotation);
            if (mesh == null) return base.OnTesselation(pool, tess);
            pool.AddMeshData(mesh);
            base.OnTesselation(pool, tess);
            return true;
        }

        public override void GetBlockInfo(IPlayer forPlayer, StringBuilder dsc)
        {
            base.GetBlockInfo(forPlayer, dsc);
            if (stored != null) BlockWorkedGeode.AppendProgress(dsc, stored);
            dsc.AppendLine(Lang.Get("geodecraft:workedgeode-pickup"));
        }
    }
}
