using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Vintagestory.API.Common;

namespace geodecraft.src
{
    public static class OriginalGeodeProcessing
    {
        private const string Domain = "geodesandgemstones";
        private const string ClosedLarge = Domain + ":giantgeodeclosed-{rock}-{type}";
        private static readonly Dictionary<string, string> CrystalFiles = new()
        {
            ["amethyst.json"] = "amethyst",
            ["milkyquartz.json"] = "milkyquartz",
            ["olivine.json"] = "olivine",
            ["rosequartz.json"] = "rosequartz",
            ["smokyquartz.json"] = "smokyquartz"
        };

        // Preserve the array and indices used by other JSON patches. The
        // server recipe loader skips entries with Enabled=false.
        public static int DisableGrid(JArray recipes, string filename)
        {
            int disabled = 0;
            foreach (var recipe in recipes.OfType<JObject>())
            {
                if (recipe["ingredients"] is not JObject ingredients ||
                    recipe["output"] is not JObject output) continue;

                var entries = ingredients.Properties().Select(p => p.Value).OfType<JObject>().ToArray();
                bool hammer = entries.Any(e => (string?)e["code"] == "game:hammer-*" && (bool?)e["isTool"] == true);
                if (!hammer) continue;
                string? product = (string?)output["code"];
                if (product == null) continue;
                bool matches = false;
                if (filename == "general.json")
                {
                    matches = (product == Domain + ":smallgeode-{rock}-cracked" &&
                        entries.Any(e => (string?)e["code"] == Domain + ":smallgeode-*-closed")) ||
                        (product == Domain + ":smallgeode-{rock}-open" &&
                        entries.Any(e => (string?)e["code"] == Domain + ":smallgeode-*-cracked"));
                }
                else if (CrystalFiles.TryGetValue(filename, out string? mineral))
                {
                    string inputMineral = mineral == "milkyquartz" ? "quartz" : mineral;
                    bool giant = entries.Any(e => (string?)e["code"] is string code &&
                        code.StartsWith(Domain + ":giantgeodeopentop-", StringComparison.Ordinal) &&
                        code.EndsWith(inputMineral, StringComparison.Ordinal));
                    matches = giant && (product.StartsWith("game:crystal-" + mineral + "-", StringComparison.Ordinal) ||
                        (mineral == "milkyquartz" && product == "game:ore-quartz"));
                }

                if (!matches) continue;
                recipe["enabled"] = false;
                disabled++;
            }
            return disabled;
        }

        // The original mod opens large geodes through chisel-specific block
        // drops. Restore the intact closed geode instead of deleting the loot.
        // Leave pickaxe/shovel drops and all other blocks untouched.
        public static int DisableWorldSplitting(JObject block)
        {
            if ((string?)block["code"] != "giantgeodeclosed" || block["dropsByType"] is not JObject byType)
                return 0;

            int replaced = 0;
            foreach (var property in byType.Properties())
            {
                if (property.Value is not JArray drops) continue;
                var chisel = drops.OfType<JObject>().Where(entry =>
                    string.Equals((string?)entry["tool"], "chisel", StringComparison.OrdinalIgnoreCase)).ToArray();
                if (chisel.Length == 0) continue;
                foreach (var entry in chisel) entry.Remove();
                drops.Add(new JObject
                {
                    ["type"] = "block", ["code"] = ClosedLarge,
                    ["quantity"] = new JObject { ["avg"] = 1, ["var"] = 0 },
                    ["tool"] = "chisel", ["lastDrop"] = true
                });
                replaced++;
            }
            if (replaced > 0 && block["attributes"] is JObject attributes)
                attributes["canChisel"] = false;
            return replaced;
        }

        private static void RedirectHandbook(JObject block, string originalKey, string replacement)
        {
            if (block["attributes"]?["handbook"]?["extraSections"] is not JArray sections) return;
            foreach (var section in sections.OfType<JObject>())
                if ((string?)section["text"] == Domain + ":" + originalKey)
                    section["text"] = "geodecraft:" + replacement;
        }

        public static void Apply(ICoreAPI api)
        {
            int recipes = 0, dropGroups = 0;
            foreach (string filename in new[] { "general.json", "amethyst.json", "milkyquartz.json", "olivine.json", "rosequartz.json", "smokyquartz.json" })
                EditAsset(api, "recipes/grid/" + filename, JTokenType.Array,
                    token => recipes += DisableGrid((JArray)token, filename));

            EditAsset(api, "blocktypes/geodes/giantgeodeclosed.json", JTokenType.Object, token =>
            {
                var block = (JObject)token;
                dropGroups = DisableWorldSplitting(block);
                RedirectHandbook(block, "handbooktext-giantgeodeclosed", "handbook-original-closed-disabled");
            });
            EditAsset(api, "blocktypes/geodes/smallgeode.json", JTokenType.Object, token =>
                RedirectHandbook((JObject)token, "handbooktext-smallgeode", "handbook-original-small-disabled"));
            EditAsset(api, "blocktypes/geodes/giantgeodeopentop.json", JTokenType.Object, token =>
                RedirectHandbook((JObject)token, "handbooktext-giantgeodeopentop", "handbook-original-open-disabled"));

            api.Logger.Notification("[Geode Craft] Original processing disabled: {0} grid definitions, {1} direct chisel drop groups.", recipes, dropGroups);
            if (recipes != 38 || dropGroups != 6)
                api.Logger.Warning("[Geode Craft] Original processing assets differ from the supported baseline; review the disabled recipe/drop counts.");
        }

        private static void EditAsset(ICoreAPI api, string path, JTokenType expected, Action<JToken> edit)
        {
            var asset = api.Assets.TryGet(new AssetLocation(Domain, path));
            if (asset == null)
            {
                api.Logger.Warning("[Geode Craft] Original processing asset missing: {0}", path);
                return;
            }
            try
            {
                var token = JToken.Parse(asset.ToText());
                if (token.Type != expected)
                {
                    api.Logger.Warning("[Geode Craft] Unexpected original processing asset type: {0}", path);
                    return;
                }
                edit(token);
                asset.Data = Encoding.UTF8.GetBytes(token.ToString(Formatting.None));
                asset.IsPatched = true;
            }
            catch (JsonException ex)
            {
                api.Logger.Warning("[Geode Craft] Could not patch {0}: {1}", path, ex.Message);
            }
        }
    }
}
