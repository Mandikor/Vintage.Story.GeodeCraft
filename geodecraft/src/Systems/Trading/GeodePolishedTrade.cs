using System.Linq;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Vintagestory.API.Common;

namespace geodecraft.src;

// One demand per size, interior and mineral, not per host-rock variant.
// Native trader slots keep their regular stock, funds and transaction handling.
public static class GeodePolishedTrade
{
    public const string OfferAttribute = "geodecraftPolishedTradeOffer";
    private const string TradeList = "game:config/tradelists/trader-luxuries.json";

    private static readonly (string Mineral, int Small, int Large)[] Prices =
    {
        ("quartz", 5, 16),
        ("smokyquartz", 6, 18),
        ("rosequartz", 6, 18),
        ("amethyst", 7, 21),
        ("olivine", 8, 22)
    };

    public static bool IsOffer(ItemStack? stack) =>
        stack?.Block is BlockGeodeHalf && stack.Attributes.GetBool(OfferAttribute);

    public static bool Matches(ItemStack offer, ItemStack candidate)
    {
        if (!IsOffer(offer) || candidate.Block is not BlockGeodeHalf half ||
            GeodeFinishProgress.Read(offer).Stage != GeodeSurfaceStage.Polished ||
            GeodeFinishProgress.Read(candidate).Stage != GeodeSurfaceStage.Polished ||
            half.Code?.Domain != "geodecraft") return false;

        var variant = offer.Block.Variant;
        return half.Variant["size"] == variant["size"] &&
               half.Variant["filling"] == variant["filling"] &&
               half.Variant["type"] == variant["type"];
    }

    private static JObject CreateOffer(string size, string filling, string mineral, int price, int stock) =>
        new()
        {
            ["code"] = $"geodecraft:geodehalf-{size}-{filling}-andesite-{mineral}",
            ["type"] = "block",
            ["stacksize"] = 1,
            ["stock"] = new JObject { ["avg"] = stock, ["var"] = 0 },
            ["price"] = new JObject { ["avg"] = price, ["var"] = 0 },
            ["attributes"] = new JObject
            {
                [GeodeFinishProgress.StageAttribute] = (int)GeodeSurfaceStage.Polished,
                [OfferAttribute] = true
            }
        };

    public static void Apply(ICoreAPI api)
    {
        var asset = api.Assets.TryGet(new AssetLocation(TradeList));
        if (asset == null)
        {
            api.Logger.Warning("[Geode Craft] Luxury trader list not found; polished trade offers skipped.");
            return;
        }
        try
        {
            var json = JObject.Parse(asset.ToText());
            if (json["buying"]?["list"] is not JArray list) return;
            int added = 0;
            foreach (var (mineral, small, large) in Prices)
            {
                foreach (var size in new[] { "small", "large" })
                foreach (var filling in new[] { "solid", "hollow" })
                {
                    bool isLarge = size == "large";
                    int price = (isLarge ? large : small) + (filling == "hollow" ? (isLarge ? 2 : 1) : 0);
                    var offer = CreateOffer(size, filling, mineral, price, isLarge ? 2 : 3);
                    if (list.OfType<JObject>().Any(existing =>
                        (string?)existing["code"] == (string?)offer["code"] &&
                        (bool?)existing["attributes"]?[OfferAttribute] == true)) continue;
                    list.Add(offer);
                    added++;
                }
            }
            if (added == 0) return;
            asset.Data = Encoding.UTF8.GetBytes(json.ToString(Formatting.None));
            asset.IsPatched = true;
            api.Logger.Notification("[Geode Craft] Added {0} polished geode purchase categories to the luxury trader.", added);
        }
        catch (JsonException ex)
        {
            api.Logger.Warning("[Geode Craft] Could not add polished geode trade offers: " + ex.Message);
        }
    }
}
