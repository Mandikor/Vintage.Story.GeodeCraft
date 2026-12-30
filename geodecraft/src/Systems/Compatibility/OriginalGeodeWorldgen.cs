using System;
using System.Linq;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Vintagestory.API.Common;
using Vintagestory.Common;

namespace geodecraft.src
{
    public static class OriginalGeodeWorldgen
    {
        private const string LegacyLocation = "geodesandgemstones:patches/worldgen/blockpatches/stonesshells.json";
        private const string ModernLocation = "geodesandgemstones:worldgen/blockpatches/geodes.json";

        // VS 1.22.8 replaces the legacy blockpatches.json array with arrays
        // loaded from worldgen/blockpatches/. Reuse the original definitions
        // verbatim rather than maintaining a second set of spawn rates.
        public static JArray ExtractRules(JArray patches)
        {
            var rules = new JArray();
            foreach (var patch in patches.OfType<JObject>())
            {
                if ((string?)patch["op"] != "add" || (string?)patch["path"] != "/patches/-" ||
                    (string?)patch["file"] != "game:worldgen/blockpatches.json" ||
                    (string?)patch["side"] != "server" || patch["value"] is not JObject rule ||
                    rule["blockCodes"] is not JArray codes || codes.Count == 0) continue;
                if (!codes.All(code => (string?)code is string name &&
                    (name.StartsWith("geodesandgemstones:smallgeode-", StringComparison.Ordinal) ||
                     name.StartsWith("geodesandgemstones:giantgeodeclosed-", StringComparison.Ordinal)))) continue;
                rules.Add(rule.DeepClone());
            }
            return rules;
        }

        public static void Apply(ICoreAPI api)
        {
            var target = new AssetLocation(ModernLocation);
            if (api.Assets.Exists(target)) return; // A modern rule set already exists (never duplicate it).
            var legacy = api.Assets.TryGet(new AssetLocation(LegacyLocation));
            if (legacy == null)
            {
                api.Logger.Warning("[Geode Craft] Original geode worldgen patch not found; compatibility repair was skipped.");
                return;
            }

            JArray rules;
            try
            {
                rules = ExtractRules(JArray.Parse(legacy.ToText()));
            }
            catch (JsonException ex)
            {
                api.Logger.Warning("[Geode Craft] Could not read original geode worldgen patches: " + ex.Message);
                return;
            }
            if (rules.Count == 0)
            {
                api.Logger.Warning("[Geode Craft] No original geode worldgen rules were found.");
                return;
            }

            var asset = new Asset(Encoding.UTF8.GetBytes(rules.ToString(Formatting.None)), target, legacy.Origin)
            {
                IsPatched = true
            };
            api.Assets.Add(target, asset);
            api.Logger.Notification($"[Geode Craft] Restored {rules.Count} original geode worldgen rules for Vintage Story 1.22.8; spawn rates unchanged.");
        }
    }
}
