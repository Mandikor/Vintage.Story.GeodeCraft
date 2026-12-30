using System;
using System.Linq;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Vintagestory.API.Common;

namespace geodecraft.src;

public static class ToolsmithAbrasives
{
    // Keep Geode Craft's item IDs valid in existing saves. When Toolsmith is
    // available, its own sandpaper replaces the duplicate basic recipe.
    public static void Apply(ICoreAPI api)
    {
        if (!api.ModLoader.IsModEnabled("toolsmith")) return;

        EditRecipes(api, "geodesandpaper.json", recipes =>
        {
            foreach (var recipe in recipes.OfType<JObject>())
                if ((string?)recipe["output"]?["code"] == "geodecraft:geodesandpaper-sand")
                    recipe["enabled"] = false;
        });
        // Finer Geode Craft papers can be converted one-for-one into Toolsmith's
        // universal paper. No competing recipes with identical ingredients.
        EditRecipes(api, "toolsmithabrasives.json", recipes =>
        {
            foreach (var recipe in recipes.OfType<JObject>()) recipe["enabled"] = true;
        });
        api.Logger.Notification("[Geode Craft] Optional Toolsmith abrasive recipes enabled.");
    }

    private static void EditRecipes(ICoreAPI api, string filename, Action<JArray> edit)
    {
        var asset = api.Assets.TryGet(new AssetLocation("geodecraft:recipes/grid/" + filename));
        if (asset == null) return;
        try
        {
            var recipes = JArray.Parse(asset.ToText());
            edit(recipes);
            asset.Data = Encoding.UTF8.GetBytes(recipes.ToString(Formatting.None));
            asset.IsPatched = true;
        }
        catch (JsonException ex)
        {
            api.Logger.Warning("[Geode Craft] Could not configure abrasive recipes {0}: {1}", filename, ex.Message);
        }
    }
}
