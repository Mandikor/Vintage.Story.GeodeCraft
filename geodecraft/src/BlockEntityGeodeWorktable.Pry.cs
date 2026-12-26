using System;
using System.Collections.Generic;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;

namespace geodecraft.src
{
    public partial class BlockEntityGeodeWorktable
    {
        public const int PryDurationMs = 2000;
        private const int PryContactMs = 800;
        private const int PrySplitMs = 1300;
        private const int PrySteps = 6;
        private const string OpenedKey = "geodeOpened";
        private const string ResultKey = "geodeResults";
        private string? pryPlayer;
        private ItemStack? pryStack, pryTool;
        private long pryStarted, prySequence;
        private int openingStep;
        private float openingFacing;
        private bool opened;
        private ItemStack[] results = Array.Empty<ItemStack>();

        public bool Opened => opened;
        public bool Prying => pryPlayer != null;
        public bool ShowingOpenGeode => opened || openingStep > 0;
        public bool CanPry => !opened && geode != null && Progress.Complete;

        public static bool HasPryTools(IPlayer player)
        {
            var slot = player.InventoryManager.ActiveHotbarSlot;
            return slot?.Itemstack?.Collectible?.GetTool(slot) == EnumTool.Chisel &&
                player.Entity.LeftHandItemSlot.Empty;
        }

        public bool TryBeginPry(IPlayer player)
        {
            if (Api?.Side != EnumAppSide.Server || !CanPry || Prying ||
                !HasPryTools(player) || Api.World.ElapsedMilliseconds < nextStrikeAllowed)
                return false;

            var world = Api.World;
            // Old already-scored specimens acquire a potential once, at their
            // first opening attempt; inserting/removing never rerolls it.
            GeodeYield.Ensure(geode!, GeodeSize, world.Rand);
            if (GeodeYield.Resolve(world, geode!) == null) return false;
            pryPlayer = player.PlayerUID;
            pryTool = player.InventoryManager.ActiveHotbarSlot.Itemstack;
            pryStack = geode;
            pryStarted = world.ElapsedMilliseconds;
            var p = player.Entity.Pos;
            openingFacing = GeodeCrackGeometry.AnchorForDirection(p.X - (Pos.X + 0.5), p.Z - (Pos.Z + 0.5));
            openingStep = 0;
            MarkDirty(true);

            // An abandoned interaction cannot lock this worktable indefinitely.
            long sequence = ++prySequence;
            world.RegisterCallback(_ =>
            {
                if (world.BlockAccessor.GetBlockEntity(Pos) == this && sequence == prySequence)
                    ClearPry();
            }, PryDurationMs + 500);
            return true;
        }

        private bool ValidPryPlayer(IPlayer player)
        {
            if (player.PlayerUID != pryPlayer || player.Entity == null ||
                !player.Entity.Alive || player.Entity.Pos.Dimension != Pos.dimension ||
                !ReferenceEquals(geode, pryStack) ||
                !HasPryTools(player) ||
                !ReferenceEquals(pryTool, player.InventoryManager.ActiveHotbarSlot.Itemstack) ||
                !Api.World.Claims.TryAccess(player, Pos, EnumBlockAccessFlags.Use))
                return false;
            var p = player.Entity.Pos;
            double x = p.X - (Pos.X + 0.5), y = p.Y - (Pos.Y + 1), z = p.Z - (Pos.Z + 0.5);
            return x*x + y*y + z*z <= 36;
        }

        public bool ContinuePry(IPlayer player)
        {
            if (Api?.Side != EnumAppSide.Server || player.PlayerUID != pryPlayer) return false;
            if (!ValidPryPlayer(player))
            {
                ClearPry();
                return false;
            }

            long elapsed = Api.World.ElapsedMilliseconds - pryStarted;
            if (!opened && elapsed >= PryContactMs)
            {
                int step = Math.Clamp(1 + (int)((elapsed - PryContactMs) * PrySteps / (PrySplitMs - PryContactMs)), 1, PrySteps);
                if (step != openingStep)
                {
                    openingStep = step;
                    MarkDirty(true);
                }
            }

            if (!opened && elapsed >= PrySplitMs)
            {
                if (!CommitPry(player))
                {
                    ClearPry();
                    return false;
                }
            }

            if (elapsed < PryDurationMs) return true;
            ClearPry();
            return false;
        }

        private bool FinalizeOpening()
        {
            if (Api?.Side != EnumAppSide.Server || opened || geode == null || !Progress.Complete)
                return false;
            var resolved = GeodeYield.Resolve(Api.World, geode);
            if (resolved == null || resolved.Count == 0) return false;

            // Store the actual reward before it can ever be collected. The
            // original mounted stack is now only the render reference.
            results = resolved.ToArray();
            opened = true;
            openingStep = PrySteps;
            MarkDirty(true);
            return true;
        }

        private bool CommitPry(IPlayer player)
        {
            if (!FinalizeOpening()) return false;
            // Successful opening has its own longer fracture and debris sound,
            // selected from the same persistent interior used for the yield.
            var splitSound = GeodeInterior.Read(geode!) == GeodeFilling.Hollow
                ? "geodecraft:sounds/block/geode-split-hollow.ogg"
                : "geodecraft:sounds/block/geode-split-solid.ogg";
            Api.World.PlaySoundAt(new AssetLocation(splitSound),
                Pos, GeodeBaseY + (GeodeSize == 1 ? 2 : 6) / 16.0 - 0.5, null, true, 12, GeodeSize == 1 ? 0.72f : 0.85f);
            pendingImpactAngle = openingFacing * Math.PI / 180;
            SpawnImpactParticles(geode!, Progress);
            if (player.WorldData.CurrentGameMode == EnumGameMode.Survival)
                WearTool(Api.World, player, player.InventoryManager.ActiveHotbarSlot, pryTool);
            return true;
        }

        public void EndPry(IPlayer player)
        {
            if (Api?.Side == EnumAppSide.Server && player.PlayerUID == pryPlayer)
                ClearPry();
        }

        private void ClearPry()
        {
            pryPlayer = null;
            pryTool = pryStack = null;
            ++prySequence;
            if (!opened && openingStep != 0)
            {
                openingStep = 0;
                MarkDirty(true);
            }
        }

        public bool CollectResults(IPlayer player, ItemSlot slot)
        {
            if (Api?.Side != EnumAppSide.Server || !opened || Prying || !slot.Empty) return false;
            var collected = results;
            results = Array.Empty<ItemStack>();
            opened = false;
            openingStep = 0;
            geode = null;
            MarkDirty(true);
            // Give each stack once, dropping only the remainder if inventory is full.
            foreach (var stack in collected)
            {
                if (stack?.Collectible == null || stack.StackSize <= 0) continue;
                if (!player.InventoryManager.TryGiveItemstack(stack, true) && stack.StackSize > 0)
                    Api.World.SpawnItemEntity(stack, Pos.ToVec3d().Add(0.5, 1, 0.5));
            }
            return true;
        }

        private void WriteOpenState(ITreeAttribute tree)
        {
            tree.SetBool(OpenedKey, opened);
            tree.SetInt("openingStep", openingStep);
            tree.SetFloat("openingFacing", openingFacing);
            var contents = new TreeAttribute();
            contents.SetInt("count", results.Length);
            for (int i = 0; i < results.Length; i++)
                contents.SetItemstack("result" + i, results[i]);
            tree[ResultKey] = contents;
        }

        private void ReadOpenState(ITreeAttribute tree, IWorldAccessor resolver)
        {
            opened = tree.GetBool(OpenedKey);
            openingFacing = tree.GetFloat("openingFacing", GeodeCrackGeometry.DefaultStart);
            openingStep = opened ? PrySteps : resolver.Side == EnumAppSide.Client
                ? Math.Clamp(tree.GetInt("openingStep"), 0, PrySteps) : 0;
            var list = new List<ItemStack>();
            var contents = tree.GetTreeAttribute(ResultKey);
            if (opened && contents != null)
            {
                int count = Math.Clamp(contents.GetInt("count"), 0, 5);
                for (int i = 0; i < count; i++)
                {
                    var item = contents.GetItemstack("result" + i);
                    if (item != null)
                    {
                        item.ResolveBlockOrItem(resolver);
                        if (item.Collectible != null) list.Add(item);
                    }
                }
            }
            results = list.ToArray();
        }

        private bool RenderOpened(ICoreClientAPI capi, ITerrainMeshPool pool, ITesselatorAPI tess,
            ItemStack reference, int size, int step, bool isOpened)
        {
            var half = GeodeYield.HalfBlock(capi.World, reference);
            if (half == null) return false;
            var mesh = capi.TesselatorManager.GetDefaultBlockMesh(half)?.Clone();
            if (mesh == null) tess.TesselateBlock(half, out mesh);
            if (mesh == null) return false;

            float h = (size == 1 ? 2 : 6) / 16f;
            float radius = (size == 1 ? 2 : 6) / 16f;
            float fraction = Math.Clamp(step / (float)PrySteps, 0, 1);
            // Align the hinge to the far side relative to the person prying.
            float yaw = (-90f - openingFacing) * MathF.PI / 180f;
            var bottom = mesh.Clone();
            bottom.Rotate(0, yaw, 0);
            bottom.Translate(0, GeodeBaseY, 0);
            pool.AddMeshData(bottom);

            int intact = 0;
            foreach (var s in results) if (s.Block is BlockGeodeHalf) intact += s.StackSize;
            if (!isOpened || intact >= 2)
            {
                // Both halves start in the original silhouette. Rotate the lid
                // about the rear edge so its near side visibly opens.
                var lid = mesh.Clone();
                lid.Rotate(new Vec3f(0.5f, h, 0.5f), MathF.PI, 0, 0);
                lid.Rotate(new Vec3f(0.5f, h, 0.5f + radius), fraction * 38f * MathF.PI / 180f, 0, 0);
                lid.Rotate(0, yaw, 0);
                lid.Translate(0, GeodeBaseY + 0.015f * fraction, 0);
                pool.AddMeshData(lid);
            }
            return true;
        }
    }
}
