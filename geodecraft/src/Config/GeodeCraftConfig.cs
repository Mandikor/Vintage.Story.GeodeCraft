using System;
using Newtonsoft.Json.Linq;
using Vintagestory.API.Common;

namespace geodecraft.src
{
    // One server-owned config governs both original processing paths.
    // Unknown keys and future schema versions are never overwritten.
    public static class GeodeCraftConfig
    {
        public const string FileName = "GeodeCraft.json";
        public const int CurrentVersion = 1;
        public const string ProcessingKey = "EnableOriginalProcessing";

        public static bool Load(ICoreAPI api)
        {
            JObject? document;
            try
            {
                document = api.LoadModConfig<JObject>(FileName);
            }
            catch (Exception ex)
            {
                api.Logger.Warning("[Geode Craft] Could not read {0}; original processing stays disabled. File retained: {1}", FileName, ex.Message);
                return false;
            }

            var normalized = Normalize(document, out bool enabled, out bool write, out string? warning);
            if (warning != null) api.Logger.Warning("[Geode Craft] " + warning);
            if (write)
            {
                try { api.StoreModConfig(normalized, FileName); }
                catch (Exception ex) { api.Logger.Warning("[Geode Craft] Could not save {0}: {1}", FileName, ex.Message); }
            }
            return enabled;
        }

        public static JObject Normalize(JObject? source, out bool enabled, out bool write, out string? warning)
        {
            var result = source == null ? new JObject() : (JObject)source.DeepClone();
            enabled = false;
            write = false;
            warning = null;

            var version = result["ConfigVersion"];
            if (version != null && (version.Type != JTokenType.Integer ||
                !int.TryParse(version.ToString(), out int parsed) || parsed < 0))
            {
                warning = "Invalid ConfigVersion; configuration retained and original processing disabled.";
                return result;
            }

            int schema = version?.Value<int>() ?? 0;
            var option = result[ProcessingKey];
            // Accept the earlier proposed grid-only key when migrating a local
            // pre-versioned configuration; the new key covers both pathways.
            if (schema < CurrentVersion && option == null)
                option = result["EnableOriginalGridRecipes"];

            if (option != null && option.Type != JTokenType.Boolean)
            {
                warning = "Invalid EnableOriginalProcessing; configuration retained and original processing disabled.";
                return result;
            }
            enabled = option?.Value<bool>() ?? false;

            if (schema > CurrentVersion)
            {
                warning = $"Configuration version {schema} is newer than supported version {CurrentVersion}; existing file retained.";
                return result;
            }
            if (schema < CurrentVersion || result[ProcessingKey] == null)
            {
                result["ConfigVersion"] = CurrentVersion;
                result[ProcessingKey] = enabled;
                write = true;
            }
            return result;
        }
    }
}
