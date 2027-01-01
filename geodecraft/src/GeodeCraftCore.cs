using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Vintagestory.API.Common;

namespace geodecraft.src
{
    public class GeodeCraftCore : ModSystem
    {
        private const string OriginalId = "geodesandgemstones";
        private const string ForkId = "geodesandgemstonesforked";

        // The 1.22.8 JSON patch loader runs at 0.05.
        public override double ExecuteOrder() => 0.04;

        public override void Start(ICoreAPI api)
        {
            api.RegisterBlockClass("GeodeCraftWorktable", typeof(BlockGeodeWorktable));
            api.RegisterBlockClass("GeodeCraftFinishingTable", typeof(BlockGeodeFinishingTable));
            api.RegisterBlockClass("GeodeCraftFinishingInput", typeof(BlockGeodeFinishingInput));
            api.RegisterBlockEntityBehaviorClass("GeodeCraftMechanicalConsumer", typeof(FinishingMechanicalConsumer));
            api.RegisterBlockEntityClass("GeodeCraftFinishingTableEntity", typeof(BlockEntityGeodeFinishingTable));
            api.RegisterBlockClass("GeodeCraftWorktableBase", typeof(BlockGeodeWorktableBase));
            api.RegisterBlockClass("GeodeCraftWorktableMounted", typeof(BlockGeodeWorktableMounted));
            api.RegisterBlockClass("GeodeCraftLegacyWorktableBase", typeof(BlockLegacyGeodeWorktableBase));
            api.RegisterBlockEntityClass("GeodeCraftWorktableEntity", typeof(BlockEntityGeodeWorktable));
            api.RegisterBlockClass("GeodeCraftWorkedGeode", typeof(BlockWorkedGeode));
            api.RegisterBlockClass("GeodeCraftHalf", typeof(BlockGeodeHalf));
            api.RegisterBlockClass("GeodeCraftDisplayStand", typeof(BlockGeodeDisplayStand));
            api.RegisterBlockBehaviorClass("GeodeCraftDisplayOrientation", typeof(BlockBehaviorGeodeDisplayOrientation));
            api.RegisterBlockEntityClass("GeodeCraftDisplayStandEntity", typeof(BlockEntityGeodeDisplayStand));
            api.RegisterBlockEntityClass("GeodeCraftHalfEntity", typeof(BlockEntityGeodeHalf));
            api.RegisterItemClass("GeodeCraftFind", typeof(ItemGeodeFind));
            api.RegisterItemClass("GeodeCraftGrindingPad", typeof(ItemGeodeGrindingPad));
            api.RegisterBlockEntityClass("GeodeCraftWorkedGeodeEntity", typeof(BlockEntityWorkedGeode));
        }
        public override void AssetsLoaded(ICoreAPI api)
        {
            bool original = api.ModLoader.IsModEnabled(OriginalId);
            bool fork = api.ModLoader.IsModEnabled(ForkId);

            if (original == fork)
            {
                api.Logger.Warning("[Geode Craft] Enable exactly one of Geodes and Gemstones or its fork. Geode Craft compatibility is inactive.");
                return;
            }

            RepairOriginalDisplayWoodTexture(api);
            OriginalGeodeHandbook.Apply(api);
            GeodeCreativeInventory.Apply(api, GeodeCreativeInventory.OriginalTab);
            GeodeCreativeInventory.Apply(api, GeodeCreativeInventory.CraftTab);
            GeodeCreativeInventory.ConfigureTabOrder(api);

            // Recipes and collectible definitions are registered by the server
            // and synchronized by the game. Do not read a client-local switch.
            if (api.Side != EnumAppSide.Server) return;
            ToolsmithAbrasives.Apply(api);
            GeodePolishedTrade.Apply(api);
            if (!GeodeCraftConfig.Load(api))
                OriginalGeodeProcessing.Apply(api);
            else
                api.Logger.Notification("[Geode Craft] Original geode processing is enabled by configuration.");

            // The fork already uses the new trade-list locations.
            if (api.Side != EnumAppSide.Server || !original ||
                api.ModLoader.GetMod(OriginalId)?.Info?.Version != "1.2.1")
            {
                return;
            }

            RepairOriginalTraderPatches(api);
            OriginalGeodeWorldgen.Apply(api);
        }

        // Both baseline mods use the wood variant code as the texture name.
        // Vanilla calls this particular debarked wood texture "veryrotten".
        // Keep all other wood and mineral textures intact.
        private static void RepairOriginalDisplayWoodTexture(ICoreAPI api)
        {
            var asset = api.Assets.TryGet(new AssetLocation(
                "geodesandgemstones:blocktypes/furniture/giantgeodeopendisplay.json"));
            if (asset == null) return;
            try
            {
                var block = JObject.Parse(asset.ToText());
                if (block["texturesByType"] is not JObject textures) return;
                int repaired = 0;
                foreach (var group in textures.Properties())
                {
                    if (group.Value["standwood"] is not JObject stand ||
                        (string?)stand["base"] != "game:block/wood/debarked/{wood}" ||
                        stand["baseByType"] != null) continue;
                    stand.Remove("base");
                    stand["baseByType"] = new JObject
                    {
                        ["*-veryagedrotten-*"] = "game:block/wood/debarked/veryrotten",
                        ["*"] = "game:block/wood/debarked/{wood}"
                    };
                    repaired++;
                }
                if (repaired == 0) return;
                asset.Data = Encoding.UTF8.GetBytes(block.ToString(Formatting.None));
                asset.IsPatched = true;
                api.Logger.Notification("[Geode Craft] Corrected the rotten display-stand texture for {0} mineral groups.", repaired);
            }
            catch (JsonException ex)
            {
                api.Logger.Warning("[Geode Craft] Could not correct original display-stand textures: " + ex.Message);
            }
        }

        private static void RepairOriginalTraderPatches(ICoreAPI api)
        {
            var asset = api.Assets.TryGet(new AssetLocation(
                "geodesandgemstones:patches/entities/humanoid/trader-patch.json"));
            if (asset == null)
            {
                api.Logger.Warning("[Geode Craft] Original trader patch asset not found; compatibility repair was skipped.");
                return;
            }

            JArray patches;
            try
            {
                patches = JArray.Parse(asset.ToText());
            }
            catch (JsonException ex)
            {
                api.Logger.Warning("[Geode Craft] Could not read original trader patches: " + ex.Message);
                return;
            }

            int repaired = 0;
            foreach (var token in patches)
            {
                if (token is not JObject patch ||
                    (string?)patch["path"] != "/attributes/tradeProps/buying/list/-")
                {
                    continue;
                }

                string? trader = (string?)patch["file"] switch
                {
                    "game:entities/humanoid/trader-treasurehunter.json" => "trader-treasurehunter",
                    "game:entities/humanoid/trader-luxuries.json" => "trader-luxuries",
                    _ => null
                };

                if (trader == null) continue;
                string newFile = $"game:config/tradelists/{trader}.json";

                // Do not redirect unless the old target is missing and the replacement exists.
                if (api.Assets.TryGet(new AssetLocation((string)patch["file"]!)) != null ||
                    api.Assets.TryGet(new AssetLocation(newFile)) == null)
                {
                    continue;
                }

                patch["file"] = newFile;
                patch["path"] = "/buying/list/-";
                repaired++;
            }

            if (repaired == 0) return;

            // Adjust only the loaded asset; the installed mod archive is not modified.
            asset.Data = Encoding.UTF8.GetBytes(patches.ToString(Formatting.None));
            asset.IsPatched = true;
            api.Logger.Notification($"[Geode Craft] Redirected {repaired} original Geodes and Gemstones trader patches for Vintage Story 1.22.8.");
        }
    }
}
