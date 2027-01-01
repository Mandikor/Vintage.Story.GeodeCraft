using System;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;

namespace geodecraft.src;

// The vanilla wrench consumes its held-interact event even when no rotatable
// block is found. Handle only our own controller / its upper multiblock cell;
// all other wrench interactions are left entirely to the original game.
public sealed class GeodeDisplayWrench : ModSystem
{
    private const string PatchId = "geodecraft.display-wrench";
    private static readonly object Sync = new();
    private static Harmony? patch;
    private static int users;
    private bool registered;

    public override void Start(ICoreAPI api)
    {
        lock (Sync)
        {
            if (patch == null)
            {
                var h = new Harmony(PatchId);
                h.Patch(AccessTools.Method(typeof(ItemWrench), nameof(ItemWrench.OnHeldInteractStart)),
                    prefix: new HarmonyMethod(typeof(GeodeDisplayWrench), nameof(BeforeWrenchInteract)));
                patch = h;
            }
            users++;
            registered = true;
        }
    }

    public override void Dispose()
    {
        lock (Sync)
        {
            if (!registered) return;
            registered = false;
            if (--users == 0)
            {
                patch?.UnpatchAll(PatchId);
                patch = null;
            }
        }
        base.Dispose();
    }

    public static BlockEntityGeodeDisplayStand? ResolveStand(IBlockAccessor accessor, BlockPos selected)
    {
        BlockPos pos = selected;
        Block block = accessor.GetBlock(pos);
        if (block is BlockMultiblock proxy)
        {
            pos = pos.AddCopy(proxy.OffsetInv);
            // These stands occupy only the controller and the cell immediately above.
            if (!selected.Equals(pos.UpCopy())) return null;
            block = accessor.GetBlock(pos);
        }
        return block is BlockGeodeDisplayStand ? accessor.GetBlockEntity(pos) as BlockEntityGeodeDisplayStand : null;
    }

    public static bool BeforeWrenchInteract(ItemSlot slot, EntityAgent byEntity, BlockSelection blockSel,
        bool firstEvent, ref EnumHandHandling handling)
    {
        if (blockSel == null || byEntity is not EntityPlayer entity || entity.Player is not {} player ||
            slot.Itemstack?.Collectible is not ItemWrench || slot.Itemstack.Collectible.Code.Domain != "game" ||
            !ReferenceEquals(slot, player.InventoryManager.ActiveHotbarSlot)) return true;
        var world = entity.World;
        var stand = ResolveStand(world.BlockAccessor, blockSel.Position);
        if (stand == null) return true;

        // Only a new right click changes the angle. Both cells obey protection.
        handling = EnumHandHandling.PreventDefault;
        if (!firstEvent || !entity.Alive || entity.Pos.Dimension != stand.Pos.dimension ||
            entity.Pos.XYZ.DistanceTo(stand.Pos.ToVec3d().Add(.5, .8, .5)) > 6 ||
            !world.Claims.TryAccess(player, stand.Pos, EnumBlockAccessFlags.Use) ||
            !world.Claims.TryAccess(player, stand.Pos.UpCopy(), EnumBlockAccessFlags.Use)) return false;

        if (world.Side == EnumAppSide.Server)
        {
            if (stand.TryStepTilt())
                world.PlaySoundAt(new AssetLocation("game:sounds/block/heavymetal-hit"), stand.Pos.X+.5, stand.Pos.Y+1, stand.Pos.Z+.5, null, true, 12, .28f);
        }
        else if (world is IClientWorldAccessor clientWorld)
            clientWorld.Player.TriggerFpAnimation(EnumHandInteract.HeldItemInteract);
        return false;
    }
}
