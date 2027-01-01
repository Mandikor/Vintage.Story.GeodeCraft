using System;
using System.Linq;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Vintagestory.API.Common;

namespace geodecraft.src;

public static class GeodeCreativeInventory
{
    public const string OriginalTab = "geodesandgemstones";
    public const string CraftTab = "geodecraft";

    private static JObject GetOrCreate(JObject owner, string key)
    {
        if (owner.GetValue(key, StringComparison.OrdinalIgnoreCase) is JObject existing) return existing;
        var value = new JObject();
        owner[key] = value;
        return value;
    }

    private static void AddPattern(JObject tabs, string tab, string pattern)
    {
        if (tabs[tab] is not JArray values) tabs[tab] = values = new JArray();
        if (!values.Any(v => (string?)v == pattern)) values.Add(pattern);
    }

    // Operate on loaded definitions before the game expands variants. This
    // automatically includes future assets and preserves all existing tabs.
    public static bool AddTab(JObject definition, string tab)
    {
        if (definition.GetValue("code", StringComparison.OrdinalIgnoreCase)?.Type != JTokenType.String) return false;
        // Internal multiblock nodes are not items a player should ever place.
        if (tab == CraftTab && (string?)definition["code"] == "geodefinishinginput") return false;
        var groups = definition.GetValue("variantgroups", StringComparison.OrdinalIgnoreCase) as JArray;
        // Only one inventory item per orientation, with all material variants.
        // A placed object still rotates normally using its existing behavior.
        string pattern = "*";
        if (groups != null && groups.LastOrDefault() is JObject last &&
            (string?)last.GetValue("code", StringComparison.OrdinalIgnoreCase) == "side" &&
            ((string?)last.GetValue("loadFromProperties", StringComparison.OrdinalIgnoreCase) == "abstract/horizontalorientation" ||
             last.GetValue("states", StringComparison.OrdinalIgnoreCase) is JArray states && states.Any(v => (string?)v == "north")))
            pattern = "*-north";

        var tabs = GetOrCreate(definition, "creativeinventory");
        var byType = definition.GetValue("creativeinventoryByType", StringComparison.OrdinalIgnoreCase) as JObject;
        bool originallyHidden = !tabs.Properties().Any() &&
            (byType == null || !byType.Properties().Any(p => p.Value is JObject map && map.HasValues)) &&
            definition.GetValue("creativeinventoryStacks", StringComparison.OrdinalIgnoreCase) == null;
        AddPattern(tabs, tab, pattern);
        // Version 1.22.8 combines the base and variant-specific creative maps.
        // Adding the tab to both creates duplicate stacks, so leave byType unchanged.
        if (originallyHidden)
        {
            // Adding a creative tab must not silently add formerly hidden
            // processing states to the survival handbook as well.
            var handbook = GetOrCreate(GetOrCreate(definition, "attributes"), "handbook");
            if ((bool?)handbook["include"] != true && handbook["excludeByType"] == null && handbook["exclude"] == null)
                handbook["exclude"] = true;
        }
        return true;
    }

    public static void Apply(ICoreAPI api, string tab)
    {
        int count = 0;
        foreach (string category in new[] { "blocktypes", "itemtypes" })
        foreach (var asset in api.Assets.GetMany(category, tab).Where(a => a.Location.Path.EndsWith(".json", StringComparison.OrdinalIgnoreCase)))
        {
            try
            {
                var definition = JObject.Parse(asset.ToText());
                if (!AddTab(definition, tab)) continue;
                asset.Data = Encoding.UTF8.GetBytes(definition.ToString(Formatting.None));
                asset.IsPatched = true;
                count++;
            }
            catch (JsonException ex)
            {
                api.Logger.Warning("[Geode Craft] Could not extend creative inventory for {0}: {1}", asset.Location, ex.Message);
            }
        }
        api.Logger.Notification("[Geode Craft] Creative tab {0}: added {1} collectible definitions.", tab, count);
    }

    public static void ConfigureTabOrder(ICoreAPI api)
    {
        if (api.Side != EnumAppSide.Client) return;
        var asset = api.Assets.TryGet(new AssetLocation("game:config/creativetabs.json"));
        if (asset == null) return;
        try
        {
            var config = JObject.Parse(asset.ToText());
            if (config["tabConfigs"] is not JArray tabs) return;
            foreach (var (code, order) in new[] { (OriginalTab, 0.95), (CraftTab, 0.96) })
                if (!tabs.Any(t => (string?)t["code"] == code))
                    tabs.Add(new JObject { ["code"] = code, ["listOrder"] = order });
            asset.Data = Encoding.UTF8.GetBytes(config.ToString(Formatting.None));
            asset.IsPatched = true;
        }
        catch (JsonException ex)
        {
            api.Logger.Warning("[Geode Craft] Could not set creative tab order: " + ex.Message);
        }
    }
}