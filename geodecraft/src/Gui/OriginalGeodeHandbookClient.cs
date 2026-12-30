using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using HarmonyLib;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.GameContent;

namespace geodecraft.src;

// Only the client handbook is extended. Server recipe matching, materials,
// crafting results and the original mod archives remain untouched.
public sealed class OriginalGeodeHandbookClient : ModSystem
{
    private const string PatchId = "geodecraft.original-handbook";
    private Harmony? harmony;

    public override bool ShouldLoad(EnumAppSide forSide) => forSide == EnumAppSide.Client;

    public override void StartClientSide(ICoreClientAPI api)
    {
        if (api.ModLoader.IsModEnabled("geodesandgemstones") == api.ModLoader.IsModEnabled("geodesandgemstonesforked")) return;
        harmony = new Harmony(PatchId);
        var method = AccessTools.Method(typeof(CollectibleBehaviorHandbookTextAndExtraInfo), nameof(CollectibleBehaviorHandbookTextAndExtraInfo.GetHandbookInfo));
        harmony.Patch(method, postfix: new HarmonyMethod(typeof(OriginalGeodeHandbookClient), nameof(AppendRecipes)));
    }

    public override void Dispose()
    {
        harmony?.UnpatchAll(PatchId);
        harmony = null;
        base.Dispose();
    }

    // The game uses these two components for its ordinary recipe previews.
    // Bind the result to the current displayed recipe so changing the input
    // rock or wood always changes the result in lockstep.
    public static void AppendRecipes(ItemSlot inSlot, ICoreClientAPI capi, ItemStack[] allStacks,
        ActionConsumable<string> openDetailPageFor, ref RichTextComponentBase[] __result)
    {
        if (inSlot.Itemstack?.Block is not Block block) return;
        var groups = OriginalGeodeHandbook.SelectGroups(block, capi.World.GridRecipes);
        if (groups.Length == 0) return;
        bool half = block.Code.Path.StartsWith("giantgeodeopentop-", StringComparison.Ordinal);
        var components = new List<RichTextComponentBase>(__result);
        bool haveText = components.Count > 0;
        CollectibleBehaviorHandbookTextAndExtraInfo.AddHeading(components, capi,
            half ? "geodecraft:handbook-furniture-recipes" : "geodecraft:handbook-furniture-variants", ref haveText);
        Action<ItemStack> open = stack => openDetailPageFor.Invoke(GuiHandbookItemStackPage.PageCodeForStack(stack));
        foreach (var group in groups)
        {
            components.Add(new ClearFloatTextComponent(capi, 7f));
            var grid = new SlideshowGridRecipeTextComponent(capi, group, 40, EnumFloat.Inline, open, allStacks)
            { PaddingRight = 8, VerticalAlign = EnumVerticalAlign.Top };
            components.Add(grid);
            components.Add(new RichTextComponent(capi, "=", CairoFont.WhiteMediumText())
            { VerticalAlign = EnumVerticalAlign.Middle, PaddingRight = 5 });
            var result = new SlideshowItemstackTextComponent(capi, group.Select(r => r.Output!.ResolvedItemStack!).ToArray(), 40, EnumFloat.Inline, open)
            { ShowStackSize = true, VerticalAlign = EnumVerticalAlign.Middle, overrideCurrentItemStack = grid.GenerateCurrentVisibleOutputStack };
            components.Add(result);
        }
        components.Add(new ClearFloatTextComponent(capi, 3f));
        __result = components.ToArray();
    }
}
