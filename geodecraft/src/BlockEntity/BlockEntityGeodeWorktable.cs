using System;
using System.Collections.Generic;
using System.Text;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;

namespace geodecraft.src
{
    public partial class BlockEntityGeodeWorktable : BlockEntity
    {
        public const float GeodeBaseY = 14.05f / 16f;
        private const string StackKey = "geode";
        private const string ShapeCacheKey = "geodecraft:worktable-small-shape-v1";
        private const string LargeShapeCacheKey = "geodecraft:worktable-large-shape-v1";
        private const double LargeJawLift = 2.5;
        private ItemStack? geode;
        private Shape?[][] smallShapes = Array.Empty<Shape?[]>();
        private Shape?[][] largeShapes = Array.Empty<Shape?[]>();
        private Shape?[] smallOpeningShapes = Array.Empty<Shape?>();
        private long nextStrikeAllowed;
        public const int HeldStrikeDelayMs = GeodeWorkProgress.StrikeDurationMs + 150;
        private string? strikeHoldOwner;
        private long strikeHoldStarted, strikeHoldSequence;
        private bool heldStrikeReserved, holdContactCompleted;

        public bool BeginStrikeHold(IPlayer player)
        {
            EndStrikeHold(player);
            if (geode == null || opened || Prying || !HasStrikeTools(player)) return false;
            if (Api?.Side == EnumAppSide.Server && Api.World.ElapsedMilliseconds < nextStrikeAllowed) return false;
            strikeHoldOwner = player.PlayerUID;
            strikeHoldStarted = Api!.World.ElapsedMilliseconds;
            heldStrikeReserved = false;
            holdContactCompleted = Progress.Complete || Api.Side == EnumAppSide.Client;
            ++strikeHoldSequence;
            return Progress.Complete || Api.Side == EnumAppSide.Client || TryBeginStrike(player);
        }

        public bool TryBeginHeldStrike(IPlayer player, float secondsUsed)
        {
            if (strikeHoldOwner != player.PlayerUID || heldStrikeReserved || !holdContactCompleted ||
                secondsUsed < HeldStrikeDelayMs / 1000f ||
                Api!.World.ElapsedMilliseconds - strikeHoldStarted < HeldStrikeDelayMs ||
                geode == null || opened || Prying || GeodeDamage.Read(geode).Count >= 2 ||
                !HasStrikeTools(player)) return false;
            if (Api.Side == EnumAppSide.Server && !TryBeginStrike(player, damage: true)) return false;
            heldStrikeReserved = true;
            return true;
        }

        public void EndStrikeHold(IPlayer player)
        {
            if (strikeHoldOwner == player.PlayerUID) ResetStrikeHold();
        }

        private void ResetStrikeHold()
        {
            strikeHoldOwner = null;
            ++strikeHoldSequence;
        }
        private float pendingCrackStart = GeodeCrackGeometry.DefaultStart;
        private double pendingImpactAngle = -Math.PI / 2;

        public int GeodeSize => GetGeodeSize(geode);
        public GeodeWorkProgress Progress => GetProgress(geode);

        private static GeodeWorkProgress GetProgress(ItemStack? stack)
        {
            int size = GetGeodeSize(stack);
            string? rock = stack?.Block?.Variant?["rock"];
            return GeodeWorkProgress.From(size, rock, stack?.Attributes.GetInt(GeodeWorkProgress.StrikeAttribute) ?? 0);
        }

        public static bool HasStrikeTools(IPlayer player)
        {
            var hammer = player.InventoryManager.ActiveHotbarSlot;
            var chisel = player.Entity.LeftHandItemSlot;
            return hammer?.Itemstack?.Collectible?.GetTool(hammer) == EnumTool.Hammer &&
                chisel?.Itemstack?.Collectible?.GetTool(chisel) == EnumTool.Chisel;
        }

        // A click reserves one stroke. Only the server commits it, at the
        // contact frame of the already approved 35-frame animation.
        private bool TryBeginStrike(IPlayer player, bool damage = false)
        {
            if (Api?.Side != EnumAppSide.Server || geode == null || opened || Prying ||
                (damage ? Progress.Strikes == 0 || GeodeDamage.Read(geode).Count >= 2 : Progress.Complete) ||
                GeodeSize == 0 || !HasStrikeTools(player) ||
                Api.World.ElapsedMilliseconds < nextStrikeAllowed) return false;

            var world = Api.World;
            var mounted = geode;
            var hammer = player.InventoryManager.ActiveHotbarSlot.Itemstack;
            var chisel = player.Entity.LeftHandItemSlot.Itemstack;
            string uid = player.PlayerUID;
            long sequence = strikeHoldSequence;
            nextStrikeAllowed = world.ElapsedMilliseconds + GeodeWorkProgress.StrikeDurationMs;
            world.RegisterCallback(_ =>
            {
                var live = world.PlayerByUid(uid);
                if (live?.Entity == null || !live.Entity.Alive ||
                    world.BlockAccessor.GetBlockEntity(Pos) != this ||
                    !ReferenceEquals(geode, mounted) ||
                    live.Entity.Pos.Dimension != Pos.dimension ||
                    !world.Claims.TryAccess(live, Pos, EnumBlockAccessFlags.Use) ||
                    !HasStrikeTools(live) ||
                    !ReferenceEquals(live.InventoryManager.ActiveHotbarSlot.Itemstack, hammer) ||
                    !ReferenceEquals(live.Entity.LeftHandItemSlot.Itemstack, chisel)) return;
                var position = live.Entity.Pos;
                double dx = position.X - (Pos.X + 0.5), dy = position.Y - (Pos.Y + 1), dz = position.Z - (Pos.Z + 0.5);
                if (dx * dx + dy * dy + dz * dz > 36) return;
                pendingImpactAngle = dx * dx + dz * dz > 0.0001 ? Math.Atan2(dz, dx) : -Math.PI / 2;
                pendingCrackStart = Progress.Strikes == 0
                    ? GeodeCrackGeometry.AnchorForDirection(dx, dz) : GeodeCrackGeometry.DefaultStart;
                if (!CommitStrike(damage)) return;
                if (!damage && strikeHoldOwner == uid && strikeHoldSequence == sequence) holdContactCompleted = true;
                if (live.WorldData.CurrentGameMode == EnumGameMode.Survival)
                {
                    // The native API consumes one point and handles breaking
                    // and inventory synchronization at zero durability.
                    WearTool(world, live, live.InventoryManager.ActiveHotbarSlot, hammer);
                    WearTool(world, live, live.Entity.LeftHandItemSlot, chisel);
                }
            }, GeodeWorkProgress.ImpactDelayMs);
            return true;
        }

        private static void WearTool(IWorldAccessor world, IPlayer player, ItemSlot slot, ItemStack? expected)
        {
            // Do not debit replacement items if a tool-breaking behavior
            // changes the inventory during the other tool's damage event.
            if (expected?.Collectible is CollectibleObject tool &&
                ReferenceEquals(slot.Itemstack, expected) && tool.GetMaxDurability(expected) > 0)
                tool.DamageItem(world, player.Entity, slot, 1);
        }

        private bool CommitStrike(bool damage)
        {
            if (Api?.Side != EnumAppSide.Server || geode == null) return false;
            var progress = Progress;
            if (progress.Total == 0 || (damage ? progress.Strikes == 0 || GeodeDamage.Read(geode).Count >= 2 : progress.Complete)) return false;

            // Store progress on the original item so removing, breaking the
            // table, saving or moving the geode cannot reset prior work.
            var updated = geode.Clone();
            int size = GetGeodeSize(updated);
            var filling = GeodeInterior.Ensure(updated, size, Api.World.Rand);
            GeodeYield.Ensure(updated, size, Api.World.Rand);
            if (damage)
                GeodeDamage.Add(updated, progress.Strikes, Api.World.Rand);
            else updated.Attributes.SetInt(GeodeWorkProgress.StrikeAttribute, progress.Advance().Strikes);
            if (!updated.Attributes.HasAttribute(GeodeCrackGeometry.StartAngleAttribute))
                updated.Attributes.SetFloat(GeodeCrackGeometry.StartAngleAttribute, pendingCrackStart);
            geode = updated;
            MarkDirty(true);
            Api.World.PlaySoundAt(new AssetLocation("game:sounds/block/rock-hit-pickaxe.ogg"),
                Pos, GeodeBaseY - 0.5, null, true, 12, 0.65f);
            // Separate fracture layer with a slightly delayed transient in
            // the audio asset; do not replace the ordinary hammer impact.
            var crackSound = damage ? "game:sounds/block/ceramicbreak.ogg" : filling == GeodeFilling.Hollow
                ? "geodecraft:sounds/block/geode-crack-hollow.ogg"
                : "geodecraft:sounds/block/geode-crack-solid.ogg";
            Api.World.PlaySoundAt(new AssetLocation(crackSound), Pos,
                GeodeBaseY + (size == 1 ? 2 : 6) / 16.0 - 0.5, null, true, 12, 0.78f);
            SpawnImpactParticles(updated, progress);
            return true;
        }

        private void SpawnImpactParticles(ItemStack stack, GeodeWorkProgress before)
        {
            // Server-only emission at the validated contact frame. All nearby
            // clients, including the striking player, receive the same burst.
            var world = Api.World;
            int size = GetGeodeSize(stack);
            string? rock = stack.Block?.Variant?["rock"];
            var material = rock == null ? null : world.GetBlock(new AssetLocation("game", "rock-" + rock));
            if (material == null || material.BlockId == 0) material = stack.Block;

            double nx = Math.Cos(pendingImpactAngle), nz = Math.Sin(pendingImpactAngle);
            double radius = GeodeCrackGeometry.SurfaceRadius(size, pendingImpactAngle, before.Angle) + 0.025;
            var center = Pos.ToVec3d().Add(0.5 + nx * radius,
                GeodeBaseY + (size == 1 ? 2 : 6) / 16.0, 0.5 + nz * radius);
            float outwardX = (float)nx, outwardZ = (float)nz;
            float spread = size == 1 ? 0.018f : 0.028f;

            // Small solid flakes, ejected away from the contact and falling
            // under gravity. The vanilla rock block supplies its actual colors.
            var chips = new SimpleParticleProperties(size == 1 ? 5 : 8, size == 1 ? 8 : 12,
                ColorUtil.ToRgba(255, 130, 125, 115),
                center.AddCopy(-spread, -spread, -spread), center.AddCopy(spread, spread, spread),
                new Vec3f(outwardX * 0.9f - 0.65f, 0.55f, outwardZ * 0.9f - 0.65f),
                new Vec3f(outwardX * 0.9f + 0.65f, 1.65f, outwardZ * 0.9f + 0.65f),
                0.65f, 1f, 0.18f, size == 1 ? 0.38f : 0.55f, EnumParticleModel.Cube)
            {
                ColorByBlock = material,
                Bounciness = 0.25f,
                SizeEvolve = EvolvingNatFloat.create(EnumTransformFunction.LINEAR, -0.12f)
            };
            world.SpawnParticles(chips);

            // Fine, brief dust rather than a large smoke cloud.
            var dust = new SimpleParticleProperties(size == 1 ? 4 : 6, size == 1 ? 7 : 10,
                ColorUtil.ToRgba(255, 155, 150, 140),
                center.AddCopy(-spread, -spread, -spread), center.AddCopy(spread, spread, spread),
                new Vec3f(outwardX * 0.35f - 0.25f, 0.15f, outwardZ * 0.35f - 0.25f),
                new Vec3f(outwardX * 0.35f + 0.25f, 0.55f, outwardZ * 0.35f + 0.25f),
                0.42f, 0.12f, 0.12f, 0.27f, EnumParticleModel.Quad)
            {
                ColorByBlock = material,
                OpacityEvolve = EvolvingNatFloat.create(EnumTransformFunction.LINEAR, -255f),
                SizeEvolve = EvolvingNatFloat.create(EnumTransformFunction.LINEAR, 0.12f)
            };
            world.SpawnParticles(dust);
        }

        // Accept closed originals and Geode Craft's own partially worked
        // blocks, never opened or wrapped trader specimens.
        public static int GetGeodeSize(ItemStack? stack)
        {
            if (stack?.Block is BlockWorkedGeode worked) return worked.Size;
            var code = stack?.Block?.Code;
            if (code == null || code.Domain != "geodesandgemstones") return 0;
            if (code.Path.StartsWith("smallgeode-", StringComparison.Ordinal) &&
                (code.Path.EndsWith("-closed", StringComparison.Ordinal) ||
                 code.Path.EndsWith("-cracked", StringComparison.Ordinal))) return 1;
            return code.Path.StartsWith("giantgeodeclosed-", StringComparison.Ordinal) ? 2 : 0;
        }

        public override void Initialize(ICoreAPI api)
        {
            base.Initialize(api);
            if (api is not ICoreClientAPI capi) return;

            bool assembled = Block.Code.Path.StartsWith("geodeworktableassembled-", StringComparison.Ordinal);
            smallShapes = GetResistanceShapes(capi, false, 4, assembled);
            largeShapes = GetResistanceShapes(capi, true, 6, assembled);
            smallOpeningShapes = GetSmallOpeningShapes(capi, smallShapes[0][0], assembled);
            stationaryTableShape = SelectTablePart(capi, smallShapes[0][0], false);
            PrepareLooseFindShapes(capi);
            if (geode != null && !opened) UpdateTurn(capi, null, default, initialLoad: true);
        }

        private static Shape?[][] GetResistanceShapes(ICoreClientAPI capi, bool large, int basePositions, bool assembled)
        {
            // Four resistance levels, one angular position per required strike.
            // Shared cached shape arrays are immutable after construction.
            var variants = new Shape?[4][];
            for (int resistance = 1; resistance <= variants.Length; resistance++)
            {
                int steps = basePositions * resistance;
                string key = GetShapeCacheKey(large, assembled) + ":steps-" + steps;
                if (capi.ObjectCache.TryGetValue(key, out var cached) && cached is Shape?[] ready)
                    variants[resistance - 1] = ready;
                else
                    capi.ObjectCache[key] = variants[resistance - 1] = GetRotatedShapes(capi, large, steps, assembled);
            }
            return variants;
        }

        private Shape?[] GetTurnShapes(int size, GeodeWorkProgress progress)
        {
            var variants = size == 1 ? smallShapes : size == 2 ? largeShapes : Array.Empty<Shape?[]>();
            int i = progress.HitsPerPosition - 1;
            return i >= 0 && i < variants.Length ? variants[i] : Array.Empty<Shape?>();
        }

        private static Shape?[] GetRotatedShapes(ICoreClientAPI capi, bool large, int positions, bool assembled)
        {
            var shapes = new Shape?[positions];
            var baseline = GetWorktableShape(capi, large, assembled);
            shapes[0] = baseline;
            if (baseline == null) return shapes;
            for (int i = 1; i < positions; i++)
            {
                string key = GetShapeCacheKey(large, assembled) + ":turn-" + positions + "-" + i;
                if (capi.ObjectCache.TryGetValue(key, out var cached) && cached is Shape ready)
                {
                    shapes[i] = ready;
                    continue;
                }
                var rotated = baseline.Clone();
                var platter = rotated.GetElementByName("turntable");
                if (platter == null) continue;
                // The turntable root pivots at (8,13,8); all jaws, rails and
                // ornament children inherit this additional Y rotation.
                platter.RotationY += i * (360.0 / positions);
                rotated.ResolveReferences(capi.Logger, key);
                capi.ObjectCache[key] = rotated;
                shapes[i] = rotated;
            }
            return shapes;
        }

        private static string GetShapeCacheKey(bool large, bool assembled) =>
            (large ? LargeShapeCacheKey : ShapeCacheKey) + (assembled ? ":assembled" : "");

        private static Shape? GetWorktableShape(ICoreClientAPI capi, bool large, bool assembled)
        {
            // Independent, cached shapes: the default block mesh is never mutated.
            string cacheKey = GetShapeCacheKey(large, assembled);
            if (capi.ObjectCache.TryGetValue(cacheKey, out var cached) && cached is Shape shape)
                return shape;

            string asset = assembled ? "geodeworktableassembled" : "geodeworktable";
            var model = Shape.TryGet(capi, new AssetLocation($"geodecraft:shapes/block/{asset}.json"));
            if (model == null) return null;
            var left = model.GetElementByName("jaw-left");
            var right = model.GetElementByName("jaw-right");
            var turntable = model.GetElementByName("turntable");
            if (left?.From == null || left.To == null || right?.From == null ||
                right.To == null || turntable?.Children == null)
            {
                capi.Logger.Warning("[Geode Craft] Worktable jaw elements missing; using default table model.");
                return null;
            }

            if (large)
            {
                // Large geodes have recessed bottoms. Lift the pads to the side wall,
                // using two raised rails on the existing front and rear guides.
                var children = new List<ShapeElement>(turntable.Children);
                AddRaisedRail(children, left, "left");
                AddRaisedRail(children, right, "right");
                turntable.Children = children.ToArray();
                ShiftJaw(left, 0, LargeJawLift);
                ShiftJaw(right, 0, LargeJawLift);
            }
            else
            {
                ShiftJaw(left, GeodeOpeningLayout.SmallJawTravel, 0);
                ShiftJaw(right, -GeodeOpeningLayout.SmallJawTravel, 0);
            }

            model.ResolveReferences(capi.Logger, cacheKey);
            capi.ObjectCache[cacheKey] = model;
            return model;
        }

        private static void AddRaisedRail(List<ShapeElement> children, ShapeElement jaw, string side)
        {
            var from = jaw.From!;
            var to = jaw.To!;
            double railTop = from[1] + LargeJawLift;
            const double railThickness = 0.45;

            // Rail and two feet are fixed to the platter, outside the geode footprint.
            AddRailPart(children, jaw, "raised-rail-" + side,
                from[0], railTop - railThickness, from[2],
                to[0], railTop, to[2]);
            AddRailPart(children, jaw, "raised-rail-" + side + "-front-foot",
                from[0] + 0.1, from[1], from[2],
                to[0] - 0.1, railTop - railThickness, from[2] + 0.65);
            AddRailPart(children, jaw, "raised-rail-" + side + "-rear-foot",
                from[0] + 0.1, from[1], to[2] - 0.65,
                to[0] - 0.1, railTop - railThickness, to[2]);
        }

        private static void AddRailPart(List<ShapeElement> children, ShapeElement template,
            string name, double x1, double y1, double z1, double x2, double y2, double z2)
        {
            var part = template.Clone();
            part.Name = name;
            part.Children = null;
            part.From = new[] { x1, y1, z1 };
            part.To = new[] { x2, y2, z2 };
            part.RotationOrigin = new[] { x1, y1, z1 };
            children.Add(part);
        }

        private static void ShiftJaw(ShapeElement jaw, double xOffset, double yOffset)
        {
            jaw.From![0] += xOffset;
            jaw.To![0] += xOffset;
            jaw.From[1] += yOffset;
            jaw.To[1] += yOffset;
            if (jaw.RotationOrigin != null)
            {
                jaw.RotationOrigin[0] += xOffset;
                jaw.RotationOrigin[1] += yOffset;
            }
            // Children are relative to the parent and follow automatically.
        }
        public bool TryConvertHalf(IPlayer player, ItemSlot slot)
        {
            if (Api?.Side != EnumAppSide.Server || geode != null || opened || Prying || slot.Empty ||
                player.Entity?.Alive != true || player.Entity.Pos.Dimension != Pos.dimension ||
                !ReferenceEquals(player.InventoryManager.ActiveHotbarSlot, slot) ||
                !player.Entity.Controls.Sneak ||
                Api.World.BlockAccessor.GetBlockEntity(Pos) != this ||
                !Api.World.Claims.TryAccess(player, Pos, EnumBlockAccessFlags.Use) ||
                Api.World.BlockAccessor.GetBlock(Pos.UpCopy()).BlockId != 0) return false;

            var position = player.Entity.Pos;
            double dx = position.X - (Pos.X + 0.5), dy = position.Y - (Pos.Y + 1), dz = position.Z - (Pos.Z + 0.5);
            if (dx * dx + dy * dy + dz * dz > 36) return false;

            var targetCode = BlockGeodeHalf.OriginalHalfCode(slot.Itemstack?.Block);
            if (targetCode == null || GeodeFinishProgress.Read(slot.Itemstack).HasWork) return false;
            var target = Api.World.GetBlock(targetCode);
            if (target == null || target.BlockId == 0) return false;

            // Resolve the original collectible before consuming anything.
            // Exactly one intact half is exchanged for one empty container.
            var output = new ItemStack(target, 1);
            if (slot.TakeOut(1) == null) return false;
            if (slot.Empty) slot.Itemstack = output;
            else if (!player.InventoryManager.TryGiveItemstack(output, true) && output.StackSize > 0)
                Api.World.SpawnItemEntity(output, Pos.ToVec3d().Add(0.5, 1, 0.5));
            slot.MarkDirty();
            return true;
        }

        public bool TryInsert(ItemSlot slot)
        {
            if (Api?.Side != EnumAppSide.Server || geode != null || opened || Prying || slot.Empty ||
                GetGeodeSize(slot.Itemstack) == 0) return false;

            // Both sizes protrude above the table; do not insert into an occupied space.
            if (Api.World.BlockAccessor.GetBlock(Pos.UpCopy()).BlockId != 0) return false;

            var taken = slot.TakeOut(1);
            if (taken == null) return false;
            if (taken.Block?.Code is AssetLocation code && code.Domain == "geodesandgemstones" &&
                code.Path.StartsWith("smallgeode-", StringComparison.Ordinal) &&
                code.Path.EndsWith("-cracked", StringComparison.Ordinal))
            {
                // A specimen scored before installing this add-on is still
                // usable after its original grid-opening recipe is disabled.
                var progress = GetProgress(taken);
                taken.Attributes.SetInt(GeodeWorkProgress.StrikeAttribute, Math.Max(progress.Strikes, progress.Total / 2));
                if (!taken.Attributes.HasAttribute(GeodeCrackGeometry.StartAngleAttribute))
                    taken.Attributes.SetFloat(GeodeCrackGeometry.StartAngleAttribute, GeodeCrackGeometry.DefaultStart);
                GeodeYield.Ensure(taken, 1, Api.World.Rand);
                taken = BlockWorkedGeode.AsWorked(Api.World, taken);
            }
            geode = taken;
            ResetStrikeHold();
            nextStrikeAllowed = 0;
            slot.MarkDirty();
            MarkDirty(true);
            return true;
        }

        public bool TryTake(ItemSlot slot)
        {
            if (Api?.Side != EnumAppSide.Server || geode == null || opened || Prying || !slot.Empty ||
                geode.Collectible == null || Api.World.ElapsedMilliseconds < nextStrikeAllowed) return false;

            slot.Itemstack = BlockWorkedGeode.AsWorked(Api.World, geode);
            geode = null;
            ResetStrikeHold();
            slot.MarkDirty();
            MarkDirty(true);
            return true;
        }

        public override void ToTreeAttributes(ITreeAttribute tree)
        {
            base.ToTreeAttributes(tree);
            if (geode != null) tree.SetItemstack(StackKey, geode);
            else tree.RemoveAttribute(StackKey);
            WriteOpenState(tree);
            // Optional reference-export consumers can use the current platter angle.
            tree.SetFloat("worktableAngleDegrees", Progress.Angle);
            tree.SetFloat("worktableCrackStartDegrees",
                geode?.Attributes.GetFloat(GeodeCrackGeometry.StartAngleAttribute, GeodeCrackGeometry.DefaultStart) ?? GeodeCrackGeometry.DefaultStart);
        }

        public override void FromTreeAttributes(ITreeAttribute tree, IWorldAccessor resolver)
        {
            base.FromTreeAttributes(tree, resolver);
            var previous = geode;
            var before = Progress;
            geode = tree.GetItemstack(StackKey);
            geode?.ResolveBlockOrItem(resolver);
            ReadOpenState(tree, resolver);
            if (Api is ICoreClientAPI capi)
                UpdateTurn(capi, previous, before);
        }

        public override void OnStoreCollectibleMappings(Dictionary<int, AssetLocation> blockIds,
            Dictionary<int, AssetLocation> itemIds)
        {
            base.OnStoreCollectibleMappings(blockIds, itemIds);
            if (geode?.Block?.Code is AssetLocation code)
                blockIds[geode.Id] = code;
            foreach (var stack in results)
            {
                if (stack.Block?.Code is AssetLocation blockCode) blockIds[stack.Id] = blockCode;
                else if (stack.Item?.Code is AssetLocation itemCode) itemIds[stack.Id] = itemCode;
            }
        }

        public override void OnLoadCollectibleMappings(IWorldAccessor resolver,
            Dictionary<int, AssetLocation> blockIds, Dictionary<int, AssetLocation> itemIds,
            int schematicSeed, bool resolveImports)
        {
            base.OnLoadCollectibleMappings(resolver, blockIds, itemIds, schematicSeed, resolveImports);
            if (geode != null && !geode.FixMapping(blockIds, itemIds, resolver))
                geode = null;
            var mapped = new List<ItemStack>();
            foreach (var stack in results)
                if (stack.FixMapping(blockIds, itemIds, resolver)) mapped.Add(stack);
            results = mapped.ToArray();
        }

        public override void OnBlockBroken(IPlayer byPlayer = null!)
        {
            if (Api?.Side == EnumAppSide.Server)
            {
                if (opened)
                {
                    var drops = results;
                    results = Array.Empty<ItemStack>();
                    opened = false;
                    geode = null;
                    foreach (var drop in drops)
                        if (drop.Collectible != null)
                            Api.World.SpawnItemEntity(drop, Pos.ToVec3d().Add(0.5, 0.9, 0.5));
                }
                else if (geode != null)
                {
                    var drop = BlockWorkedGeode.AsWorked(Api.World, geode);
                    geode = null;
                    if (drop.Collectible != null)
                        Api.World.SpawnItemEntity(drop, Pos.ToVec3d().Add(0.5, 0.9, 0.5));
                }
            }
            base.OnBlockBroken(byPlayer);
        }

        public override void GetBlockInfo(IPlayer forPlayer, StringBuilder dsc)
        {
            base.GetBlockInfo(forPlayer, dsc);
            if (opened)
            {
                dsc.AppendLine(Lang.Get("geodecraft:worktable-opened"));
                foreach (var stack in results)
                    dsc.AppendLine($"{stack.StackSize}x {stack.GetName()}");
                return;
            }
            if (geode?.Collectible == null)
            {
                dsc.AppendLine(Lang.Get("geodecraft:worktable-empty"));
                if (BlockGeodeHalf.OriginalHalfCode(forPlayer.InventoryManager.ActiveHotbarSlot?.Itemstack?.Block) != null)
                    dsc.AppendLine(Lang.Get("geodecraft:half-convert-help"));
            }
            else
            {
                dsc.AppendLine(Lang.Get("geodecraft:worktable-occupied", geode.GetName()));
                var p = Progress;
                if (p.Complete)
                    dsc.AppendLine(Lang.Get("geodecraft:worktable-complete"));
                else if (p.Total > 0)
                    dsc.AppendLine(Lang.Get("geodecraft:worktable-progress", p.Strikes, p.Total));
                BlockWorkedGeode.AppendDamage(dsc, geode);
            }
        }

        public override bool OnTesselation(ITerrainMeshPool pool, ITesselatorAPI tess)
        {
            if (Api is not ICoreClientAPI capi) return base.OnTesselation(pool, tess);

            // Snapshot the stack reference so a network update cannot change the render half-way.
            ItemStack? stack = geode;
            int size = GetGeodeSize(stack);
            var progress = GetProgress(stack);
            if (hideMovingParts && size != 0 && stationaryTableShape != null)
            {
                tess.TesselateShape(Block, stationaryTableShape, out var stationary, Block.Shape.RotateXYZCopy);
                if (stationary != null)
                {
                    pool.AddMeshData(stationary);
                    return true;
                }
            }
            int step = openingStep;
            bool open = opened;
            bool replaceDefault = false;
            var variants = GetTurnShapes(size, progress);
            Shape? tableShape = variants.Length > progress.RotationIndex ? variants[progress.RotationIndex] : null;
            // Small geodes use the closed-in jaw geometry while scoring.
            // During prying, replace it with a prebuilt release step.
            if (size == 1 && (open || step > 0) && smallOpeningShapes.Length > PrySteps)
                tableShape = smallOpeningShapes[open ? PrySteps : Math.Clamp(step, 0, PrySteps)];
            if (tableShape != null)
            {
                tess.TesselateShape(Block, tableShape, out var tableMesh, Block.Shape.RotateXYZCopy);
                if (tableMesh != null)
                {
                    pool.AddMeshData(tableMesh);
                    replaceDefault = true;
                }
            }

            if (size != 0 && stack != null && (open || step > 0) &&
                RenderOpened(capi, pool, tess, stack, size, step, open))
                return base.OnTesselation(pool, tess) || replaceDefault;

            if (size != 0 && stack?.Block is Block geodeBlock)
            {
                var itemMesh = capi.TesselatorManager.GetDefaultBlockMesh(geodeBlock)?.Clone();
                if (itemMesh == null) tess.TesselateBlock(geodeBlock, out itemMesh);
                if (itemMesh != null)
                {
                    itemMesh.Rotate(0, progress.Angle * (float)Math.PI / 180f, 0);
                    itemMesh.Translate(0, GeodeBaseY, 0);
                    pool.AddMeshData(itemMesh);
                }

                // Recreate the surface trace from the same immutable progress
                // snapshot as the mounted geode; it travels with the platter.
                if (progress.Strikes > 0)
                {
                    float start = stack.Attributes.GetFloat(GeodeCrackGeometry.StartAngleAttribute, GeodeCrackGeometry.DefaultStart);
                    var crackShape = GeodeCrackGeometry.Build(size, progress.Strikes, progress.Total, start, GeodeDamage.Read(stack));
                    if (crackShape != null)
                    {
                        tess.TesselateShape(Block, crackShape, out var crackMesh);
                        if (crackMesh != null)
                        {
                            crackMesh.Rotate(0, progress.Angle * (float)Math.PI / 180f, 0);
                            crackMesh.Translate(0, GeodeBaseY, 0);
                            pool.AddMeshData(crackMesh);
                        }
                    }
                }
            }

            return base.OnTesselation(pool, tess) || replaceDefault;
        }
    }
}
