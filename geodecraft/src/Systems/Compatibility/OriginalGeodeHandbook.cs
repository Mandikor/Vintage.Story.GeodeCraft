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

public static class OriginalGeodeHandbook
{
    private const string Domain = "geodesandgemstones";
    private const string Half = "giantgeodeopentop";
    private static readonly string[] Furniture = { "geodetable", "geodechair", "giantgeodeopendisplay" };

    // Keep detail pages for every usable variant. The native isDuplicate flag
    // hides redundant furniture entries from the search list, not direct links
    // (including the handbook hotkey on a held item).
    public static bool Reveal(JObject block)
    {
        string? kind = (string?)block["code"];
        if (kind == null || (kind != Half && !Furniture.Contains(kind)) ||
            block["attributes"]?["handbook"] is not JObject handbook) return false;

        handbook.Remove("excludeByType");
        handbook.Remove("exclude");
        if (kind == "giantgeodeopendisplay")
        {
            // Only the canonical orientation and craftable wood variants.
            handbook["excludeByType"] = new JObject
            {
                ["*-mossy-*"] = true, ["*-veryagedrotten-*"] = true,
                ["*-north"] = false, ["*"] = true
            };
        }
        if (kind != Half)
        {
            handbook["isDuplicateByType"] = new JObject { ["*-andesite-*"] = false, ["*"] = true };
            handbook["groupBy"] = new JArray(kind + (kind == "giantgeodeopendisplay" ? "-*-north" : "-*"));
        }
        return true;
    }

    public static void Apply(ICoreAPI api)
    {
        foreach (string path in new[] { "geodes/giantgeodeopentop", "furniture/geodetable", "furniture/geodechair", "furniture/giantgeodeopendisplay" })
        {
            var asset = api.Assets.TryGet(new AssetLocation(Domain, "blocktypes/" + path + ".json"));
            if (asset == null) continue;
            try
            {
                var block = JObject.Parse(asset.ToText());
                if (!Reveal(block)) continue;
                asset.Data = Encoding.UTF8.GetBytes(block.ToString(Formatting.None));
                asset.IsPatched = true;
            }
            catch (JsonException ex)
            {
                api.Logger.Warning("[Geode Craft] Could not update handbook for {0}: {1}", path, ex.Message);
            }
        }
    }

    private static string? Family(AssetLocation? code)
    {
        if (code?.Domain != Domain) return null;
        return Furniture.FirstOrDefault(kind => code.Path.StartsWith(kind + "-", StringComparison.Ordinal));
    }

    // The registered recipes, not duplicated JSON patterns, are the source of
    // truth. A held original half gets only recipes that consume that exact
    // rock/mineral. A furniture page gets alternative rocks of its own mineral
    // (and its own wood for displays). Each family has one native slideshow.
    public static GridRecipe[][] SelectGroups(Block source, IEnumerable<GridRecipe> recipes)
    {
        if (source.Code?.Domain != Domain) return Array.Empty<GridRecipe[]>();
        bool half = source.Code.Path.StartsWith(Half + "-", StringComparison.Ordinal);
        string? sourceFamily = Family(source.Code);
        if (!half && sourceFamily == null) return Array.Empty<GridRecipe[]>();

        return recipes.Where(recipe =>
        {
            var output = recipe.Output?.ResolvedItemStack?.Block;
            string? family = Family(output?.Code);
            if (family == null || output == null) return false;
            if (half)
                return recipe.ResolvedIngredients?.Any(i => i != null &&
                    (i.Code == source.Code || i.ResolvedItemStack?.Collectible.Code == source.Code)) == true;
            return family == sourceFamily && output.Variant["type"] == source.Variant["type"] &&
                (family != "giantgeodeopendisplay" || output.Variant["wood"] == source.Variant["wood"]);
        }).GroupBy(r => Family(r.Output!.ResolvedItemStack!.Block.Code))
          .OrderBy(g => Array.IndexOf(Furniture, g.Key))
          .Where(g => half || g.Count() > 1)
          .Select(g => g.ToArray()).ToArray();
    }
}
