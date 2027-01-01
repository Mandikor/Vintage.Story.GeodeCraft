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
        private string? TableSide => Block?.Variant != null && Block.Variant.TryGetValue("side", out var side) ? side : null;
        private float SafeOpeningFacing => GeodeOpeningLayout.SnapAngle(TableSide, openingFacing);
        private bool opened;
        private ItemStack[] results = Array.Empty<ItemStack>();
        private readonly Dictionary<string, Shape> looseFindShapes = new();

        private static Shape?[] GetSmallOpeningShapes(ICoreClientAPI capi, Shape? baseline, bool assembled)
        {
            // Build immutable variants on the client thread during initialization;
            // terrain tesselation must never mutate the shared closed geometry.
            string key = GetShapeCacheKey(false, assembled) + ":small-pry-release";
            if (capi.ObjectCache.TryGetValue(key, out var cached) && cached is Shape?[] ready)
                return ready;

            var shapes = new Shape?[PrySteps + 1];
            shapes[0] = baseline;
            if (baseline == null) return shapes;
            for (int step = 1; step <= PrySteps; step++)
            {
                var shape = baseline.Clone();
                var left = shape.GetElementByName("jaw-left");
                var right = shape.GetElementByName("jaw-right");
                if (left == null || right == null) break;
                double travel = GeodeOpeningLayout.SmallJawReleaseOffset(step, PrySteps);
                ShiftJaw(left, -travel, 0);
                ShiftJaw(right, travel, 0);
                shape.ResolveReferences(capi.Logger, key + "-" + step);
                shapes[step] = shape;
            }
            capi.ObjectCache[key] = shapes;
            return shapes;
        }

        private void PrepareLooseFindShapes(ICoreClientAPI capi)
        {
            foreach (string kind in new[] { "fragment", "crystal", "cluster" })
            {
                string key = "geodecraft:loose-find-shape-" + kind;
                if (!capi.ObjectCache.TryGetValue(key, out var cached) || cached is not Shape shape)
                {
                    var loaded = Shape.TryGet(capi, new AssetLocation("geodecraft:shapes/item/geode" + kind + ".json"));
                    if (loaded == null) continue;
                    loaded.ResolveReferences(capi.Logger, key);
                    capi.ObjectCache[key] = shape = loaded;
                }
                looseFindShapes[kind] = shape;
            }
        }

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
            openingFacing = GeodeOpeningLayout.Facing(TableSide, p.X - (Pos.X + 0.5), p.Z - (Pos.Z + 0.5));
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
            // A doubly fractured shell collapses at the split contact; it
            // never displays two intact halves during the prying motion.
            if (!opened && elapsed >= PryContactMs && GeodeDamage.Read(geode).Count < 2)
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
            pendingImpactAngle = SafeOpeningFacing * Math.PI / 180;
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
            ResetStrikeHold();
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
            var damage = GeodeDamage.Read(reference);
            if (!isOpened && damage.Count == 2) return false;
            var finds = results;
            int intact = 0;
            foreach (var s in finds) if (s.Block is BlockGeodeHalf) intact += s.StackSize;
            if (isOpened && intact == 0)
            {
                RenderLooseFinds(pool, tess, half, finds, size, intact);
                return true;
            }
            var mesh = isOpened ? GeodeSurfaceMeshes.Build(capi, tess, new ItemStack(half))
                : capi.TesselatorManager.GetDefaultBlockMesh(half)?.Clone();
            if (mesh == null) tess.TesselateBlock(half, out mesh);
            if (mesh == null) return false;

            float h = (size == 1 ? 2 : 6) / 16f;
            float radius = (size == 1 ? 2 : 6) / 16f;
            float fraction = Math.Clamp(step / (float)PrySteps, 0, 1);
            // Keep the hinge and displaced half within the jaw-free axis.
            // Normalize old saved opening angles as well as new interactions.
            bool separated = isOpened && intact == 1 && damage.Count > 0;
            float facing = SafeOpeningFacing;
            float yaw = (-90f - facing) * MathF.PI / 180f;
            float radians = facing * MathF.PI / 180f;
            float rear = separated ? (size == 1 ? 0.10f : 0.125f) : 0;
            var bottom = mesh.Clone();
            bottom.Rotate(0, yaw, 0);
            bottom.Translate(-MathF.Cos(radians) * rear, GeodeBaseY, -MathF.Sin(radians) * rear);
            if (!isOpened || intact >= 1) pool.AddMeshData(bottom);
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
            if (isOpened && damage.Count > 0)
                RenderLooseFinds(pool, tess, half, finds, size, intact);
            return true;
        }

        private void RenderLooseFinds(ITerrainMeshPool pool, ITesselatorAPI tess, Block textureBlock,
            ItemStack[] finds, int size, int intact)
        {
            int index = 0;
            foreach (var stack in finds)
            {
                if (stack.Item is not ItemGeodeFind item ||
                    !looseFindShapes.TryGetValue(item.Variant["kind"], out var shape)) continue;

                // Terrain meshes must use the BLOCK atlas. Item tesselation uses
                // the separate item atlas, which the terrain pool rejects and
                // repeatedly retries. The half block supplies the same mineral
                // texture codes and the correct shell material on the block atlas.
                tess.TesselateShape(textureBlock, shape, out var source);
                if (source == null) continue;
                int count = Math.Min(stack.StackSize, 4);
                for (int i = 0; i < count && index < 8; i++, index++)
                {
                    var loose = source.Clone();
                    float angle = index * 2.399963f;
                    float radius = (size == 1 ? 0.10f : 0.25f) * MathF.Sqrt((index + 1) / 8f);
                    float scale = (size == 1 ? 0.29f : 0.55f) * (0.85f + 0.1f * (index % 3));
                    float x = MathF.Cos(angle) * radius;
                    float z = MathF.Sin(angle) * radius;
                    if (intact > 0)
                    {
                        // Two staggered rows in front of the half, rather than
                        // a ring crossing its shell and mineral surface.
                        int row = index / 4, col = index % 4;
                        float forward = size == 1 ? 0.12f + row * 0.13f : 0.33f + row * 0.11f;
                        float side = (col - 1.5f) * (size == 1 ? 0.14f : 0.19f) + row * 0.055f;
                        float facing = SafeOpeningFacing * MathF.PI / 180f;
                        x = MathF.Cos(facing) * forward - MathF.Sin(facing) * side;
                        z = MathF.Sin(facing) * forward + MathF.Cos(facing) * side;
                        // The cluster has a wider footprint than loose crystals.
                        scale = item.Variant["kind"] switch
                        {
                            "cluster" => 0.17f,
                            "crystal" => 0.30f,
                            _ => 0.22f
                        };
                        if (size == 1) scale *= 0.9f;
                    }
                    loose.Scale(new Vec3f(0.5f, 0, 0.5f), scale, scale, scale);
                    loose.Rotate(0, angle, 0);
                    loose.Translate(x, GeodeBaseY, z);
                    pool.AddMeshData(loose);
                }
            }
        }
    }
}
